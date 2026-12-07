namespace Distribuidora.Api.Entities;

public sealed class OrderInstallment
{
    public long Id { get; set; }
    public long CustomerOrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;
    public int Number { get; set; }
    public int DueInDays { get; set; }
    public int PaymentMethodId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = null!;
    public decimal ExpectedValue { get; set; }
}
