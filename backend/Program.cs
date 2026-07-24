using EventBoard.Api.Data;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Repositories;
using EventBoard.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Polly;
using Polly.Extensions.Http;
using Serilog;
using Serilog.Context;
using Serilog.Events;
using System.Text;
using System.Text.Json.Serialization;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfiguration) =>
{
    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "EventBoard.Api")
        .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName)
        .Filter.ByExcluding(logEvent =>
            logEvent.Properties.TryGetValue("RequestPath", out var requestPath) &&
            requestPath is ScalarValue { Value: string path } &&
            string.Equals(path, "/health", StringComparison.OrdinalIgnoreCase) &&
            (logEvent.Level < LogEventLevel.Warning ||
             (logEvent.Level == LogEventLevel.Warning &&
              logEvent.Properties.TryGetValue("SourceContext", out var sourceContext) &&
              sourceContext is ScalarValue
              {
                  Value: "Microsoft.AspNetCore.HttpsPolicy.HttpsRedirectionMiddleware"
              })))
        .WriteTo.Console();

    if (!context.HostingEnvironment.IsEnvironment("Testing"))
    {
        var seqServerUrl = context.Configuration["Seq:ServerUrl"]
            ?? "http://localhost:5341";
        loggerConfiguration.WriteTo.Seq(seqServerUrl);
    }
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// CORS for React frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactPolicy",
        policy =>
        {
            policy.WithOrigins("http://localhost:5173")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials(); // Allow credentials for cookies
        });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        if (context.ProblemDetails.Status >= StatusCodes.Status500InternalServerError)
        {
            context.ProblemDetails.Title = "An unexpected error occurred.";
            context.ProblemDetails.Detail = null;
            context.ProblemDetails.Extensions.Remove("exception");
        }
    };
});

// Register repositories and services
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IRsvpService, RsvpService>();
builder.Services.AddScoped<IUserDashboardService, UserDashboardService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IAdminStatisticsService, AdminStatisticsService>();
builder.Services.AddScoped<IEventCreationService, EventCreationService>();
builder.Services.AddScoped<EventRsvpReport>();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

// Register token blacklist service (in-memory)
builder.Services.AddSingleton<ITokenBlacklist, InMemoryTokenBlacklist>();

// Register file storage service
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

// Register weather service with typed HttpClient and Polly resilience policies
builder.Services.AddHttpClient<IWeatherService, WeatherService>()
    .RemoveAllLoggers()
    .AddPolicyHandler((services, request) =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: _ => TimeSpan.FromSeconds(2),
                onRetry: (outcome, timespan, retryAttempt, context) =>
                {
                    var logger = services.GetRequiredService<ILogger<WeatherService>>();
                    logger.LogWarning(
                        "Retry {RetryAttempt} for weather API after {Delay}s. Status: {StatusCode}",
                        retryAttempt, timespan.TotalSeconds, outcome.Result?.StatusCode);
                }))
    .AddPolicyHandler((services, request) =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30),
                onBreak: (outcome, breakDelay) =>
                {
                    var logger = services.GetRequiredService<ILogger<WeatherService>>();
                    logger.LogWarning(
                        "Circuit breaker OPEN for {BreakDuration}s due to weather API failures",
                        breakDelay.TotalSeconds);
                },
                onReset: () =>
                {
                    // Circuit breaker reset — no service provider in scope here
                }))
    .AddPolicyHandler(Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(10)));

// Add JWT Bearer Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"] ?? 
                    throw new InvalidOperationException("JWT secret key is not configured."))),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier
        };

        // Validate token is not blacklisted
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var tokenBlacklist = context.HttpContext.RequestServices.GetRequiredService<ITokenBlacklist>();
                var token = context.SecurityToken?.ToString() ?? string.Empty;

                if (!string.IsNullOrEmpty(token) && await tokenBlacklist.IsTokenBlacklistedAsync(token))
                {
                    context.Fail("Token has been revoked.");
                    return;
                }

                if (!Guid.TryParse(
                        context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier),
                        out var userId) ||
                    !int.TryParse(
                        context.Principal?.FindFirstValue(JwtTokenService.AuthenticationVersionClaim),
                        out var authenticationVersion))
                {
                    context.Fail("Invalid authentication identity.");
                    return;
                }

                var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var user = await dbContext.Users
                    .AsNoTracking()
                    .SingleOrDefaultAsync(candidate => candidate.Id == userId);
                var claimedRole = context.Principal?.FindFirstValue(ClaimTypes.Role);

                if (user == null ||
                    user.IsDisabled ||
                    user.AuthenticationVersion != authenticationVersion ||
                    !string.Equals(user.Role, claimedRole, StringComparison.Ordinal))
                {
                    context.Fail("Authentication is no longer valid.");
                }
            }
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter 'Bearer' [space] and then your valid token in the text input below.\r\n\r\nExample: \"Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9\""
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Apply migrations and seed the database. A fresh scope is used for each attempt
// so a failed DbContext is never reused after a transient SQL Server error.
if (!app.Environment.IsEnvironment("Testing") &&
    builder.Configuration.GetValue("DatabaseInitialization:Enabled", true))
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    const int maxAttempts = 6;

    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync();
            await DbInitializer.InitializeAsync(context, builder.Configuration);
            break;
        }
        catch (Exception exception) when (attempt < maxAttempts)
        {
            var delay = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, attempt)));
            logger.LogWarning(
                exception,
                "Database initialization attempt {Attempt} of {MaxAttempts} failed. Retrying in {DelaySeconds} seconds.",
                attempt,
                maxAttempts,
                delay.TotalSeconds);
            await Task.Delay(delay);
        }
        catch (Exception exception)
        {
            logger.LogCritical(
                exception,
                "Database initialization failed after {MaxAttempts} attempts.",
                maxAttempts);
            throw;
        }
    }
}

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.GetLevel = (httpContext, _, exception) =>
    {
        if (httpContext.Request.Path.StartsWithSegments("/health") &&
            exception == null &&
            httpContext.Response.StatusCode < StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Debug;
        }

        return exception != null ||
               httpContext.Response.StatusCode >= StatusCodes.Status500InternalServerError
            ? LogEventLevel.Error
            : LogEventLevel.Information;
    };
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestId", httpContext.TraceIdentifier);
    };
});

app.Use(async (httpContext, next) =>
{
    var requestId = httpContext.TraceIdentifier;
    httpContext.Response.Headers["X-Request-ID"] = requestId;

    using (LogContext.PushProperty("RequestId", requestId))
    {
        await next();
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler();
}

// Ensure wwwroot exists so UseStaticFiles can serve uploaded images
var webRootPath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(webRootPath);
builder.Environment.WebRootPath = webRootPath;

app.UseHttpsRedirection();

// Serve static files from wwwroot (including uploaded images)
app.UseStaticFiles();

// Enable CORS
app.UseCors("ReactPolicy");

// Add authentication and authorization middleware
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

public partial class Program { }
