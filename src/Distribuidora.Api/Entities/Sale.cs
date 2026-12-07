namespace Distribuidora.Api.Entities;

public sealed class Sale
{
    public long Id { get; set; }
    public long CustomerOrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;
    public DateTime ConfirmedAt { get; set; }
    public decimal FinalTotal { get; set; }
    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
    public ICollection<Receivable> Receivables { get; set; } = new List<Receivable>();
}
