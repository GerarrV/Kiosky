using KioscoApp.Domain.Entities;

namespace KioscoApp.Application.Services;

public class ProductFilter
{
    public string? Text { get; set; }
    public string? Category { get; set; }
}

public interface IProductService
{
    Task<List<Product>> GetAllAsync(ProductFilter? filter = null, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Product> CreateAsync(Product product, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<int> ImportCsvAsync(Stream csvStream, CancellationToken ct = default);
    Task<byte[]> ExportCsvAsync(ProductFilter? filter = null, CancellationToken ct = default);
    Task<List<string>> GetCategoriesAsync(CancellationToken ct = default);
}
