namespace Distribuidora.Api.Entities;

public sealed class RoutePlan
{
    public long Id { get; set; }
    public int SellerId { get; set; }
    public UserAccount Seller { get; set; } = null!;
    public DateTime EffectiveAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<RoutePlanItem> Items { get; set; } = new List<RoutePlanItem>();
}
