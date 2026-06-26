using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Features.Reports;
using SaleInZim.Domain.Inventory;
using SaleInZim.Domain.Products;
using SaleInZim.Domain.Sales;
using SaleInZim.Infrastructure.Persistence;

namespace SaleInZim.Api.Tests.Features.Reports;

/// <summary>
/// Read-only reporting aggregations over the operational tables. Sales are seeded directly through
/// the DbContext so the tests can control Status, SoldAtUtc and payments precisely (including
/// Returned sales, which must be excluded from every figure).
/// </summary>
public sealed class ReportsTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SaleInZimDbContext> _options;

    public ReportsTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SaleInZimDbContext>().UseSqlite(_connection).Options;
        using var db = new SaleInZimDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private async Task<int> SeedProduct(string sku, string name, decimal price, int reorderThreshold = 0)
    {
        await using var db = new SaleInZimDbContext(_options);
        var product = new Product
        {
            Sku = sku,
            Name = name,
            Price = price,
            UnitOfMeasure = "each",
            Status = ProductStatus.Active,
            ReorderThreshold = reorderThreshold,
            CreatedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }

    private async Task RecordMovement(int productId, StockMovementType type, int quantity)
    {
        await using var db = new SaleInZimDbContext(_options);
        db.StockMovements.Add(new StockMovement
        {
            ProductId = productId,
            Type = type,
            Quantity = quantity,
            OccurredAtUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            RecordedByUserId = 1,
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Seeds one sale with a single line and a single payment.</summary>
    private async Task SeedSale(
        string number,
        DateTime soldAtUtc,
        SaleStatus status,
        int productId,
        int quantity,
        decimal unitPrice,
        decimal discount,
        decimal tax,
        PaymentMethod paymentMethod)
    {
        await using var db = new SaleInZimDbContext(_options);
        var lineTotal = unitPrice * quantity;
        var subtotal = lineTotal;
        var total = subtotal - discount + tax;
        db.Sales.Add(new Sale
        {
            Number = number,
            SoldAtUtc = soldAtUtc,
            CashierUserId = 1,
            Subtotal = subtotal,
            Discount = discount,
            Tax = tax,
            Total = total,
            Status = status,
            Lines =
            [
                new SaleLineItem
                {
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = unitPrice,
                    LineTotal = lineTotal,
                },
            ],
            Payments = [new SalePayment { Method = paymentMethod, Amount = total }],
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Sales_report_totals_exclude_returned_sales_and_bucket_by_day()
    {
        var p = await SeedProduct("SKU-1", "Widget", 10m);

        // Two completed sales on the same day, one on the next day, plus one returned (must be ignored).
        await SeedSale("S-1", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 2, 10m, discount: 0m, tax: 1m, PaymentMethod.Cash);
        await SeedSale("S-2", new DateTime(2026, 6, 1, 15, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 3, 10m, discount: 5m, tax: 0m, PaymentMethod.Card);
        await SeedSale("S-3", new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 1, 10m, discount: 0m, tax: 0m, PaymentMethod.Cash);
        await SeedSale("S-R", new DateTime(2026, 6, 1, 11, 0, 0, DateTimeKind.Utc),
            SaleStatus.Returned, p, 5, 10m, discount: 0m, tax: 0m, PaymentMethod.Cash);

        await using var db = new SaleInZimDbContext(_options);
        var result = await new GetSalesReport.Handler(db)
            .HandleAsync(new GetSalesReport.Request { Period = GetSalesReport.Period.Daily }, CancellationToken.None);

        // Grand totals: 3 completed sales. Gross = 20 + 30 + 10 = 60; Discount = 5; Tax = 1;
        // Net = 21 + 25 + 10 = 56.
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(60m, result.TotalGross);
        Assert.Equal(5m, result.TotalDiscount);
        Assert.Equal(1m, result.TotalTax);
        Assert.Equal(56m, result.TotalNet);

        // Two daily buckets, ordered ascending.
        Assert.Equal(2, result.Buckets.Count);
        var june1 = Assert.Single(result.Buckets, b => b.Period == "2026-06-01");
        Assert.Equal(2, june1.Count);
        Assert.Equal(50m, june1.Gross);
        Assert.Equal(46m, june1.Net);
        var june2 = Assert.Single(result.Buckets, b => b.Period == "2026-06-02");
        Assert.Equal(1, june2.Count);
    }

    [Fact]
    public async Task Sales_report_respects_the_date_range_filter()
    {
        var p = await SeedProduct("SKU-1", "Widget", 10m);
        await SeedSale("S-1", new DateTime(2026, 5, 31, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 1, 10m, 0m, 0m, PaymentMethod.Cash);
        await SeedSale("S-2", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 1, 10m, 0m, 0m, PaymentMethod.Cash);

        await using var db = new SaleInZimDbContext(_options);
        var result = await new GetSalesReport.Handler(db).HandleAsync(new GetSalesReport.Request
        {
            Period = GetSalesReport.Period.Daily,
            From = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
        }, CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("2026-06-01", Assert.Single(result.Buckets).Period);
    }

    [Fact]
    public async Task Payment_method_breakdown_sums_per_method_and_excludes_returns()
    {
        var p = await SeedProduct("SKU-1", "Widget", 10m);
        await SeedSale("S-1", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 2, 10m, 0m, 0m, PaymentMethod.Cash);   // total 20
        await SeedSale("S-2", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 3, 10m, 0m, 0m, PaymentMethod.Cash);   // total 30
        await SeedSale("S-3", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 1, 10m, 0m, 0m, PaymentMethod.Card);   // total 10
        await SeedSale("S-R", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Returned, p, 9, 10m, 0m, 0m, PaymentMethod.Cash);    // ignored

        await using var db = new SaleInZimDbContext(_options);
        var result = await new GetSalesByPaymentMethod.Handler(db)
            .HandleAsync(new GetSalesByPaymentMethod.Request(), CancellationToken.None);

        // Every method present (zero-filled), with the populated ones summed correctly.
        Assert.Equal(5, result.Rows.Count);
        Assert.Equal(50m, Assert.Single(result.Rows, r => r.Method == "Cash").Amount);
        Assert.Equal(2, Assert.Single(result.Rows, r => r.Method == "Cash").Count);
        Assert.Equal(10m, Assert.Single(result.Rows, r => r.Method == "Card").Amount);
        Assert.Equal(0m, Assert.Single(result.Rows, r => r.Method == "MobileMoney").Amount);
        Assert.Equal(60m, result.TotalAmount);
    }

    [Fact]
    public async Task Inventory_on_hand_valuation_is_sum_of_on_hand_times_price()
    {
        var a = await SeedProduct("SKU-A", "Apple", 2.50m);
        var b = await SeedProduct("SKU-B", "Banana", 1.00m);
        await RecordMovement(a, StockMovementType.Opening, 10);
        await RecordMovement(a, StockMovementType.Issue, -4);   // on-hand 6 -> 6 * 2.50 = 15
        await RecordMovement(b, StockMovementType.Receipt, 20); // on-hand 20 -> 20 * 1.00 = 20

        await using var db = new SaleInZimDbContext(_options);
        var result = await new GetInventoryOnHandReport.Handler(db).HandleAsync(CancellationToken.None);

        var apple = Assert.Single(result.Rows, r => r.Sku == "SKU-A");
        Assert.Equal(6, apple.OnHand);
        Assert.Equal(15m, apple.Valuation);
        var banana = Assert.Single(result.Rows, r => r.Sku == "SKU-B");
        Assert.Equal(20m, banana.OnHand);
        Assert.Equal(20m, banana.Valuation);
        Assert.Equal(35m, result.TotalValuation);
    }

    [Fact]
    public async Task Low_stock_report_returns_only_products_at_or_below_a_positive_threshold()
    {
        var low = await SeedProduct("SKU-LOW", "Low Item", 1m, reorderThreshold: 10);
        await RecordMovement(low, StockMovementType.Receipt, 5);    // 5 <= 10 -> low

        var safe = await SeedProduct("SKU-SAFE", "Safe Item", 1m, reorderThreshold: 10);
        await RecordMovement(safe, StockMovementType.Receipt, 100); // 100 > 10 -> not low

        var noThreshold = await SeedProduct("SKU-ZERO", "Untracked", 1m, reorderThreshold: 0);
        await RecordMovement(noThreshold, StockMovementType.Receipt, 0); // threshold 0 -> never low

        await using var db = new SaleInZimDbContext(_options);
        var result = await new GetLowStockReport.Handler(db).HandleAsync(CancellationToken.None);

        var row = Assert.Single(result);
        Assert.Equal("SKU-LOW", row.Sku);
        Assert.Equal(5, row.OnHand);
        Assert.Equal(10, row.ReorderThreshold);
    }

    [Fact]
    public async Task Top_selling_ranks_by_quantity_or_revenue_and_excludes_returns()
    {
        var a = await SeedProduct("SKU-A", "Apple", 1m);   // cheap, high volume
        var b = await SeedProduct("SKU-B", "Banana", 10m); // pricey, low volume

        // A: 10 units @ 1 = revenue 10 (completed).
        await SeedSale("S-1", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, a, 10, 1m, 0m, 0m, PaymentMethod.Cash);
        // B: 3 units @ 10 = revenue 30 (completed).
        await SeedSale("S-2", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, b, 3, 10m, 0m, 0m, PaymentMethod.Cash);
        // Returned sale for A must not count.
        await SeedSale("S-R", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Returned, a, 50, 1m, 0m, 0m, PaymentMethod.Cash);

        await using var db = new SaleInZimDbContext(_options);

        var byQty = await new GetTopSellingProducts.Handler(db).HandleAsync(
            new GetTopSellingProducts.Request { RankBy = GetTopSellingProducts.RankBy.Quantity }, CancellationToken.None);
        Assert.Equal("SKU-A", byQty[0].Sku); // 10 units beats 3 units
        Assert.Equal(10, byQty[0].QuantitySold);
        Assert.Equal(10m, byQty[0].Revenue);

        var byRevenue = await new GetTopSellingProducts.Handler(db).HandleAsync(
            new GetTopSellingProducts.Request { RankBy = GetTopSellingProducts.RankBy.Revenue }, CancellationToken.None);
        Assert.Equal("SKU-B", byRevenue[0].Sku); // 30 revenue beats 10 revenue

        var topOne = await new GetTopSellingProducts.Handler(db).HandleAsync(
            new GetTopSellingProducts.Request { RankBy = GetTopSellingProducts.RankBy.Quantity, Top = 1 }, CancellationToken.None);
        Assert.Single(topOne);
    }

    [Fact]
    public async Task Sales_report_csv_export_has_a_header_a_row_and_a_total_line()
    {
        var p = await SeedProduct("SKU-1", "Widget", 10m);
        await SeedSale("S-1", new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc),
            SaleStatus.Completed, p, 2, 10m, 0m, 1m, PaymentMethod.Cash);

        await using var db = new SaleInZimDbContext(_options);
        var result = await new ExportSalesReportCsv.Handler(db)
            .HandleAsync(new GetSalesReport.Request { Period = GetSalesReport.Period.Daily }, CancellationToken.None);

        var text = System.Text.Encoding.UTF8.GetString(result.Content);
        Assert.Contains("Period,Count,Gross,Discount,Tax,Net", text);
        Assert.Contains("2026-06-01,1,20.00,0.00,1.00,21.00", text);
        Assert.Contains("Total,1,20.00,0.00,1.00,21.00", text);
        Assert.EndsWith(".csv", result.FileName);
    }
}
