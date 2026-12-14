using Claims.Application.Common.Interfaces;
using Claims.Infrastructure.Persistence;
using Claims.Infrastructure.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Claims.IntegrationTests;

/// <summary>
/// Hosts the real API pipeline against a private SQLite database and temporary file storage,
/// so every test class gets the production controllers, middleware and MediatR handlers
/// without touching SQL Server or the developer's local data.
/// </summary>
public sealed class ClaimsApiFactory : WebApplicationFactory<Program>
{
    public const string TestJwtKey = "integration-test-signing-key-with-at-least-32-characters";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public ClaimsApiFactory()
    {
        _connection.Open();
        Directory.CreateDirectory(StorageRoot);

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        db.Database.EnsureCreated();

        DatabaseSeeder.SeedAsync(
                db,
                scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
                scope.ServiceProvider.GetRequiredService<IDateTimeProvider>(),
                scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IntegrationSeed"))
            .GetAwaiter().GetResult();
    }

    public string StorageRoot { get; } =
        Path.Combine(Path.GetTempPath(), "chubb-claims-integration-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // UseSetting also feeds the configuration that Program.cs reads before the host is built.
        builder.UseSetting("ConnectionStrings:DefaultConnection", "DataSource=:memory:");
        builder.UseSetting("Jwt:Key", TestJwtKey);
        builder.UseSetting("Jwt:Issuer", "Chubb.ClaimsPlatform.Tests");
        builder.UseSetting("Jwt:Audience", "Chubb.ClaimsPortal.Tests");
        builder.UseSetting("Storage:RootPath", StorageRoot);
        builder.UseSetting("Database:AutoMigrate", "false");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "DataSource=:memory:",
                ["Jwt:Key"] = TestJwtKey,
                ["Jwt:Issuer"] = "Chubb.ClaimsPlatform.Tests",
                ["Jwt:Audience"] = "Chubb.ClaimsPortal.Tests",
                ["Storage:RootPath"] = StorageRoot,
                ["Database:AutoMigrate"] = "false",
                // Keep the background worker quiet: these tests never need outbox processing,
                // and one SQLite connection is shared by the whole fixture.
                ["Outbox:PollIntervalSeconds"] = "3600",
                ["Logging:LogLevel:Default"] = "Warning",
                ["Logging:LogLevel:Microsoft.AspNetCore"] = "Warning"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ClaimsDbContext>>();
            services.RemoveAll<ClaimsDbContext>();
            services.RemoveAll<IApplicationDbContext>();

            services.AddDbContext<ClaimsDbContext>(options => options.UseSqlite(_connection));
            services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ClaimsDbContext>());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        _connection.Dispose();

        if (Directory.Exists(StorageRoot))
        {
            try
            {
                Directory.Delete(StorageRoot, recursive: true);
            }
            catch (IOException)
            {
                // Best-effort cleanup of temporary uploads.
            }
        }
    }
}
