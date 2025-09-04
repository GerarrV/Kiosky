using KioscoApp.Application.Services;
using KioscoApp.Domain.Entities;
using KioscoApp.Domain.Enums;
using KioscoApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KioscoApp.Infrastructure.Services;

public class StockService : IStockService
{
    private readonly KioscoDbContext _db;

    public StockService(KioscoDbContext? context = null)
    {
        _db = context ?? new KioscoDbContext();
    }

    public async Task AdjustAsync(int productId, StockMovementType type, int quantity, string? note = null, CancellationToken ct = default)
    {
        if (quantity <= 0 && type != StockMovementType.Adjustment)
            throw new ArgumentException("Quantity must be > 0 for In/Out movements");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new InvalidOperationException("Producto no encontrado");

        switch (type)
        {
            case StockMovementType.In:
                product.Stock += quantity;
                break;
            case StockMovementType.Out:
                if (product.Stock < quantity) throw new InvalidOperationException("Stock insuficiente");
                product.Stock -= quantity;
                break;
            case StockMovementType.Adjustment:
                // For adjustment, quantity represents the new absolute stock
                product.Stock = quantity;
                break;
        }

        _db.StockMovements.Add(new StockMovement
        {
            ProductId = productId,
            Type = type,
            Quantity = quantity,
            Note = note,
            Date = DateTime.Now
        });

        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<StockMovement>> GetByProductAsync(int productId, CancellationToken ct = default)
    {
        return await _db.StockMovements.AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.Date)
            .ToListAsync(ct);
    }
}
