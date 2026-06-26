using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SaleInZim.Api.Tests.Common;
using SaleInZim.Application.Features.Customers;
using SaleInZim.Infrastructure.Persistence;

namespace SaleInZim.Api.Tests.Features.Customers;

public sealed class CreateCustomerTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public CreateCustomerTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SaleInZimDbContext>().UseSqlite(_connection).Options;
        using var db = new SaleInZimDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private CreateCustomer.Handler CreateHandler(SaleInZimDbContext db) =>
        new(db, new FakeCurrentUser(1), _timeProvider);

    private static CreateCustomer.Request ValidRequest(string fullName = "Tendai Moyo") => new()
    {
        FullName = fullName,
        Phone = "+263771234567",
        Email = "tendai@example.com",
        Address = "12 Samora Machel Ave, Harare",
        Notes = "Prefers WhatsApp",
        IsCreditCustomer = true,
    };

    [Fact]
    public async Task Create_succeeds_and_persists_the_customer()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var response = await handler.HandleAsync(ValidRequest(), CancellationToken.None);

        Assert.Equal("Tendai Moyo", response.FullName);
        Assert.True(response.IsCreditCustomer);

        var customer = await db.Customers.SingleAsync();
        Assert.Equal("Tendai Moyo", customer.FullName);
        Assert.Equal("+263771234567", customer.Phone);
        Assert.Equal("tendai@example.com", customer.Email);
        Assert.Equal(_timeProvider.GetUtcNow().UtcDateTime, customer.CreatedAtUtc);
    }

    [Fact]
    public async Task Create_trims_whitespace_on_all_fields()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        await handler.HandleAsync(new CreateCustomer.Request
        {
            FullName = "  Rudo Chikore  ",
            Phone = "  +263772000000  ",
            Email = "  rudo@example.com  ",
            Address = "  5 Leopold Takawira St  ",
            Notes = "  VIP  ",
        }, CancellationToken.None);

        var customer = await db.Customers.SingleAsync();
        Assert.Equal("Rudo Chikore", customer.FullName);
        Assert.Equal("+263772000000", customer.Phone);
        Assert.Equal("rudo@example.com", customer.Email);
        Assert.Equal("5 Leopold Takawira St", customer.Address);
        Assert.Equal("VIP", customer.Notes);
    }
}
