using KioscoApp.Application.Services;
using KioscoApp.Domain.Entities;
using KioscoApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Linq;

namespace KioscoApp.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly KioscoDbContext _db;

    public ProductService(KioscoDbContext? context = null)
    {
        _db = context ?? new KioscoDbContext();
    }

    public async Task<List<Product>> GetAllAsync(ProductFilter? filter = null, CancellationToken ct = default)
    {
        IQueryable<Product> q = _db.Products.AsNoTracking();
        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var t = filter.Text.Trim().ToLower();
                q = q.Where(p => p.Name.ToLower().Contains(t) || p.Barcode.ToLower().Contains(t));
            }
            if (!string.IsNullOrWhiteSpace(filter.Category))
            {
                var c = filter.Category.Trim().ToLower();
                q = q.Where(p => p.Category.ToLower() == c);
            }
            if (filter.IsActive.HasValue)
            {
                q = q.Where(p => p.IsActive == filter.IsActive.Value);
            }
            if (filter.IsFeatured.HasValue && filter.IsFeatured.Value)
            {
                q = q.Where(p => p.IsFeatured);
            }
            if (filter.SupplierId.HasValue)
            {
                var sid = filter.SupplierId.Value;
                q = q.Where(p => p.SupplierId == sid);
            }
            if (filter.ExpiringInDays.HasValue && filter.ExpiringInDays.Value > 0)
            {
                var today = DateTime.Today;
                var limit = today.AddDays(filter.ExpiringInDays.Value);
                q = q.Where(p => p.ExpirationDate != null && p.ExpirationDate <= limit && p.ExpirationDate >= today);
            }
        }
        return await q.OrderBy(p => p.Name).ToListAsync(ct);
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken ct = default)
        => await _db.Products.FirstOrDefaultAsync(p => p.Barcode == barcode, ct);

    public async Task<Product> CreateAsync(Product product, CancellationToken ct = default)
    {
        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);
        return product;
    }

    public async Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        _db.Products.Update(product);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p != null)
        {
            _db.Products.Remove(p);
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<int> ImportCsvAsync(Stream csvStream, CancellationToken ct = default)
    {
        using var reader = new StreamReader(csvStream, Encoding.UTF8, true, 1024, leaveOpen: true);
        int count = 0;
        string? line;
        // header: Barcode,Name,Category,PurchasePrice,SalePrice,Stock,StockMinimum
        // skip header if present
        bool first = true;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (first && line.Contains("Barcode", StringComparison.OrdinalIgnoreCase))
            {
                first = false;
                continue;
            }
            first = false;
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cols = line.Split(',');
            if (cols.Length < 7) continue;
            var p = new Product
            {
                Barcode = cols[0].Trim(),
                Name = cols[1].Trim(),
                Category = cols[2].Trim(),
                PurchasePrice = decimal.TryParse(cols[3], out var pp) ? pp : 0m,
                SalePrice = decimal.TryParse(cols[4], out var sp) ? sp : 0m,
                Stock = int.TryParse(cols[5], out var st) ? st : 0,
                StockMinimum = int.TryParse(cols[6], out var sm) ? sm : 0,
                IsActive = true
            };
            _db.Products.Add(p);
            count++;
        }
        await _db.SaveChangesAsync(ct);
        return count;
    }

    public async Task<byte[]> ExportCsvAsync(ProductFilter? filter = null, CancellationToken ct = default)
    {
        var list = await GetAllAsync(filter, ct);
        var sb = new StringBuilder();
        sb.AppendLine("Barcode,Name,Category,PurchasePrice,SalePrice,Stock,StockMinimum");
        foreach (var p in list)
        {
            sb.AppendLine(string.Join(',', new[]
            {
                Escape(p.Barcode),
                Escape(p.Name),
                Escape(p.Category),
                p.PurchasePrice.ToString("0.##"),
                p.SalePrice.ToString("0.##"),
                p.Stock.ToString(),
                p.StockMinimum.ToString()
            }));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<List<string>> GetCategoriesAsync(CancellationToken ct = default)
    {
        return await _db.Products.AsNoTracking()
            .Select(p => p.Category)
            .Where(c => c != null && c != "")
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(ct);
    }

    private static string Escape(string? value)
    {
        value ??= string.Empty;
        if (value.Contains(',') || value.Contains('"'))
        {
            return '"' + value.Replace("\"", "\"\"") + '"';
        }
        return value;
    }
}
