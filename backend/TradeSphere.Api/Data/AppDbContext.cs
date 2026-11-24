using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Models;
namespace TradeSphere.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<AssetCategory> AssetCategories => Set<AssetCategory>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<PortfolioHolding> PortfolioHoldings => Set<PortfolioHolding>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<ApplicationUser>().Property(x => x.CreatedAt).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        b.Entity<Asset>().Property(x => x.CreatedAt).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        b.Entity<Transaction>().Property(x => x.CreatedAt).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        b.Entity<ApplicationUser>().Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Entity<ApplicationUser>().Property(x => x.Email).IsRequired();
        b.Entity<ApplicationUser>().HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        b.Entity<AssetCategory>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(50).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });
        b.Entity<Asset>(e =>
        {
            e.Property(x => x.Symbol).HasMaxLength(12).IsRequired();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.CurrentPrice).HasPrecision(19, 4);
            e.Property(x => x.PriceSource).HasMaxLength(32).IsRequired().HasDefaultValue("Manual");
            e.Property(x => x.PriceUpdatedAt).HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            e.HasIndex(x => x.Symbol).IsUnique();
            e.HasOne(x => x.Category).WithMany(x => x.Assets).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Assets_Price", "[CurrentPrice] > 0"));
        });
        b.Entity<Wallet>(e =>
        {
            e.Property(x => x.Balance).HasPrecision(19, 4);
            e.HasOne(x => x.User).WithOne(x => x.Wallet).HasForeignKey<Wallet>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Wallets_Balance", "[Balance] >= 0"));
        });
        b.Entity<PortfolioHolding>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.AssetId }).IsUnique();
            e.Property(x => x.Quantity).HasPrecision(19, 8);
            e.Property(x => x.AveragePurchasePrice).HasPrecision(19, 8);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => { t.HasCheckConstraint("CK_Holdings_Quantity", "[Quantity] > 0"); t.HasCheckConstraint("CK_Holdings_Price", "[AveragePurchasePrice] > 0"); });
        });
        b.Entity<Transaction>(e =>
        {
            e.Property(x => x.Quantity).HasPrecision(19, 8);
            e.Property(x => x.UnitPrice).HasPrecision(19, 4);
            e.Property(x => x.TotalAmount).HasPrecision(19, 4);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(4);
            e.HasIndex(x => new { x.UserId, x.CreatedAt });
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Transactions_Quantity", "[Quantity] > 0");
                t.HasCheckConstraint("CK_Transactions_Price", "[UnitPrice] > 0 AND [TotalAmount] > 0");
                t.HasCheckConstraint("CK_Transactions_Type", "[Type] IN ('Buy', 'Sell')");
            });
        });
    }
}
