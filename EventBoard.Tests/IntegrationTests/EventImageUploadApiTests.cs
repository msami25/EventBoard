using System.Net;
using System.Net.Http.Headers;
using EventBoard.Api.Controllers;
using EventBoard.Api.Data;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Utilities;
using EventBoard.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace EventBoard.Tests.IntegrationTests;

public sealed class EventImageUploadApiTests
{
    [Fact]
    public async Task ReplacingImage_DeletesPreviousFileAfterSuccessfulUpdate()
    {
        await using var factory = new CustomWebApplicationFactory();
        const string previousPath = "/uploads/previous.png";
        await SetImagePathAsync(factory, previousPath);
        var storage = GetStorage(factory);
        storage.SeedPath(previousPath);
        using var client = CreateAdminClient(factory);
        using var request = CreateUploadRequest(
            EventCreationTestData.ValidPngBytes,
            "replacement.png",
            "image/png");

        var response = await client.PostAsync("/api/events/1/upload-image", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain(previousPath, storage.StoredPaths);
        Assert.Single(storage.StoredPaths);
    }

    [Fact]
    public async Task ReplacingMissingImage_IsHandledSafely()
    {
        await using var factory = new CustomWebApplicationFactory();
        await SetImagePathAsync(factory, "/uploads/already-missing.png");
        using var client = CreateAdminClient(factory);
        using var request = CreateUploadRequest(
            EventCreationTestData.ValidPngBytes,
            "replacement.png",
            "image/png");

        var response = await client.PostAsync("/api/events/1/upload-image", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("event.exe", "image/png", true)]
    [InlineData("event.png", "application/octet-stream", true)]
    [InlineData("event.png", "image/png", false)]
    public async Task UnsafeReplacement_IsRejectedWithoutDeletingPreviousImage(
        string fileName,
        string contentType,
        bool validSignature)
    {
        await using var factory = new CustomWebApplicationFactory();
        const string previousPath = "/uploads/previous.png";
        await SetImagePathAsync(factory, previousPath);
        var storage = GetStorage(factory);
        storage.SeedPath(previousPath);
        using var client = CreateAdminClient(factory);
        using var request = CreateUploadRequest(
            validSignature
                ? EventCreationTestData.ValidPngBytes
                : new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 },
            fileName,
            contentType);

        var response = await client.PostAsync("/api/events/1/upload-image", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(previousPath, storage.StoredPaths);
        Assert.Equal(previousPath, await GetImagePathAsync(factory));
    }

    [Fact]
    public async Task OversizedMultipartReplacement_IsRejected()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = CreateAdminClient(factory);
        var bytes = new byte[FileValidator.MaxMultipartBodyLengthBytes + 1];
        EventCreationTestData.ValidPngBytes.CopyTo(bytes, 0);
        using var request = CreateUploadRequest(bytes, "oversized.png", "image/png");

        var response = await client.PostAsync("/api/events/1/upload-image", request);

        Assert.Contains(
            response.StatusCode,
            new[] { HttpStatusCode.BadRequest, HttpStatusCode.RequestEntityTooLarge });
    }

    [Fact]
    public void UploadAction_HasFrameworkMultipartRequestLimits()
    {
        var method = typeof(EventsController).GetMethod(nameof(EventsController.UploadEventImage));
        Assert.NotNull(method);

        var requestLimit = Assert.Single(
            method.GetCustomAttributesData(),
            attribute => attribute.AttributeType == typeof(RequestSizeLimitAttribute));
        var formLimit = Assert.Single(method.GetCustomAttributes(
            typeof(RequestFormLimitsAttribute),
            inherit: true).Cast<RequestFormLimitsAttribute>());

        Assert.Equal(
            FileValidator.MaxMultipartBodyLengthBytes,
            (long)requestLimit.ConstructorArguments.Single().Value!);
        Assert.Equal(FileValidator.MaxMultipartBodyLengthBytes, formLimit.MultipartBodyLengthLimit);
    }

    private static MultipartFormDataContent CreateUploadRequest(
        byte[] bytes,
        string fileName,
        string contentType)
    {
        var request = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        request.Add(file, "File", fileName);
        return request;
    }

    private static HttpClient CreateAdminClient(CustomWebApplicationFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", "Admin");
        client.DefaultRequestHeaders.Add(
            "X-Test-User-Id",
            TestDataFactory.TestUserId.ToString());
        return client;
    }

    private static TestFileStorageService GetStorage(CustomWebApplicationFactory factory)
    {
        return (TestFileStorageService)factory.Services
            .GetRequiredService<IFileStorageService>();
    }

    private static async Task SetImagePathAsync(
        CustomWebApplicationFactory factory,
        string imagePath)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var @event = (await context.Events.FindAsync(1))!;
        @event.ImagePath = imagePath;
        await context.SaveChangesAsync();
    }

    private static async Task<string?> GetImagePathAsync(
        CustomWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await context.Events.FindAsync(1))!.ImagePath;
    }
}
