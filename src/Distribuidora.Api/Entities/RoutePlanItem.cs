namespace Distribuidora.Api.Entities;

public sealed class RoutePlanItem
{
    public long Id { get; set; }
    public long RoutePlanId { get; set; }
    public RoutePlan RoutePlan { get; set; } = null!;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int VisitCode { get; set; }
    public int VisitOrder { get; set; }
}
