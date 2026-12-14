using Claims.Application.Common.Interfaces;
using Claims.Infrastructure.Files;
using Claims.Infrastructure.Identity;
using Claims.Infrastructure.Outbox;
using Claims.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Claims.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<ClaimsDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.EnableRetryOnFailure(3);
                sql.MigrationsAssembly(typeof(ClaimsDbContext).Assembly.FullName);
            }));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ClaimsDbContext>());

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));

        services.AddSingleton<IDateTimeProvider, SystemClock>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IClaimNumberGenerator, ClaimNumberGenerator>();

        var storageRoot = configuration["Storage:RootPath"] ?? "storage";
        var resolvedRoot = Path.IsPathRooted(storageRoot)
            ? storageRoot
            : Path.Combine(contentRootPath, storageRoot);

        services.AddSingleton<IFileStorage>(sp =>
            new LocalFileStorage(resolvedRoot, sp.GetRequiredService<ILogger<LocalFileStorage>>()));

        services.AddHostedService<OutboxPublisher>();

        return services;
    }
}
