using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Users;
using SaleInZim.Infrastructure.Email;
using SaleInZim.Infrastructure.Persistence;
using SaleInZim.Infrastructure.Security;
using SaleInZim.Infrastructure.Storage;

namespace SaleInZim.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers all Infrastructure services. Connection strings/clients come from Aspire
    /// service discovery ("saleinzimdb" MySQL database, "files" blob storage) — never appsettings.
    /// </summary>
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddMySqlDbContext<SaleInZimDbContext>("saleinzimdb");
        builder.Services.AddScoped<ISaleInZimDbContext>(sp => sp.GetRequiredService<SaleInZimDbContext>());

        builder.AddAzureBlobServiceClient("files");
        builder.Services.AddSingleton<IFileStorage, BlobFileStorage>();

        builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
        builder.Services.AddSingleton<ITokenService, JwtTokenService>();

        builder.Services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        builder.Services.AddSingleton<IEmailSender, LoggingEmailSender>();

        return builder;
    }
}
