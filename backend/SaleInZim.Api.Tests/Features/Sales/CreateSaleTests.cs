using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SaleInZim.Api.Tests.Common;
using SaleInZim.Application.Features.Inventory;
using SaleInZim.Application.Features.Products;
using SaleInZim.Application.Features.Sales;
using SaleInZim.Domain.Inventory;
using SaleInZim.Domain.Products;
using SaleInZim.Domain.Sales;
using SaleInZim.Infrastructure.Persistence;

namespace SaleInZim.Api.Tests.Features.Sales;

public sealed class CreateSaleTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public CreateSaleTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SaleInZimDbContext>().UseSqlite(_connection).Options;
        using var db = new SaleInZimDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private CreateSale.Handler CreateHandler(SaleInZimDbContext db) =>
        new(db, new FakeCurrentUser(1), _timeProvider);

    /// <summary>Seeds an active product priced at <paramref name="price"/> and returns its id.</summary>
    private async Task<int> SeedProduct(string sku = "SKU-001", decimal price = 10m)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new CreateProduct.Handler(db, new FakeCurrentUser(1), _timeProvider);
        var result = await handler.HandleAsync(new CreateProduct.Request
        {
            Sku = sku, Name = $"Product {sku}", Price = price,
            UnitOfMeasure = "each", Status = ProductStatus.Active,
        }, CancellationToken.None);
        return result.Response!.Id;
    }

    private async Task ReceiveStock(int productId, int quantity)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new RecordStockMovement.Handler(db, new FakeCurrentUser(1), _timeProvider);
        await handler.HandleAsync(new RecordStockMovement.Request
        {
            ProductId = productId, Type = StockMovementType.Receipt, Quantity = quantity,
        }, CancellationToken.None);
    }

    private async Task<int> OnHand(int productId)
    {
        await using var db = new SaleInZimDbContext(_options);
        return await db.StockMovements.Where(m => m.ProductId == productId).SumAsync(m => m.Quantity);
    }

    [Fact]
    public async Task Completed_sale_deducts_stock_and_persists_lines_and_payments()
    {
        var productId = await SeedProduct(price: 10m);
        await ReceiveStock(productId, 100);

        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(new CreateSale.Request
        {
            Lines = [new CreateSale.LineRequest { ProductId = productId, Quantity = 30 }],
            Payments = [new CreateSale.PaymentRequest { Method = PaymentMethod.Cash, Amount = 300m }],
        }, CancellationToken.None);

        Assert.Null(result.Error);
        Assert.NotNull(result.Response);
        Assert.Equal("S-000001", result.Response!.Number);
        Assert.Equal(300m, result.Response.Total);
        Assert.Equal("Completed", result.Response.Status);

        // On-hand drops by exactly the sold quantity (100 - 30).
        Assert.Equal(70, await OnHand(productId));

        await using var verify = new SaleInZimDbContext(_options);
        var sale = await verify.Sales.Include(s => s.Lines).Include(s => s.Payments).SingleAsync();
        Assert.Single(sale.Lines);
        Assert.Single(sale.Payments);
        Assert.Equal(-30, await verify.StockMovements
            .Where(m => m.Type == StockMovementType.Issue).SumAsync(m => m.Quantity));
    }

    [Fact]
    public async Task Sale_is_rejected_when_stock_is_insufficient_and_nothing_is_deducted()
    {
        var productId = await SeedProduct(price: 10m);
        await ReceiveStock(productId, 20);

        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(new CreateSale.Request
        {
            Lines = [new CreateSale.LineRequest { ProductId = productId, Quantity = 50 }],
            Payments = [new CreateSale.PaymentRequest { Method = PaymentMethod.Cash, Amount = 500m }],
        }, CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);

        // No partial deduction: on-hand is untouched and no sale rows exist.
        Assert.Equal(20, await OnHand(productId));
        await using var verify = new SaleInZimDbContext(_options);
        Assert.Equal(0, await verify.Sales.CountAsync());
        Assert.Equal(0, await verify.StockMovements.CountAsync(m => m.Type == StockMovementType.Issue));
    }

    [Fact]
    public async Task Multi_line_sale_is_rejected_whole_when_one_line_is_short()
    {
        var a = await SeedProduct("SKU-A", 10m);
        var b = await SeedProduct("SKU-B", 5m);
        await ReceiveStock(a, 100);
        await ReceiveStock(b, 2); // not enough for the requested 10

        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(new CreateSale.Request
        {
            Lines =
            [
                new CreateSale.LineRequest { ProductId = a, Quantity = 5 },
                new CreateSale.LineRequest { ProductId = b, Quantity = 10 },
            ],
            Payments = [new CreateSale.PaymentRequest { Method = PaymentMethod.Cash, Amount = 100m }],
        }, CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);

        // The well-stocked line A must NOT have been deducted.
        Assert.Equal(100, await OnHand(a));
        Assert.Equal(2, await OnHand(b));
    }

    [Fact]
    public async Task Sale_uses_product_price_when_unit_price_omitted()
    {
        var productId = await SeedProduct(price: 12.50m);
        await ReceiveStock(productId, 10);

        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(new CreateSale.Request
        {
            Lines = [new CreateSale.LineRequest { ProductId = productId, Quantity = 2 }],
            Payments = [new CreateSale.PaymentRequest { Method = PaymentMethod.Cash, Amount = 25m }],
        }, CancellationToken.None);

        Assert.Null(result.Error);
        Assert.Equal(25m, result.Response!.Total);
        Assert.Equal(12.50m, result.Response.Lines[0].UnitPrice);
    }

    [Fact]
    public async Task Payments_not_matching_total_are_rejected()
    {
        var productId = await SeedProduct(price: 10m);
        await ReceiveStock(productId, 10);

        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(new CreateSale.Request
        {
            Lines = [new CreateSale.LineRequest { ProductId = productId, Quantity = 2 }],
            Payments = [new CreateSale.PaymentRequest { Method = PaymentMethod.Cash, Amount = 15m }],
        }, CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Credit_payment_requires_a_credit_customer()
    {
        var productId = await SeedProduct(price: 10m);
        await ReceiveStock(productId, 10);

        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        // No customer attached -> credit payment is rejected.
        var result = await handler.HandleAsync(new CreateSale.Request
        {
            Lines = [new CreateSale.LineRequest { ProductId = productId, Quantity = 1 }],
            Payments = [new CreateSale.PaymentRequest { Method = PaymentMethod.Credit, Amount = 10m }],
        }, CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Inactive_product_cannot_be_sold()
    {
        await using (var seed = new SaleInZimDbContext(_options))
        {
            var create = new CreateProduct.Handler(seed, new FakeCurrentUser(1), _timeProvider);
            await create.HandleAsync(new CreateProduct.Request
            {
                Sku = "SKU-INACTIVE", Name = "Old Product", Price = 10m,
                UnitOfMeasure = "each", Status = ProductStatus.Inactive,
            }, CancellationToken.None);
        }

        int productId;
        await using (var lookup = new SaleInZimDbContext(_options))
        {
            productId = await lookup.Products.Where(p => p.Sku == "SKU-INACTIVE").Select(p => p.Id).SingleAsync();
        }
        await ReceiveStock(productId, 10);

        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(new CreateSale.Request
        {
            Lines = [new CreateSale.LineRequest { ProductId = productId, Quantity = 1 }],
            Payments = [new CreateSale.PaymentRequest { Method = PaymentMethod.Cash, Amount = 10m }],
        }, CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
    }
}
