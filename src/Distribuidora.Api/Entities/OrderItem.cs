namespace Distribuidora.Api.Entities;

public sealed class OrderItem
{
    public long Id { get; set; }
    public long CustomerOrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public decimal UnitPriceSnapshot { get; set; }
    public int QuantityRequested { get; set; }
    public int QuantityFulfilled { get; set; }
}
