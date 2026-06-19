using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Api.Common.Errors;
using SaleInZim.Domain.Users;
using SaleInZim.Infrastructure;
using SaleInZim.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();
builder.AddApiAuthentication();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddValidation();
builder.Services.AddHandlers();
builder.Services.AddOpenApi();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// Must run first so it catches exceptions from every downstream middleware/endpoint,
// in ALL environments (including Development), replacing the default developer page.
app.UseExceptionHandler();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapOpenApi().AllowAnonymous();
app.MapEndpoints();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SaleInZimDbContext>();
    await db.Database.MigrateAsync();

    // Dev-only seed: a usable Owner account when the user table is empty.
    if (!await db.Users.AnyAsync())
    {
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
        var owner = new UserAccount
        {
            Email = "owner@saleinzim.local",
            Username = "owner",
            Role = UserRole.Owner,
            Status = UserAccountStatus.Active,
            CreatedAtUtc = DateTime.UtcNow,
        };
        owner.PasswordHash = hasher.HashPassword(owner, "Admin#12345");
        db.Users.Add(owner);
        await db.SaveChangesAsync();
    }
}

app.Run();
