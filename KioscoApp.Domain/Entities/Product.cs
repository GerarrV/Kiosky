using System;

namespace KioscoApp.Domain.Entities;

public class Product
{
    public int Id { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;

    // Pricing
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }

    // Stock
    public int Stock { get; set; }
    public int StockMinimum { get; set; }
    public int? StockMaximum { get; set; }

    // Relations
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public bool IsActive { get; set; } = true;

    // Advanced
    public string? Brand { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpirationDate { get; set; }
    public bool IsFeatured { get; set; }
    public string? MainImagePath { get; set; }
}
