using Distribuidora.Core.Contracts;

namespace Distribuidora.Web.Models;

public sealed class DashboardViewModel
{
    public bool ApiAvailable { get; set; }
    public int ProductCount { get; set; }
    public int CustomerCount { get; set; }
    public int LowStockCount { get; set; }
    public string? Message { get; set; }
    public IReadOnlyList<ProductDto> Products { get; set; } = [];
}
