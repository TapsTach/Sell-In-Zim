using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;
using SaleInZim.Domain.Products;
using SaleInZim.Domain.Users;
using BusinessEntity = SaleInZim.Domain.Business.Business;

namespace SaleInZim.Infrastructure.Persistence;

public sealed class SaleInZimDbContext(DbContextOptions<SaleInZimDbContext> options)
    : DbContext(options), ISaleInZimDbContext
{
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<ActivationToken> ActivationTokens => Set<ActivationToken>();
    public DbSet<AuditLogEntry> AuditLog => Set<AuditLogEntry>();
    public DbSet<BusinessEntity> Businesses => Set<BusinessEntity>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccount>(user =>
        {
            user.Property(u => u.Email).HasMaxLength(256);
            user.HasIndex(u => u.Email).IsUnique();
            user.Property(u => u.Username).HasMaxLength(100);
            user.HasIndex(u => u.Username).IsUnique();
            user.Property(u => u.PasswordHash).HasMaxLength(500);
        });

        modelBuilder.Entity<RefreshToken>(token =>
        {
            token.Property(t => t.TokenHash).HasMaxLength(64);
            token.HasIndex(t => t.TokenHash).IsUnique();
            token.Property(t => t.ReplacedByTokenHash).HasMaxLength(64);
            token.HasOne(t => t.UserAccount)
                .WithMany()
                .HasForeignKey(t => t.UserAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PasswordResetToken>(token =>
        {
            token.Property(t => t.TokenHash).HasMaxLength(64);
            token.HasIndex(t => t.TokenHash).IsUnique();
            token.HasOne(t => t.UserAccount)
                .WithMany()
                .HasForeignKey(t => t.UserAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ActivationToken>(token =>
        {
            token.Property(t => t.TokenHash).HasMaxLength(64);
            token.HasIndex(t => t.TokenHash).IsUnique();
            token.HasOne(t => t.UserAccount)
                .WithMany()
                .HasForeignKey(t => t.UserAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLogEntry>(entry =>
        {
            entry.Property(e => e.Email).HasMaxLength(256);
            entry.Property(e => e.IpAddress).HasMaxLength(45);
            entry.Property(e => e.Details).HasMaxLength(4000);
            entry.HasIndex(e => e.OccurredAtUtc);
        });

        modelBuilder.Entity<BusinessEntity>(business =>
        {
            business.Property(b => b.Name).HasMaxLength(200);
            business.Property(b => b.Category).HasMaxLength(100);
            business.Property(b => b.ContactEmail).HasMaxLength(256);
            business.Property(b => b.ContactPhone).HasMaxLength(50);
            business.Property(b => b.PhysicalAddress).HasMaxLength(500);
            business.Property(b => b.City).HasMaxLength(100);
            business.Property(b => b.LogoBlobReference).HasMaxLength(500);
            business.HasIndex(b => b.Name).IsUnique();
        });

        modelBuilder.Entity<ProductCategory>(category =>
        {
            category.Property(c => c.Name).HasMaxLength(150);
            category.Property(c => c.Description).HasMaxLength(500);
            category.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(product =>
        {
            product.Property(p => p.Sku).HasMaxLength(100);
            product.HasIndex(p => p.Sku).IsUnique();
            product.Property(p => p.Name).HasMaxLength(200);
            product.Property(p => p.Description).HasMaxLength(4000);
            product.Property(p => p.Brand).HasMaxLength(150);
            product.Property(p => p.UnitOfMeasure).HasMaxLength(50);
            product.Property(p => p.Barcode).HasMaxLength(100);
            product.Property(p => p.ImageBlobReference).HasMaxLength(500);
            product.Property(p => p.Price).HasPrecision(18, 2);
            product.Property(p => p.Status).HasConversion<int>();
            product.HasIndex(p => p.Name);
            product.HasIndex(p => p.Barcode);
            product.HasOne(p => p.Category)
                .WithMany()
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
