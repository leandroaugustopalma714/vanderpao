using System.ComponentModel.DataAnnotations;

namespace Distribuidora.Web.Models;

public sealed class ManageCutViewModel
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<CutLineEditViewModel> Lines { get; set; } = [];
}

public sealed class CutLineEditViewModel
{
    public long OrderItemId { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int QuantityRequested { get; set; }
    public int SuggestedQuantity { get; set; }
    [Range(0, int.MaxValue)] public int QuantityFulfilled { get; set; }
    public bool ProductExpired { get; set; }
}
