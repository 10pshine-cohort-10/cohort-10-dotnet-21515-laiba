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
    public async Task SaveAsync_ExistingName_ThrowsAndKeepsTheStoredFile()
    {
        await _sut.SaveAsync("abc123.png", new MemoryStream([1]), CancellationToken.None);

        var act = () => _sut.SaveAsync("abc123.png", new MemoryStream([2]), CancellationToken.None);

        await act.Should().ThrowAsync<IOException>();
        (await File.ReadAllBytesAsync(Path.Combine(_root, "abc123.png"))).Should().Equal(1);
    }

    [Fact]
    public async Task SaveAsync_CopyFails_RethrowsTheOriginalErrorAndDeletesThePartialFile()
    {
        var failure = new IOException("The upload stream broke.");

        var act = () => _sut.SaveAsync("abc123.png", new FailingStream(failure), CancellationToken.None);

        (await act.Should().ThrowAsync<IOException>()).Which.Should().BeSameAs(failure);
        File.Exists(Path.Combine(_root, "abc123.png")).Should().BeFalse();
    }

    [Fact]
    public async Task SaveAsync_Cancelled_ThrowsAndDeletesTheNewFile()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => _sut.SaveAsync("abc123.png", new MemoryStream([1, 2, 3]), cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        File.Exists(Path.Combine(_root, "abc123.png")).Should().BeFalse();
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
    public async Task OpenReadAsync_MissingFolder_ReturnsNull()
    {
        var stream = await _sut.OpenReadAsync("missing.png", CancellationToken.None);

        stream.Should().BeNull();
    }

    [Fact]
    public async Task OpenReadAsync_MissingFile_ReturnsNull()
    {
        await _sut.SaveAsync("abc123.png", new MemoryStream([1]), CancellationToken.None);

        var stream = await _sut.OpenReadAsync("missing.png", CancellationToken.None);

        stream.Should().BeNull();
    }

    [Fact]
    public async Task OpenReadAsync_FileLockedByAnotherWriter_ThrowsInsteadOfReportingItMissing()
    {
        await _sut.SaveAsync("abc123.png", new MemoryStream([1]), CancellationToken.None);
        await using var writer = new FileStream(
            Path.Combine(_root, "abc123.png"),
            FileMode.Open,
            FileAccess.Write,
            FileShare.None);

        var act = () => _sut.OpenReadAsync("abc123.png", CancellationToken.None);

        await act.Should().ThrowAsync<IOException>();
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

    // Hands out one chunk of bytes, then fails like a dropped upload connection.
    private sealed class FailingStream : Stream
    {
        private readonly Exception _failure;
        private bool _sentChunk;

        public FailingStream(Exception failure)
        {
            ArgumentNullException.ThrowIfNull(failure);

            _failure = failure;
        }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ArgumentNullException.ThrowIfNull(buffer);

            return Read(buffer.AsSpan(offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            if (_sentChunk)
            {
                throw _failure;
            }

            _sentChunk = true;
            buffer[0] = 1;
            return 1;
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(Read(buffer.Span));

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
        {
            ArgumentNullException.ThrowIfNull(buffer);

            throw new NotSupportedException();
        }
    }
}
