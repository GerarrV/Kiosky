using KioscoApp.Domain.Enums;

namespace KioscoApp.Domain.Entities;

public class Sale
{
    public int Id { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public decimal Total { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public int? UserId { get; set; }
    public User? User { get; set; }

    public ICollection<SaleDetail> Details { get; set; } = new List<SaleDetail>();
}
