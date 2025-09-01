using KioscoApp.Domain.Enums;

namespace KioscoApp.Domain.Entities;

public class CashMovement
{
    public int Id { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public CashMovementType Type { get; set; } = CashMovementType.Income;
    public decimal Amount { get; set; }
    public string? Description { get; set; }
}
