using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SaleInZim.Domain.Users;
using SaleInZim.Infrastructure.Persistence;
using SaleInZim.Infrastructure.Security;

namespace SaleInZim.Api.Common.Auth;

public static class AuthenticationSetup
{
    /// <summary>Rate limiting policy applied to the anonymous auth endpoints.</summary>
    public const string AuthRateLimitPolicy = "auth";

    public static IHostApplicationBuilder AddApiAuthentication(this IHostApplicationBuilder builder)
    {
        var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwt.Key))
        {
            throw new InvalidOperationException(
                "Jwt:Key is not configured. Set it via environment/secret store " +
                "(a dev-only key ships in appsettings.Development.json).");
        }

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "sub",
                    RoleClaimType = "role",
                };
                options.Events = new JwtBearerEvents
                {
                    // Deactivated (or deleted) accounts must fail authentication immediately,
                    // including sessions whose access token has not yet expired.
                    OnTokenValidated = async context =>
                    {
                        if (!int.TryParse(context.Principal?.FindFirst("sub")?.Value, out var userId))
                        {
                            context.Fail("Invalid token subject.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices
                            .GetRequiredService<SaleInZimDbContext>();
                        var isActive = await db.Users
                            .AsNoTracking()
                            .AnyAsync(u => u.Id == userId && u.Status == UserAccountStatus.Active);
                        if (!isActive)
                        {
                            context.Fail("Account is not active.");
                        }
                    },
                };
            });

        builder.Services.AddAppAuthorization();

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<Application.Abstractions.ICurrentUser, HttpCurrentUser>();

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AuthRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }));
        });

        return builder;
    }
}
