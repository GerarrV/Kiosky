using KioscoApp.Application.Services;
using KioscoApp.Domain.Entities;
using KioscoApp.Domain.Enums;
using KioscoApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KioscoApp.Infrastructure.Services;

public class SaleService : ISaleService
{
    private readonly KioscoDbContext _db;

    public SaleService(KioscoDbContext? context = null)
    {
        _db = context ?? new KioscoDbContext();
    }

    public async Task<Sale?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Sales
            .Include(s => s.Details)
            .ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<Sale> CreateAsync(SaleCreateRequest request, CancellationToken ct = default)
    {
        if (request.Items == null || request.Items.Count == 0)
            throw new ArgumentException("La venta no tiene ítems.");

        await using var trx = await _db.Database.BeginTransactionAsync(ct);

        // Cargar productos involucrados con lock optimista
        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        // Validaciones y cálculo
        decimal total = 0m;
        foreach (var item in request.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var p))
                throw new InvalidOperationException($"Producto {item.ProductId} no encontrado");
            if (item.Quantity <= 0)
                throw new ArgumentException("Cantidad inválida");
            if (p.Stock < item.Quantity)
                throw new InvalidOperationException($"Stock insuficiente para '{p.Name}'");

            total += item.UnitPrice * item.Quantity;
        }

        // Crear venta
        var sale = new Sale
        {
            Date = DateTime.Now,
            Total = total,
            PaymentMethod = request.PaymentMethod,
            UserId = request.UserId
        };
        _db.Sales.Add(sale);
        await _db.SaveChangesAsync(ct);

        // Detalles y descuento de stock + movimientos
        foreach (var item in request.Items)
        {
            var p = products[item.ProductId];
            p.Stock -= item.Quantity; // descuenta stock

            var detail = new SaleDetail
            {
                SaleId = sale.Id,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.UnitPrice * item.Quantity
            };
            _db.SaleDetails.Add(detail);

            _db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId,
                Date = DateTime.Now,
                Type = StockMovementType.Out,
                Quantity = item.Quantity,
                Note = "Venta"
            });
        }

        await _db.SaveChangesAsync(ct);
        await trx.CommitAsync(ct);
        return sale;
    }
}
