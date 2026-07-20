using System;
using System.Linq;
using EventBoard.Api.Data;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using EventBoard.Tests.TestHelpers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace EventBoard.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "TestOnlySigningKeyThatIsAtLeast32CharactersLong",
                ["Jwt:Issuer"] = "EventBoardApi",
                ["Jwt:Audience"] = "EventBoardClient"
            });
        });
        builder.ConfigureServices(services =>
        {
            // 1. Remove the real SQL Server DbContext
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            // 2. Add an InMemory database for testing
            // Using Guid ensures a fresh database for every test run
            var dbName = $"InMemoryDbForTesting_{Guid.NewGuid()}";
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseInMemoryDatabase(dbName);
                options.ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning));
            });

            // 3. Register our fake Authentication Handler
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme = "Test";
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", options => { });

            // Keep uploads out of the repository while retaining production file validation.
            services.RemoveAll<IFileStorageService>();
            services.AddSingleton<IFileStorageService, TestFileStorageService>();

            // 4. Seed sample data
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            db.Database.EnsureCreated();

            // Seed Categories and Users to satisfy foreign keys
            var category = new Category { Id = 1, Name = "Tech" };
            var user = new User { Id = TestDataFactory.TestUserId, Email = "admin@test.com", UserName = "AdminUser", PasswordHash = "hash", Role = "Admin" };
            var secondUser = new User { Id = TestDataFactory.SecondUserId, Email = "user2@test.com", UserName = "SecondUser", PasswordHash = "hash" };
            
            db.Categories.Add(category);
            db.Users.AddRange(user, secondUser);

            db.Events.AddRange(
                new Event { Id = 1, Title = "Event 1", Date = DateTime.UtcNow, CategoryId = 1, OrganizerId = user.Id },
                new Event { Id = 2, Title = "Event 2", Date = DateTime.UtcNow, CategoryId = 1, OrganizerId = user.Id },
                new Event { Id = 3, Title = "Event 3", Date = DateTime.UtcNow, CategoryId = 1, OrganizerId = user.Id },
                new Event { Id = 10, Title = "Other User Event", Date = DateTime.UtcNow.AddDays(2), CategoryId = 1, OrganizerId = secondUser.Id }
            );

            db.SaveChanges();
        });
    }
}

public sealed class RealAuthenticationWebApplicationFactory : CustomWebApplicationFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            });
        });
    }
}
