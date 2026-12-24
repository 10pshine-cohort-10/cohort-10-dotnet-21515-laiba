using FluentAssertions;
using Microsoft.Extensions.Options;
using TaskManagement.Infrastructure.Storage;

namespace TaskManagement.UnitTests.Infrastructure.Storage;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "taskmanagement-tests", "storage", Guid.NewGuid().ToString("N"));

    private readonly LocalFileStorage _sut;

    public LocalFileStorageTests()
    {
        _sut = new LocalFileStorage(Options.Create(new LocalFileStorageOptions { RootPath = _root }));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_ThenOpenRead_ReturnsTheSameBytes()
    {
        await _sut.SaveAsync("abc123.png", new MemoryStream([1, 2, 3]), CancellationToken.None);

        await using var stream = await _sut.OpenReadAsync("abc123.png", CancellationToken.None);
        using var copy = new MemoryStream();
        await stream!.CopyToAsync(copy);

        copy.ToArray().Should().Equal(1, 2, 3);
        File.Exists(Path.Combine(_root, "abc123.png")).Should().BeTrue();
    }

    [Fact]
    public async Task SaveAsync_ExistingName_DoesNotOverwrite()
    {
        await _sut.SaveAsync("abc123.png", new MemoryStream([1]), CancellationToken.None);

        var act = () => _sut.SaveAsync("abc123.png", new MemoryStream([2]), CancellationToken.None);

        await act.Should().ThrowAsync<IOException>();
    }

    [Theory]
    [InlineData("../escape.png")]
    [InlineData("..\\escape.png")]
    [InlineData("nested/file.png")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("/etc/passwd")]
    [InlineData(".hidden")]
    [InlineData("")]
    public async Task SaveAsync_UnsafeName_ThrowsArgumentExceptionAndWritesNothing(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var act = () => _sut.SaveAsync(fileName, new MemoryStream([1]), CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
        Directory.Exists(_root).Should().BeFalse();
    }

    [Fact]
    public async Task OpenReadAsync_MissingFile_ReturnsNull()
    {
        var stream = await _sut.OpenReadAsync("missing.png", CancellationToken.None);

        stream.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_StoredFile_RemovesIt()
    {
        await _sut.SaveAsync("abc123.png", new MemoryStream([1]), CancellationToken.None);

        await _sut.DeleteAsync("abc123.png", CancellationToken.None);

        (await _sut.OpenReadAsync("abc123.png", CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_MissingFile_DoesNotThrow()
    {
        var act = () => _sut.DeleteAsync("missing.png", CancellationToken.None);

        await act.Should().NotThrowAsync();
    }
}
