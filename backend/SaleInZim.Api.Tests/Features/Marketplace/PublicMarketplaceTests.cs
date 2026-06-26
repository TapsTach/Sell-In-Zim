using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SaleInZim.Api.Tests.Common;
using SaleInZim.Application.Features.Inventory;
using SaleInZim.Application.Features.Marketplace;
using SaleInZim.Application.Features.Products;
using SaleInZim.Domain.Inventory;
using SaleInZim.Domain.Products;
using SaleInZim.Infrastructure.Persistence;
using BusinessEntity = SaleInZim.Domain.Business.Business;

namespace SaleInZim.Api.Tests.Features.Marketplace;

public sealed class PublicMarketplaceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public PublicMarketplaceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SaleInZimDbContext>().UseSqlite(_connection).Options;
        using var db = new SaleInZimDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private async Task<int> SeedBusiness(bool visible)
    {
        await using var db = new SaleInZimDbContext(_options);
        var business = new BusinessEntity
        {
            Name = "Test Shop",
            Category = "Groceries",
            City = "Harare",
            IsMarketplaceVisible = visible,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
        };
        db.Businesses.Add(business);
        await db.SaveChangesAsync();
        return business.Id;
    }

    private async Task<int> SeedProduct(string sku, string name, decimal price, ProductStatus status = ProductStatus.Active)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new CreateProduct.Handler(db, new FakeCurrentUser(1), _timeProvider);
        var result = await handler.HandleAsync(new CreateProduct.Request
        {
            Sku = sku, Name = name, Price = price,
            UnitOfMeasure = "each", Status = status,
        }, CancellationToken.None);
        return result.Response!.Id;
    }

    private async Task SetListing(int id, bool visible, bool showPrice, bool showAvailability)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new SetMarketplaceListing.Handler(db, new FakeCurrentUser(1), _timeProvider);
        await handler.HandleAsync(id, new SetMarketplaceListing.Request(visible, showPrice, showAvailability), CancellationToken.None);
    }

    private async Task RecordReceipt(int productId, int quantity)
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = new RecordStockMovement.Handler(db, new FakeCurrentUser(1), _timeProvider);
        await handler.HandleAsync(new RecordStockMovement.Request
        {
            ProductId = productId, Type = StockMovementType.Receipt, Quantity = quantity,
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Public_shop_hides_price_and_availability_when_flags_are_off()
    {
        var businessId = await SeedBusiness(visible: true);
        var id = await SeedProduct("SKU-1", "Sugar 2kg", 4.50m);
        await RecordReceipt(id, 30);
        await SetListing(id, visible: true, showPrice: false, showAvailability: false);

        await using var db = new SaleInZimDbContext(_options);
        var shop = await new GetPublicShop.Handler(db).HandleAsync(businessId, CancellationToken.None);

        Assert.NotNull(shop);
        var card = Assert.Single(shop!.Products);
        Assert.Null(card.Price);
        Assert.Null(card.OnHand);
        // InStock is availability data — it must not leak when ShowAvailability is off.
        Assert.Null(card.InStock);
    }

    [Fact]
    public async Task Public_shop_shows_price_and_availability_when_flags_are_on()
    {
        var businessId = await SeedBusiness(visible: true);
        var id = await SeedProduct("SKU-2", "Cooking Oil 2L", 6.00m);
        await RecordReceipt(id, 12);
        await SetListing(id, visible: true, showPrice: true, showAvailability: true);

        await using var db = new SaleInZimDbContext(_options);
        var shop = await new GetPublicShop.Handler(db).HandleAsync(businessId, CancellationToken.None);

        var card = Assert.Single(shop!.Products);
        Assert.Equal(6.00m, card.Price);
        Assert.Equal(12, card.OnHand);
        Assert.True(card.InStock);
    }

    [Fact]
    public async Task Public_shop_returns_null_when_business_not_marketplace_visible()
    {
        var businessId = await SeedBusiness(visible: false);

        await using var db = new SaleInZimDbContext(_options);
        var shop = await new GetPublicShop.Handler(db).HandleAsync(businessId, CancellationToken.None);

        Assert.Null(shop);
    }

    [Fact]
    public async Task Public_product_returns_null_when_product_not_published()
    {
        await SeedBusiness(visible: true);
        var id = await SeedProduct("SKU-3", "Salt 1kg", 1.00m);
        // not published

        await using var db = new SaleInZimDbContext(_options);
        var product = await new GetPublicProduct.Handler(db).HandleAsync(id, CancellationToken.None);

        Assert.Null(product);
    }

    [Fact]
    public async Task Public_shop_excludes_inactive_products_even_when_visible()
    {
        var businessId = await SeedBusiness(visible: true);
        var inactive = await SeedProduct("SKU-IN", "Discontinued", 5.00m, ProductStatus.Inactive);
        await SetListing(inactive, visible: true, showPrice: true, showAvailability: true);

        await using var db = new SaleInZimDbContext(_options);
        var shop = await new GetPublicShop.Handler(db).HandleAsync(businessId, CancellationToken.None);

        Assert.NotNull(shop);
        // Inactive products cannot be sold (see CreateSale), so they must not be advertised.
        Assert.Empty(shop!.Products);
    }

    [Fact]
    public async Task Public_product_returns_null_when_inactive()
    {
        await SeedBusiness(visible: true);
        var inactive = await SeedProduct("SKU-IN2", "Discontinued", 5.00m, ProductStatus.Inactive);
        await SetListing(inactive, visible: true, showPrice: true, showAvailability: true);

        await using var db = new SaleInZimDbContext(_options);
        var product = await new GetPublicProduct.Handler(db).HandleAsync(inactive, CancellationToken.None);

        Assert.Null(product);
    }

    [Fact]
    public async Task Public_product_hides_price_when_show_price_off()
    {
        await SeedBusiness(visible: true);
        var id = await SeedProduct("SKU-4", "Flour 5kg", 8.00m);
        await SetListing(id, visible: true, showPrice: false, showAvailability: true);
        await RecordReceipt(id, 7);

        await using var db = new SaleInZimDbContext(_options);
        var product = await new GetPublicProduct.Handler(db).HandleAsync(id, CancellationToken.None);

        Assert.NotNull(product);
        Assert.Null(product!.Price);
        Assert.Equal(7, product.OnHand);
    }

    [Fact]
    public async Task Public_product_returns_null_when_no_visible_business()
    {
        await SeedBusiness(visible: false);
        var id = await SeedProduct("SKU-5", "Rice 2kg", 3.00m);
        await SetListing(id, visible: true, showPrice: true, showAvailability: true);

        await using var db = new SaleInZimDbContext(_options);
        var product = await new GetPublicProduct.Handler(db).HandleAsync(id, CancellationToken.None);

        Assert.Null(product);
    }

    [Fact]
    public async Task Bulk_visibility_publishes_selected_products()
    {
        await SeedBusiness(visible: true);
        var a = await SeedProduct("SKU-A", "Item A", 1.00m);
        var b = await SeedProduct("SKU-B", "Item B", 2.00m);
        var c = await SeedProduct("SKU-C", "Item C", 3.00m);

        await using (var db = new SaleInZimDbContext(_options))
        {
            var handler = new BulkSetMarketplaceVisibility.Handler(db, new FakeCurrentUser(1), _timeProvider);
            var result = await handler.HandleAsync(new BulkSetMarketplaceVisibility.Request
            {
                ProductIds = [a, b],
                IsMarketplaceVisible = true,
            }, CancellationToken.None);
            Assert.Equal(2, result.UpdatedCount);
        }

        await using var verify = new SaleInZimDbContext(_options);
        Assert.True((await verify.Products.FindAsync(a))!.IsMarketplaceVisible);
        Assert.True((await verify.Products.FindAsync(b))!.IsMarketplaceVisible);
        Assert.False((await verify.Products.FindAsync(c))!.IsMarketplaceVisible);
    }

    [Fact]
    public async Task Search_returns_published_products_honoring_flags()
    {
        await SeedBusiness(visible: true);
        var published = await SeedProduct("SKU-P", "Maputi", 0.50m);
        await SetListing(published, visible: true, showPrice: false, showAvailability: false);
        var hidden = await SeedProduct("SKU-H", "Hidden Item", 9.00m);

        await using var db = new SaleInZimDbContext(_options);
        var results = await new SearchMarketplace.Handler(db).HandleAsync(null, CancellationToken.None);

        var row = Assert.Single(results);
        Assert.Equal(published, row.Id);
        Assert.Null(row.Price);
        Assert.DoesNotContain(results, r => r.Id == hidden);
    }
}
