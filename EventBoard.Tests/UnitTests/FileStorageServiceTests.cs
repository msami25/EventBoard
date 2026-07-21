using EventBoard.Api.Services;
using EventBoard.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EventBoard.Tests.UnitTests;

public class FileStorageServiceTests
{
    [Fact]
    public void Constructor_NullEnvironment_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new FileStorageService(
            null!,
            NullLogger<FileStorageService>.Instance));
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var environment = new Mock<IWebHostEnvironment>();

        Assert.Throws<ArgumentNullException>(() => new FileStorageService(
            environment.Object,
            null!));
    }

    [Fact]
    public async Task UploadFileAsync_ValidPng_ReturnsSuccessfulUploadsPath()
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(
            EventCreationTestData.ValidPngBytes,
            "event.png",
            "image/png");

        var result = await context.Service.UploadFileAsync(file);

        Assert.True(result.Success);
        Assert.Null(result.ErrorMessage);
        Assert.StartsWith("/uploads/", result.FilePath);
        Assert.EndsWith(".png", result.FilePath);
    }

    [Fact]
    public async Task UploadFileAsync_ValidPng_GeneratesGuidBasedLowercaseFilename()
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(
            EventCreationTestData.ValidPngBytes,
            "EVENT.PNG",
            "image/png");

        var result = await context.Service.UploadFileAsync(file);

        var storedFileName = Path.GetFileName(result.FilePath);
        Assert.True(Guid.TryParse(Path.GetFileNameWithoutExtension(storedFileName), out _));
        Assert.Equal(".png", Path.GetExtension(storedFileName));
    }

    [Fact]
    public async Task UploadFileAsync_UnsafeClientFilename_DoesNotReuseClientName()
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(
            EventCreationTestData.ValidPngBytes,
            "../../client-file.png",
            "image/png");

        var result = await context.Service.UploadFileAsync(file);

        Assert.True(result.Success);
        Assert.DoesNotContain("client-file", result.FilePath);
        Assert.DoesNotContain("..", result.FilePath);
    }

    [Fact]
    public async Task UploadFileAsync_ValidPng_CreatesFileInUploadsDirectory()
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(
            EventCreationTestData.ValidPngBytes,
            "event.png",
            "image/png");

        var result = await context.Service.UploadFileAsync(file);

        var storedPath = context.GetStoredPath(result.FilePath!);
        Assert.True(File.Exists(storedPath));
        Assert.Equal(EventCreationTestData.ValidPngBytes, await File.ReadAllBytesAsync(storedPath));
    }

    [Fact]
    public async Task UploadFileAsync_EmptyFile_ReturnsFailure()
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(Array.Empty<byte>(), "empty.png", "image/png");

        var result = await context.Service.UploadFileAsync(file);

        Assert.False(result.Success);
        Assert.Null(result.FilePath);
        Assert.Equal("No file was provided or the file is empty.", result.ErrorMessage);
    }

    [Theory]
    [InlineData("event.txt", "text/plain")]
    [InlineData("event.png", "application/octet-stream")]
    public async Task UploadFileAsync_UnsupportedMetadata_ReturnsFailure(
        string fileName,
        string contentType)
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(EventCreationTestData.ValidPngBytes, fileName, contentType);

        var result = await context.Service.UploadFileAsync(file);

        Assert.False(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public async Task UploadFileAsync_InvalidMagicBytes_ReturnsFailure()
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(
            new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 },
            "disguised.png",
            "image/png");

        var result = await context.Service.UploadFileAsync(file);

        Assert.False(result.Success);
        Assert.Contains("does not match", result.ErrorMessage);
    }

    [Fact]
    public async Task UploadFileAsync_ValidationFails_DoesNotCreateUploadsDirectory()
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(Array.Empty<byte>(), "empty.png", "image/png");

        await context.Service.UploadFileAsync(file);

        Assert.False(Directory.Exists(context.UploadsPath));
    }

    [Fact]
    public async Task UploadFileAsync_NullWebRootPath_UsesContentRootWwwroot()
    {
        using var context = new TemporaryStorageContext(useNullWebRoot: true);
        var file = CreateFile(
            EventCreationTestData.ValidPngBytes,
            "event.png",
            "image/png");

        var result = await context.Service.UploadFileAsync(file);

        Assert.True(result.Success);
        Assert.True(File.Exists(context.GetStoredPath(result.FilePath!)));
        Assert.StartsWith(Path.Combine(context.ContentRoot, "wwwroot"), context.UploadsPath);
    }

    [Fact]
    public async Task UploadFileAsync_CanceledRequest_ThrowsOperationCanceledException()
    {
        using var context = new TemporaryStorageContext();
        var file = CreateFile(
            EventCreationTestData.ValidPngBytes,
            "event.png",
            "image/png");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            context.Service.UploadFileAsync(file, cancellation.Token));

        Assert.False(Directory.Exists(context.UploadsPath));
    }

    [Fact]
    public async Task DeleteFileAsync_ValidUploadedPath_RemovesFile()
    {
        using var context = new TemporaryStorageContext();
        var upload = await context.Service.UploadFileAsync(CreateFile(
            EventCreationTestData.ValidPngBytes,
            "event.png",
            "image/png"));
        var storedPath = context.GetStoredPath(upload.FilePath!);

        await context.Service.DeleteFileAsync(upload.FilePath!);

        Assert.False(File.Exists(storedPath));
    }

    [Fact]
    public async Task DeleteFileAsync_PathTraversalAttempt_DoesNotDeleteSentinel()
    {
        using var context = new TemporaryStorageContext();
        var sentinelPath = Path.Combine(context.ContentRoot, "sentinel.txt");
        await File.WriteAllTextAsync(sentinelPath, "keep");

        await context.Service.DeleteFileAsync("../sentinel.txt");

        Assert.True(File.Exists(sentinelPath));
        Assert.Equal("keep", await File.ReadAllTextAsync(sentinelPath));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task DeleteFileAsync_BlankPath_CompletesWithoutException(string relativePath)
    {
        using var context = new TemporaryStorageContext();

        await context.Service.DeleteFileAsync(relativePath);
    }

    private static FormFile CreateFile(
        byte[] bytes,
        string fileName,
        string contentType)
    {
        return new FormFile(
            new MemoryStream(bytes),
            0,
            bytes.Length,
            "image",
            fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private sealed class TemporaryStorageContext : IDisposable
    {
        public TemporaryStorageContext(bool useNullWebRoot = false)
        {
            ContentRoot = Path.Combine(
                Path.GetTempPath(),
                "EventBoardFileTests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(ContentRoot);
            var webRoot = Path.Combine(ContentRoot, "wwwroot");
            UploadsPath = Path.Combine(webRoot, "uploads");

            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(value => value.WebRootPath)
                .Returns(useNullWebRoot ? null! : webRoot);
            environment.SetupGet(value => value.ContentRootPath).Returns(ContentRoot);
            Service = new FileStorageService(
                environment.Object,
                NullLogger<FileStorageService>.Instance);
        }

        public string ContentRoot { get; }

        public string UploadsPath { get; }

        public FileStorageService Service { get; }

        public string GetStoredPath(string relativePath)
        {
            return Path.Combine(
                ContentRoot,
                "wwwroot",
                relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        }

        public void Dispose()
        {
            if (Directory.Exists(ContentRoot))
            {
                Directory.Delete(ContentRoot, recursive: true);
            }
        }
    }
}
