using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SaleInZim.Api.Tests.Common;
using SaleInZim.Application.Features.Inventory;
using SaleInZim.Application.Features.Products;
using SaleInZim.Domain.Inventory;
using SaleInZim.Domain.Products;
using SaleInZim.Infrastructure.Persistence;

namespace SaleInZim.Api.Tests.Features.Inventory;

public sealed class GetInventoryOverviewTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public GetInventoryOverviewTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SaleInZimDbContext>().UseSqlite(_connection).Options;
        using var db = new SaleInZimDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private async Task<int> SeedProduct(string sku, string name)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new CreateProduct.Handler(db, new FakeCurrentUser(1), _timeProvider);
        var result = await handler.HandleAsync(new CreateProduct.Request
        {
            Sku = sku, Name = name, Price = 1.00m,
            UnitOfMeasure = "each", Status = ProductStatus.Active,
        }, CancellationToken.None);
        return result.Response!.Id;
    }

    private async Task RecordMovement(int productId, StockMovementType type, int quantity)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new RecordStockMovement.Handler(db, new FakeCurrentUser(1), _timeProvider);
        await handler.HandleAsync(new RecordStockMovement.Request
        {
            ProductId = productId, Type = type, Quantity = quantity,
        }, CancellationToken.None);
    }

    private async Task SetThreshold(int productId, int threshold)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new SetReorderThreshold.Handler(db, new FakeCurrentUser(1), _timeProvider);
        await handler.HandleAsync(new SetReorderThreshold.Request
        {
            ProductId = productId, ReorderThreshold = threshold,
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Low_stock_product_is_flagged_and_appears_in_low_stock_list()
    {
        var lowId = await SeedProduct("SKU-LOW", "Low Stock Item");
        await SetThreshold(lowId, 10);
        await RecordMovement(lowId, StockMovementType.Receipt, 5);

        var safeId = await SeedProduct("SKU-SAFE", "Safe Item");
        await RecordMovement(safeId, StockMovementType.Receipt, 100);

        await using var db = new SaleInZimDbContext(_options);

        var overview = await new GetInventoryOverview.Handler(db)
            .HandleAsync(lowStockOnly: false, CancellationToken.None);

        var low = Assert.Single(overview, r => r.ProductId == lowId);
        Assert.Equal(5, low.OnHand);
        Assert.True(low.IsLowStock);

        var safe = Assert.Single(overview, r => r.ProductId == safeId);
        Assert.False(safe.IsLowStock);

        var lowStock = await new GetLowStockProducts.Handler(db).HandleAsync(CancellationToken.None);
        Assert.Equal(lowId, Assert.Single(lowStock).ProductId);

        var filtered = await new GetInventoryOverview.Handler(db)
            .HandleAsync(lowStockOnly: true, CancellationToken.None);
        Assert.Equal(lowId, Assert.Single(filtered).ProductId);
    }

    [Fact]
    public async Task Product_with_zero_threshold_is_never_low_stock()
    {
        var id = await SeedProduct("SKU-ZERO", "Zero Threshold Item");
        await RecordMovement(id, StockMovementType.Receipt, 1);

        await using var db = new SaleInZimDbContext(_options);

        var overview = await new GetInventoryOverview.Handler(db)
            .HandleAsync(lowStockOnly: false, CancellationToken.None);
        Assert.False(Assert.Single(overview, r => r.ProductId == id).IsLowStock);

        var lowStock = await new GetLowStockProducts.Handler(db).HandleAsync(CancellationToken.None);
        Assert.Empty(lowStock);
    }
}
