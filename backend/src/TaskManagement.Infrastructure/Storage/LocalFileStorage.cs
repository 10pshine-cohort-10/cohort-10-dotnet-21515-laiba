using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Infrastructure.Storage;

/// <summary>
/// Keeps files in one folder on the local disk, for development and single-server hosting.
/// Implements <see cref="IFileStorage"/>, so cloud storage can replace it without touching callers.
/// </summary>
public sealed partial class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IOptions<LocalFileStorageOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _rootPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(options.Value.RootPath));
    }

    public async Task SaveAsync(string fileName, Stream content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(content);

        var path = ResolvePath(fileName);
        Directory.CreateDirectory(_rootPath);

        // CreateNew: a stored file is never overwritten. If the name is taken it throws before anything is
        // created, so the cleanup below only ever deletes the file this call created.
        var file = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 4096,
            useAsync: true);
        try
        {
            await content.CopyToAsync(file, cancellationToken);
            await file.DisposeAsync();
        }
        catch
        {
            // A failed or cancelled copy must not leave a partial file behind.
            await DiscardAsync(file, path);
            throw;
        }
    }

    public Task<Stream?> OpenReadAsync(string fileName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var path = ResolvePath(fileName);

        // Opened directly, not after a File.Exists check, so a file deleted in between is still "not found".
        // Any other failure, such as a permission error, is a real error and is not reported as missing.
        try
        {
            return Task.FromResult<Stream?>(
                new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true));
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
    }

    public Task DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var path = ResolvePath(fileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    // Best effort, because the caller rethrows the original failure, which matters more than a cleanup error.
    // Closing the stream releases the handle even when flushing what was left in its buffer fails.
    private static async Task DiscardAsync(FileStream file, string path)
    {
        try
        {
            await file.DisposeAsync();
        }
        catch (IOException)
        {
            // The handle is closed; the unflushed bytes belong to the file that is deleted next.
        }

        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An orphaned file is never referenced by a profile, so it is harmless.
        }
    }

    // Only a plain file name directly in the root folder: no separators, no "..", nothing hidden.
    private string ResolvePath(string fileName)
    {
        if (!SafeFileName().IsMatch(fileName))
        {
            throw new ArgumentException("The file name is not a plain, safe file name.", nameof(fileName));
        }

        var path = Path.GetFullPath(Path.Combine(_rootPath, fileName));
        if (!string.Equals(Path.GetDirectoryName(path), _rootPath, StringComparison.Ordinal))
        {
            throw new ArgumentException("The file name points outside the storage folder.", nameof(fileName));
        }

        return path;
    }

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_-]{0,58}(\.[A-Za-z0-9]{1,5})?$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeFileName();
}
