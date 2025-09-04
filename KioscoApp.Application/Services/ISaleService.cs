using KioscoApp.Domain.Entities;
using KioscoApp.Domain.Enums;

namespace KioscoApp.Application.Services;

public class SaleItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class SaleCreateRequest
{
    public List<SaleItemRequest> Items { get; set; } = new();
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public int? UserId { get; set; }
}

public interface ISaleService
{
    Task<Sale> CreateAsync(SaleCreateRequest request, CancellationToken ct = default);
    Task<Sale?> GetByIdAsync(int id, CancellationToken ct = default);
}
