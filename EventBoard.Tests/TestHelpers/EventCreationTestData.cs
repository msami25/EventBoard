using System.Net.Http.Headers;

namespace EventBoard.Tests.TestHelpers;

public static class EventCreationTestData
{
    public static readonly byte[] ValidPngBytes =
    {
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00
    };

    public static MultipartFormDataContent CreateValidRequest(
        string? title = "Community Workshop",
        string? description = "A hands-on community workshop.",
        string? date = null,
        string? location = "Community Hall",
        string? categoryId = "1",
        byte[]? imageBytes = null,
        string fileName = "event.png",
        string contentType = "image/png",
        Guid? organizerId = null,
        bool includeDate = true,
        bool includeImage = true)
    {
        var content = new MultipartFormDataContent();
        AddString(content, "title", title);
        AddString(content, "description", description);
        if (includeDate)
        {
            AddString(content, "date", date ?? DateTimeOffset.UtcNow.AddDays(10).ToString("O"));
        }
        AddString(content, "location", location);
        AddString(content, "categoryId", categoryId);

        if (includeImage)
        {
            var image = new ByteArrayContent(imageBytes ?? ValidPngBytes);
            image.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            content.Add(image, "image", fileName);
        }

        if (organizerId.HasValue)
        {
            content.Add(new StringContent(organizerId.Value.ToString()), "organizerId");
        }

        return content;
    }

    private static void AddString(
        MultipartFormDataContent content,
        string name,
        string? value)
    {
        if (value != null)
        {
            content.Add(new StringContent(value), name);
        }
    }
}
