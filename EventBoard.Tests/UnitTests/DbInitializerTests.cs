using EventBoard.Api.Data;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EventBoard.Tests.UnitTests;

public class DbInitializerTests
{
    [Fact]
    public async Task InitializeAsync_SeedsRequiredAdminOnce_WhenCategoriesAlreadyExist()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"DbInitializerTests_{Guid.NewGuid():N}")
            .Options;

        await using var context = new AppDbContext(options);
        context.Categories.Add(new Category { Name = "Technology" });
        await context.SaveChangesAsync();

        var testPassword = $"Test-{Guid.NewGuid():N}!";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SeedData:AdminPassword"] = testPassword
            })
            .Build();

        await DbInitializer.InitializeAsync(context, configuration);
        await DbInitializer.InitializeAsync(context, configuration);

        var admins = await context.Users
            .Where(user => user.Email == "admin@eventboard.com")
            .ToListAsync();

        var admin = Assert.Single(admins);
        Assert.Equal("admin", admin.UserName);
        Assert.Equal("Admin", admin.Role);
        Assert.True(BCrypt.Net.BCrypt.Verify(testPassword, admin.PasswordHash));
        Assert.Equal(5, await context.Categories.CountAsync());
    }

    [Fact]
    public async Task InitializeAsync_WithoutConfiguredAdminPassword_FailsClosed()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"DbInitializerTests_{Guid.NewGuid():N}")
            .Options;
        await using var context = new AppDbContext(options);
        var configuration = new ConfigurationBuilder().Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => DbInitializer.InitializeAsync(context, configuration));

        Assert.Contains("SeedData:AdminPassword", exception.Message);
        Assert.Empty(context.Users);
    }
}
