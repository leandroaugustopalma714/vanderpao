namespace Distribuidora.Api.Entities;

public sealed class OrderGeneral
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SendId { get; set; }
    public string PayloadHash { get; set; } = string.Empty;
    public int SellerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }
    public string Status { get; set; } = "Received";
    public bool CutReviewed { get; set; }
    public string? CancellationReason { get; set; }
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    public ICollection<CustomerOrder> Orders { get; set; } = new List<CustomerOrder>();
}
