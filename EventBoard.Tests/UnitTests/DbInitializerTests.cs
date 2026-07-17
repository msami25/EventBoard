using EventBoard.Api.Data;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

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

        await DbInitializer.InitializeAsync(context);
        await DbInitializer.InitializeAsync(context);

        var admins = await context.Users
            .Where(user => user.Email == "admin@eventboard.com")
            .ToListAsync();

        var admin = Assert.Single(admins);
        Assert.Equal("admin", admin.UserName);
        Assert.Equal("Admin", admin.Role);
        Assert.True(BCrypt.Net.BCrypt.Verify("Admin123!", admin.PasswordHash));
        Assert.Equal(5, await context.Categories.CountAsync());
    }
}
