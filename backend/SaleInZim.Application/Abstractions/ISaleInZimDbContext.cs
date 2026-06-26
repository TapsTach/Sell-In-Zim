using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SaleInZim.Domain.Auditing;
using SaleInZim.Domain.Customers;
using SaleInZim.Domain.Inventory;
using SaleInZim.Domain.Products;
using SaleInZim.Domain.Sales;
using SaleInZim.Domain.Users;
using BusinessEntity = SaleInZim.Domain.Business.Business;

namespace SaleInZim.Application.Abstractions;

/// <summary>
/// Persistence abstraction the Application layer depends on; implemented by
/// SaleInZimDbContext in Infrastructure. Add a DbSet here when a slice needs a new aggregate.
/// </summary>
public interface ISaleInZimDbContext
{
    DbSet<UserAccount> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PasswordResetToken> PasswordResetTokens { get; }
    DbSet<ActivationToken> ActivationTokens { get; }
    DbSet<AuditLogEntry> AuditLog { get; }
    DbSet<BusinessEntity> Businesses { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductCategory> ProductCategories { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<Customer> Customers { get; }
    DbSet<Sale> Sales { get; }
    DbSet<SaleLineItem> SaleLineItems { get; }
    DbSet<SalePayment> SalePayments { get; }

    /// <summary>
    /// Exposed so slices that retry under optimistic concurrency can reload conflicting entries
    /// after a <see cref="DbUpdateConcurrencyException"/>. Implemented by the DbContext's tracker.
    /// </summary>
    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
