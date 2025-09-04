using KioscoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.IO;

namespace KioscoApp.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(KioscoDbContext context)
    {
        // Create database if it doesn't exist
        await context.Database.EnsureCreatedAsync();

        // Lightweight schema check (dev): ensure required Product columns exist. If not, recreate DB.
        if (!await HasNewProductColumnsAsync(context))
        {
            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            // Build schema explicitly to match requested model
            await CreateSchemaAsync(context);
        }

        // Ensure StockMovements table exists even if DB wasn't recreated
        await EnsureStockMovementsAsync(context);

        if (!await context.Suppliers.AnyAsync())
        {
            var supplier = new Supplier { Name = "Proveedor Demo", Email = "proveedor@demo.com", Phone = "+54 11 1234-5678", Address = "Av. Siempre Viva 123" };
            context.Suppliers.Add(supplier);
            await context.SaveChangesAsync();

            context.Products.AddRange(
                new Product { Name = "Gaseosa 500ml", Barcode = "779000000001", Category = "Bebidas", PurchasePrice = 800m, SalePrice = 1200m, Stock = 50, StockMinimum = 10, SupplierId = supplier.Id },
                new Product { Name = "Snack Papas", Barcode = "779000000002", Category = "Snacks", PurchasePrice = 600m, SalePrice = 900m, Stock = 40, StockMinimum = 10, SupplierId = supplier.Id },
                new Product { Name = "Chocolate", Barcode = "779000000003", Category = "Dulces", PurchasePrice = 1000m, SalePrice = 1500m, Stock = 30, StockMinimum = 5, SupplierId = supplier.Id }
            );
        }

        if (!await context.Users.AnyAsync())
        {
            context.Users.Add(new User { Username = "admin", PasswordHash = "admin", Role = "Admin" });
        }

        if (!await context.CashSessions.AnyAsync())
        {
            context.CashSessions.Add(new CashSession { OpeningAmount = 0m });
        }

        await context.SaveChangesAsync();

        // Log current schema to file so the user can verify
        await LogSchemaAsync(context);
    }

    private static async Task CreateSchemaAsync(KioscoDbContext context)
    {
        const string sql = @"
PRAGMA foreign_keys=OFF;

CREATE TABLE IF NOT EXISTS Suppliers (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Phone TEXT,
    Email TEXT,
    Address TEXT
);

CREATE TABLE IF NOT EXISTS Products (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Barcode TEXT,
    Name TEXT NOT NULL,
    Category TEXT,
    PurchasePrice REAL NOT NULL,
    SalePrice REAL NOT NULL,
    Stock INTEGER NOT NULL DEFAULT 0,
    StockMinimum INTEGER NOT NULL DEFAULT 0,
    StockMaximum INTEGER NULL,
    SupplierId INTEGER,
    IsActive INTEGER NOT NULL DEFAULT 1,
    Brand TEXT NULL,
    CreatedAt TEXT NOT NULL,
    ExpirationDate TEXT NULL,
    IsFeatured INTEGER NOT NULL DEFAULT 0,
    MainImagePath TEXT NULL,
    FOREIGN KEY (SupplierId) REFERENCES Suppliers(Id)
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_Products_Barcode ON Products(Barcode);

CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Role TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Sales (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DateTime TEXT NOT NULL,
    Total REAL NOT NULL,
    PaymentMethod TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS SaleDetails (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId INTEGER NOT NULL,
    ProductId INTEGER NOT NULL,
    Quantity INTEGER NOT NULL,
    UnitPrice REAL NOT NULL,
    Subtotal REAL NOT NULL,
    FOREIGN KEY (SaleId) REFERENCES Sales(Id) ON DELETE CASCADE,
    FOREIGN KEY (ProductId) REFERENCES Products(Id)
);

CREATE TABLE IF NOT EXISTS Purchases (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SupplierId INTEGER,
    Date TEXT NOT NULL,
    Total REAL NOT NULL,
    FOREIGN KEY (SupplierId) REFERENCES Suppliers(Id)
);

CREATE TABLE IF NOT EXISTS StockMovements (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductId INTEGER NOT NULL,
    Date TEXT NOT NULL,
    Type INTEGER NOT NULL,
    Quantity INTEGER NOT NULL,
    Note TEXT NULL,
    FOREIGN KEY (ProductId) REFERENCES Products(Id)
);

PRAGMA foreign_keys=ON;";

        await using var conn = context.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<bool> HasNewProductColumnsAsync(KioscoDbContext context)
    {
        try
        {
            await using var conn = context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA table_info('Products');";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                // name column is at index 1
                var name = reader.GetString(1);
                columns.Add(name);
            }

            return columns.Contains("PurchasePrice")
                && columns.Contains("SalePrice")
                && columns.Contains("StockMinimum")
                && columns.Contains("Barcode")
                && columns.Contains("Category")
                && columns.Contains("IsActive")
                && columns.Contains("StockMaximum")
                && columns.Contains("Brand")
                && columns.Contains("CreatedAt")
                && columns.Contains("ExpirationDate")
                && columns.Contains("IsFeatured")
                && columns.Contains("MainImagePath");
        }
        catch
        {
            return false;
        }
    }

    private static async Task LogSchemaAsync(KioscoDbContext context)
    {
        try
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "schema_info.txt");
            await using var conn = context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();

            // List tables
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name;";
                var tables = new List<string>();
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) tables.Add(reader.GetString(0));

                using var sw = new StreamWriter(path, append: false);
                await sw.WriteLineAsync($"SQLite schema dump - {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                await sw.WriteLineAsync("Tables:");
                foreach (var t in tables) await sw.WriteLineAsync($"- {t}");
                await sw.WriteLineAsync();

                // Columns for each table
                foreach (var t in tables)
                {
                    await sw.WriteLineAsync($"Table: {t}");
                    await using var cmdCols = conn.CreateCommand();
                    cmdCols.CommandText = $"PRAGMA table_info('{t.Replace("'", "''")}');";
                    await using var rdr = await cmdCols.ExecuteReaderAsync();
                    while (await rdr.ReadAsync())
                    {
                        var cid = rdr.GetInt32(0); // column id
                        var name = rdr.GetString(1);
                        var type = rdr.GetString(2);
                        var notnull = rdr.GetInt32(3) == 1 ? "NOT NULL" : "NULL";
                        var dflt = rdr.IsDBNull(4) ? "" : rdr.GetValue(4)?.ToString();
                        var pk = rdr.GetInt32(5) == 1 ? "PK" : "";
                        await sw.WriteLineAsync($"  {cid}: {name} {type} {notnull} default({dflt}) {pk}");
                    }
                    await sw.WriteLineAsync();
                }
            }
        }
        catch
        {
            // Best-effort; ignore logging failures
        }
    }

    private static async Task EnsureStockMovementsAsync(KioscoDbContext context)
    {
        try
        {
            await using var conn = context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"CREATE TABLE IF NOT EXISTS StockMovements (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProductId INTEGER NOT NULL,
                Date TEXT NOT NULL,
                Type INTEGER NOT NULL,
                Quantity INTEGER NOT NULL,
                Note TEXT NULL,
                FOREIGN KEY (ProductId) REFERENCES Products(Id)
            );";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // ignore
        }
    }
}
