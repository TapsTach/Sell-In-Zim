using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SaleInZim.Api.Tests.Common;
using SaleInZim.Application.Features.Customers;
using SaleInZim.Infrastructure.Persistence;

namespace SaleInZim.Api.Tests.Features.Customers;

public sealed class GetCustomersTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public GetCustomersTests()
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

    private async Task Seed()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        await handler.HandleAsync(new CreateCustomer.Request
        {
            FullName = "Tendai Moyo", Phone = "+263771234567", Email = "tendai@example.com",
        }, CancellationToken.None);

        await handler.HandleAsync(new CreateCustomer.Request
        {
            FullName = "Rudo Chikore", Phone = "+263772000000", Email = "rudo@example.com",
        }, CancellationToken.None);

        await handler.HandleAsync(new CreateCustomer.Request
        {
            FullName = "Blessing Ncube", Phone = "+263773111222", Email = "blessing@example.com",
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Returns_all_created_customers_ordered_by_full_name()
    {
        await Seed();
        await using var db = new SaleInZimDbContext(_options);
        var handler = new GetCustomers.Handler(db);

        var results = await handler.HandleAsync(search: null, CancellationToken.None);

        Assert.Equal(3, results.Count);
        Assert.Equal(["Blessing Ncube", "Rudo Chikore", "Tendai Moyo"],
            results.Select(r => r.FullName));
    }

    [Fact]
    public async Task Filters_by_search_over_full_name_phone_and_email()
    {
        await Seed();
        await using var db = new SaleInZimDbContext(_options);
        var handler = new GetCustomers.Handler(db);

        var byName = await handler.HandleAsync("Rudo", CancellationToken.None);
        Assert.Equal("Rudo Chikore", Assert.Single(byName).FullName);

        var byPhone = await handler.HandleAsync("+263771234567", CancellationToken.None);
        Assert.Equal("Tendai Moyo", Assert.Single(byPhone).FullName);

        var byEmail = await handler.HandleAsync("blessing@example.com", CancellationToken.None);
        Assert.Equal("Blessing Ncube", Assert.Single(byEmail).FullName);
    }
}
