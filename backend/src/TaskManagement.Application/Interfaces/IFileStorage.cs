namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Stores uploaded files by a server-generated name. The local implementation can be replaced by cloud
/// storage without changing callers. Implementations must reject names that are not plain file names.
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(string fileName, Stream content, CancellationToken cancellationToken);

    /// <summary>Opens a stored file for reading, or returns <c>null</c> if it does not exist.</summary>
    Task<Stream?> OpenReadAsync(string fileName, CancellationToken cancellationToken);

    /// <summary>Deletes a stored file; deleting a file that does not exist is not an error.</summary>
    Task DeleteAsync(string fileName, CancellationToken cancellationToken);
}
