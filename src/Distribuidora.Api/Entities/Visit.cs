namespace Distribuidora.Api.Entities;

public sealed class Visit
{
    public long Id { get; set; }
    public Guid OrderGeneralId { get; set; }
    public OrderGeneral OrderGeneral { get; set; } = null!;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int VisitOrderSnapshot { get; set; }
    public string Status { get; set; } = "Pending";
    public string? SkipReason { get; set; }
    public string? Note { get; set; }
}
