using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Infrastructure.Persistence;
using PGManagement.Infrastructure.Security;
using PGManagement.Infrastructure.Services;
using PGManagement.Infrastructure.Storage;

namespace PGManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
                sqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var configuredStoragePath = configuration["Storage:RootPath"] ?? "../storage";
        var fullStoragePath = Path.IsPathRooted(configuredStoragePath)
            ? configuredStoragePath
            : Path.GetFullPath(Path.Combine(contentRootPath, configuredStoragePath));

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ISecureTokenService, SecureTokenService>();
        services.AddSingleton<IFileStorageService>(_ => new LocalPrivateFileStorageService(fullStoragePath));
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        return services;
    }
}
