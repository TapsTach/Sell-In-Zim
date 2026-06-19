using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SaleInZim.Api.Tests.Common;
using SaleInZim.Application.Features.Products;
using SaleInZim.Domain.Products;
using SaleInZim.Infrastructure.Persistence;

namespace SaleInZim.Api.Tests.Features.Products;

public sealed class CreateProductTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 6, 12, 8, 0, 0, TimeSpan.Zero));

    public CreateProductTests()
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

    private static CreateProduct.Request ValidRequest(string sku = "SKU-001", string name = "Mealie Meal 10kg") => new()
    {
        Sku = sku,
        Name = name,
        Price = 12.50m,
        UnitOfMeasure = "each",
        Barcode = "6001234567890",
        Status = ProductStatus.Active,
    };

    [Fact]
    public async Task Create_succeeds_and_persists_the_product()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(ValidRequest(), CancellationToken.None);

        Assert.Null(result.Error);
        Assert.NotNull(result.Response);
        Assert.Equal("SKU-001", result.Response!.Sku);

        var product = await db.Products.SingleAsync();
        Assert.Equal("Mealie Meal 10kg", product.Name);
        Assert.Equal(12.50m, product.Price);
        Assert.Equal(ProductStatus.Active, product.Status);
        Assert.Equal(_timeProvider.GetUtcNow().UtcDateTime, product.CreatedAtUtc);
    }

    [Fact]
    public async Task Duplicate_sku_is_rejected()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        await handler.HandleAsync(ValidRequest(), CancellationToken.None);
        var second = await handler.HandleAsync(
            ValidRequest() with { Name = "Different name" }, CancellationToken.None);

        Assert.Null(second.Response);
        Assert.NotNull(second.Error);
        Assert.Equal(1, await db.Products.CountAsync());
    }

    [Fact]
    public async Task Unknown_category_is_rejected()
    {
        await using var db = new SaleInZimDbContext(_options);
        var handler = CreateHandler(db);

        var result = await handler.HandleAsync(
            ValidRequest() with { CategoryId = 999 }, CancellationToken.None);

        Assert.Null(result.Response);
        Assert.NotNull(result.Error);
        Assert.Equal(0, await db.Products.CountAsync());
    }
}
