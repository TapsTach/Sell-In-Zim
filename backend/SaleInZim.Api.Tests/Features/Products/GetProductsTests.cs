using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SaleInZim.Api.Tests.Common;
using SaleInZim.Application.Features.Products;
using SaleInZim.Domain.Products;
using SaleInZim.Infrastructure.Persistence;

namespace SaleInZim.Api.Tests.Features.Products;

public sealed class GetProductsTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public GetProductsTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SaleInZimDbContext>().UseSqlite(_connection).Options;
        using var db = new SaleInZimDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private CreateProduct.Handler CreateHandler(SaleInZimDbContext db) =>
        new(db, new FakeCurrentUser(1), _timeProvider);

    private async Task Seed()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        await handler.HandleAsync(new CreateProduct.Request
        {
            Sku = "SKU-001", Name = "Mealie Meal 10kg", Price = 12.50m,
            UnitOfMeasure = "each", Barcode = "6001234567890", Status = ProductStatus.Active,
        }, CancellationToken.None);

        await handler.HandleAsync(new CreateProduct.Request
        {
            Sku = "SKU-002", Name = "Cooking Oil 2L", Price = 4.25m,
            UnitOfMeasure = "each", Barcode = "6009876543210", Status = ProductStatus.Active,
        }, CancellationToken.None);

        await handler.HandleAsync(new CreateProduct.Request
        {
            Sku = "SKU-003", Name = "Discontinued Soap", Price = 1.00m,
            UnitOfMeasure = "each", Status = ProductStatus.Inactive,
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Returns_all_created_products_ordered_by_name()
    {
        await Seed();
        await using var db = new SaleInZimDbContext(_options);
        var handler = new GetProducts.Handler(db);

        var results = await handler.HandleAsync(search: null, status: null, CancellationToken.None);

        Assert.Equal(3, results.Count);
        Assert.Equal(["Cooking Oil 2L", "Discontinued Soap", "Mealie Meal 10kg"],
            results.Select(r => r.Name));
    }

    [Fact]
    public async Task Filters_by_search_over_name_sku_and_barcode()
    {
        await Seed();
        await using var db = new SaleInZimDbContext(_options);
        var handler = new GetProducts.Handler(db);

        var byName = await handler.HandleAsync("Oil", status: null, CancellationToken.None);
        Assert.Equal("Cooking Oil 2L", Assert.Single(byName).Name);

        var bySku = await handler.HandleAsync("SKU-001", status: null, CancellationToken.None);
        Assert.Equal("Mealie Meal 10kg", Assert.Single(bySku).Name);

        var byBarcode = await handler.HandleAsync("6009876543210", status: null, CancellationToken.None);
        Assert.Equal("Cooking Oil 2L", Assert.Single(byBarcode).Name);
    }

    [Fact]
    public async Task Filters_by_status()
    {
        await Seed();
        await using var db = new SaleInZimDbContext(_options);
        var handler = new GetProducts.Handler(db);

        var active = await handler.HandleAsync(search: null, ProductStatus.Active, CancellationToken.None);
        Assert.Equal(2, active.Count);
        Assert.All(active, r => Assert.Equal("Active", r.Status));

        var inactive = await handler.HandleAsync(search: null, ProductStatus.Inactive, CancellationToken.None);
        Assert.Equal("Discontinued Soap", Assert.Single(inactive).Name);
    }
}
