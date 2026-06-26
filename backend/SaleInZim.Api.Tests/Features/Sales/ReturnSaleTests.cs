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

public sealed class ReturnSaleTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public ReturnSaleTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SaleInZimDbContext>().UseSqlite(_connection).Options;
        using var db = new SaleInZimDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private async Task<int> SeedProductWithStock(decimal price, int stock)
    {
        int productId;
        await using (var db = new SaleInZimDbContext(_options))
        {
            var create = new CreateProduct.Handler(db, new FakeCurrentUser(1), _timeProvider);
            var result = await create.HandleAsync(new CreateProduct.Request
            {
                Sku = "SKU-001", Name = "Product", Price = price,
                UnitOfMeasure = "each", Status = ProductStatus.Active,
            }, CancellationToken.None);
            productId = result.Response!.Id;
        }

        await using (var db = new SaleInZimDbContext(_options))
        {
            var record = new RecordStockMovement.Handler(db, new FakeCurrentUser(1), _timeProvider);
            await record.HandleAsync(new RecordStockMovement.Request
            {
                ProductId = productId, Type = StockMovementType.Receipt, Quantity = stock,
            }, CancellationToken.None);
        }

        return productId;
    }

    private async Task<int> CompleteSale(int productId, int quantity, decimal unitPrice)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new CreateSale.Handler(db, new FakeCurrentUser(1), _timeProvider);
        var result = await handler.HandleAsync(new CreateSale.Request
        {
            Lines = [new CreateSale.LineRequest { ProductId = productId, Quantity = quantity }],
            Payments = [new CreateSale.PaymentRequest { Method = PaymentMethod.Cash, Amount = unitPrice * quantity }],
        }, CancellationToken.None);
        return result.Response!.Id;
    }

    private async Task<int> OnHand(int productId)
    {
        await using var db = new SaleInZimDbContext(_options);
        return await db.StockMovements.Where(m => m.ProductId == productId).SumAsync(m => m.Quantity);
    }

    [Fact]
    public async Task Return_restocks_items_and_flips_status_to_returned()
    {
        var productId = await SeedProductWithStock(10m, 100);
        var saleId = await CompleteSale(productId, 30, 10m);

        Assert.Equal(70, await OnHand(productId)); // sold 30 of 100

        await using var db = new SaleInZimDbContext(_options);
        var handler = new ReturnSale.Handler(db, new FakeCurrentUser(1), _timeProvider);
        var result = await handler.HandleAsync(saleId, CancellationToken.None);

        Assert.Null(result.Error);
        Assert.False(result.NotFound);
        Assert.Equal("Returned", result.Response!.Status);

        // Stock is restored to the pre-sale level.
        Assert.Equal(100, await OnHand(productId));

        await using var verify = new SaleInZimDbContext(_options);
        var sale = await verify.Sales.SingleAsync(s => s.Id == saleId);
        Assert.Equal(SaleStatus.Returned, sale.Status);
    }

    [Fact]
    public async Task Return_of_unknown_sale_is_not_found()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new ReturnSale.Handler(db, new FakeCurrentUser(1), _timeProvider);

        var result = await handler.HandleAsync(999, CancellationToken.None);

        Assert.True(result.NotFound);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task Returning_an_already_returned_sale_is_rejected()
    {
        var productId = await SeedProductWithStock(10m, 100);
        var saleId = await CompleteSale(productId, 10, 10m);

        await using (var db = new SaleInZimDbContext(_options))
        {
            var handler = new ReturnSale.Handler(db, new FakeCurrentUser(1), _timeProvider);
            await handler.HandleAsync(saleId, CancellationToken.None);
        }

        await using var second = new SaleInZimDbContext(_options);
        var secondHandler = new ReturnSale.Handler(second, new FakeCurrentUser(1), _timeProvider);
        var result = await secondHandler.HandleAsync(saleId, CancellationToken.None);

        Assert.False(result.NotFound);
        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
        Assert.Equal(100, await OnHand(productId)); // no double restock
    }
}
