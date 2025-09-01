using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KioscoApp.Infrastructure.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<KioscoDbContext>
{
    public KioscoDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<KioscoDbContext>();
        var dbPath = Path.Combine(AppContext.BaseDirectory, "kiosco.db");
        builder.UseSqlite($"Data Source={dbPath}");
        return new KioscoDbContext(builder.Options);
    }
}
