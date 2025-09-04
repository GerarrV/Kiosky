using KioscoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KioscoApp.Infrastructure.Data;

public class KioscoDbContext : DbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleDetail> SaleDetails => Set<SaleDetail>();
    public DbSet<CashSession> CashSessions => Set<CashSession>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseDetail> PurchaseDetails => Set<PurchaseDetail>();
    public DbSet<CashMovement> CashMovements => Set<CashMovement>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public KioscoDbContext(DbContextOptions<KioscoDbContext> options) : base(options) { }
    public KioscoDbContext() { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var dbPath = Path.Combine(AppContext.BaseDirectory, "kiosco.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(e =>
        {
            e.HasIndex(x => x.Barcode).IsUnique();
            e.Property(x => x.PurchasePrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.SalePrice).HasColumnType("decimal(18,2)");
        });
        modelBuilder.Entity<SaleDetail>(e =>
        {
            e.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.LineTotal).HasColumnType("decimal(18,2)");
        });
        modelBuilder.Entity<Sale>(e =>
        {
            e.Property(x => x.Total).HasColumnType("decimal(18,2)");
        });
        modelBuilder.Entity<Purchase>(e =>
        {
            e.Property(x => x.Total).HasColumnType("decimal(18,2)");
        });
        modelBuilder.Entity<PurchaseDetail>(e =>
        {
            e.Property(x => x.UnitCost).HasColumnType("decimal(18,2)");
            e.Property(x => x.LineTotal).HasColumnType("decimal(18,2)");
        });
        modelBuilder.Entity<CashMovement>(e =>
        {
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
        });
    }
}
