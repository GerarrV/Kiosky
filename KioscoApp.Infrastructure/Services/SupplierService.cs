using KioscoApp.Application.Services;
using KioscoApp.Domain.Entities;
using KioscoApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KioscoApp.Infrastructure.Services;

public class SupplierService : ISupplierService
{
    private readonly KioscoDbContext _db;

    public SupplierService(KioscoDbContext? context = null)
    {
        _db = context ?? new KioscoDbContext();
    }

    public async Task<List<Supplier>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.Suppliers.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);
    }
}
