using KioscoApp.Domain.Entities;

namespace KioscoApp.Application.Services;

public interface ISupplierService
{
    Task<List<Supplier>> GetAllAsync(CancellationToken ct = default);
}
