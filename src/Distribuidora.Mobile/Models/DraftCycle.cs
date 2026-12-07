using SQLite;
using Distribuidora.Core.Contracts;

namespace Distribuidora.Mobile.Models;

[Table("draft_cycles")]
public sealed class DraftCycleRecord
{
    [PrimaryKey] public string Id { get; set; } = string.Empty;
    [Indexed] public int SellerId { get; set; }
    public string Status { get; set; } = "InProgress";
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Guid? SendId { get; set; }
    public string? ServerBatchId { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
}

[Table("cached_routes")]
public sealed class CachedRouteRecord
{
    [PrimaryKey] public int SellerId { get; set; }
    public long? RoutePlanId { get; set; }
    public DateTime EffectiveAtUtc { get; set; }
    public DateTime SyncedAtUtc { get; set; }
    public string VisitsJson { get; set; } = string.Empty;
}

[Table("payment_methods")]
public sealed class CachedPaymentMethod
{
    [PrimaryKey] public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; }
    public DateTime SyncedAtUtc { get; set; }
}

public sealed class DraftCycle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int SellerId { get; set; }
    public DateTime RouteStartedAtUtc { get; set; }
    public long? RoutePlanId { get; set; }
    public DateTime RouteEffectiveAtUtc { get; set; }
    public List<DraftVisit> Visits { get; set; } = [];
}

public sealed class DraftVisit
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int VisitCode { get; set; }
    public int VisitOrder { get; set; }
    public string Status { get; set; } = "Pendente";
    public string? SkipReason { get; set; }
    public string? Note { get; set; }
    public DraftCustomerOrder? Order { get; set; }
}

public sealed class DraftCustomerOrder
{
    public string PaymentCondition { get; set; } = "7/14";
    public List<DraftOrderItem> Items { get; set; } = [];
    public List<int> PaymentMethodIds { get; set; } = [];
}

public sealed class DraftOrderItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}
