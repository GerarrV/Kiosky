namespace KioscoApp.Domain.Entities;

public class CashSession
{
    public int Id { get; set; }
    public DateTime OpenedAt { get; set; } = DateTime.Now;
    public DateTime? ClosedAt { get; set; }
    public decimal OpeningAmount { get; set; }
    public decimal? ClosingAmount { get; set; }
    public bool IsOpen => ClosedAt is null;
}
