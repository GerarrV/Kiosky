using KioscoApp.Domain.Entities;

namespace KioscoApp.Application.Services;

public class ProductFilter
{
    public string? Text { get; set; }
    public string? Category { get; set; }
    // If set, filters by active state. true = only active, false = only inactive
    public bool? IsActive { get; set; }
    // If true, only featured products
    public bool? IsFeatured { get; set; }
    // If set (>0), products with ExpirationDate within N days from today
    public int? ExpiringInDays { get; set; }
    // If set, filters by SupplierId
    public int? SupplierId { get; set; }
}

public interface IProductService
{
    Task<List<Product>> GetAllAsync(ProductFilter? filter = null, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken ct = default);
    Task<Product> CreateAsync(Product product, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<int> ImportCsvAsync(Stream csvStream, CancellationToken ct = default);
    Task<byte[]> ExportCsvAsync(ProductFilter? filter = null, CancellationToken ct = default);
    Task<List<string>> GetCategoriesAsync(CancellationToken ct = default);
}
