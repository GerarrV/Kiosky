using KioscoApp.Domain.Entities;
using KioscoApp.Domain.Enums;

namespace KioscoApp.Application.Services;

public interface IStockService
{
    Task AdjustAsync(int productId, StockMovementType type, int quantity, string? note = null, CancellationToken ct = default);
    Task<List<StockMovement>> GetByProductAsync(int productId, CancellationToken ct = default);
}
