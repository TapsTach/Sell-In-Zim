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

public sealed class RecordStockMovementTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public RecordStockMovementTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SaleInZimDbContext>().UseSqlite(_connection).Options;
        using var db = new SaleInZimDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private RecordStockMovement.Handler CreateHandler(SaleInZimDbContext db) =>
        new(db, new FakeCurrentUser(1), _timeProvider);

    private async Task<int> SeedProduct()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new CreateProduct.Handler(db, new FakeCurrentUser(1), _timeProvider);
        var result = await handler.HandleAsync(new CreateProduct.Request
        {
            Sku = "SKU-001", Name = "Mealie Meal 10kg", Price = 12.50m,
            UnitOfMeasure = "each", Status = ProductStatus.Active,
        }, CancellationToken.None);
        return result.Response!.Id;
    }

    private RecordStockMovement.Request Movement(
        int productId, StockMovementType type, int quantity) => new()
    {
        ProductId = productId,
        Type = type,
        Quantity = quantity,
    };

    [Fact]
    public async Task Receipt_then_issue_computes_on_hand()
    {
        var productId = await SeedProduct();
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var receipt = await handler.HandleAsync(
            Movement(productId, StockMovementType.Receipt, 100), CancellationToken.None);
        Assert.Null(receipt.Error);
        Assert.Equal(100, receipt.Response!.OnHand);

        var issue = await handler.HandleAsync(
            Movement(productId, StockMovementType.Issue, -30), CancellationToken.None);
        Assert.Null(issue.Error);
        Assert.Equal(70, issue.Response!.OnHand);
    }

    [Fact]
    public async Task Issue_beyond_on_hand_is_rejected()
    {
        var productId = await SeedProduct();
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        await handler.HandleAsync(
            Movement(productId, StockMovementType.Receipt, 20), CancellationToken.None);

        var result = await handler.HandleAsync(
            Movement(productId, StockMovementType.Issue, -50), CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Zero_quantity_is_rejected()
    {
        var productId = await SeedProduct();
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(
            Movement(productId, StockMovementType.Adjustment, 0), CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Receipt_with_negative_quantity_is_rejected()
    {
        var productId = await SeedProduct();
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(
            Movement(productId, StockMovementType.Receipt, -10), CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Movement_on_unknown_product_is_rejected()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(
            Movement(999, StockMovementType.Receipt, 10), CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
    }
}
