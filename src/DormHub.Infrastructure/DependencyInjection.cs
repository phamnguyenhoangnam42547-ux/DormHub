using DormHub.Application.Abstractions;
using DormHub.Application.Services;
using DormHub.Infrastructure.Persistence;
using DormHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DormHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDormHub(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.Configure<JwtOptions>(config.GetSection("Jwt"));
        services.Configure<QrOptions>(config.GetSection("Qr"));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IQrTokenService, HmacQrTokenService>();
        services.AddSingleton<IQrImageRenderer, QrCoderImageRenderer>();

        services.AddScoped<AuthService>();
        services.AddScoped<StudentService>();
        services.AddScoped<RoomService>();
        services.AddScoped<ContractService>();
        services.AddScoped<InvoiceService>();
        services.AddScoped<GateService>();
        return services;
    }
}
