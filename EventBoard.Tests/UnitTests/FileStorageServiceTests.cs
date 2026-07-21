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
    public async Task Upload_GeneratesContainedName_AndDeletionCannotEscapeUploads()
    {
        var testRoot = Path.Combine(
            Path.GetTempPath(),
            "EventBoardFileTests",
            Guid.NewGuid().ToString("N"));
        var webRoot = Path.Combine(testRoot, "wwwroot");
        Directory.CreateDirectory(webRoot);

        try
        {
            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(value => value.WebRootPath).Returns(webRoot);
            environment.SetupGet(value => value.ContentRootPath).Returns(testRoot);
            var service = new FileStorageService(
                environment.Object,
                NullLogger<FileStorageService>.Instance);
            var bytes = EventCreationTestData.ValidPngBytes;
            var file = new FormFile(
                new MemoryStream(bytes),
                0,
                bytes.Length,
                "image",
                "../../client-file.png")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/png"
            };

            var result = await service.UploadFileAsync(file);

            Assert.True(result.Success);
            Assert.Matches("^/uploads/[0-9a-f-]{36}\\.png$", result.FilePath!);
            Assert.DoesNotContain("client-file", result.FilePath);
            var storedPath = Path.Combine(
                webRoot,
                result.FilePath!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(storedPath));

            var sentinel = Path.Combine(testRoot, "sentinel.txt");
            await File.WriteAllTextAsync(sentinel, "keep");
            await service.DeleteFileAsync("../sentinel.txt");
            Assert.True(File.Exists(sentinel));

            await service.DeleteFileAsync("/uploads/missing.png");

            await service.DeleteFileAsync(result.FilePath);
            Assert.False(File.Exists(storedPath));
        }
        finally
        {
            if (Directory.Exists(testRoot))
            {
                Directory.Delete(testRoot, recursive: true);
            }
        }
    }
}
