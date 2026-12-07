namespace Distribuidora.Api.Entities;

public sealed class Receivable
{
    public long Id { get; set; }
    public long SaleId { get; set; }
    public Sale Sale { get; set; } = null!;
    public int Number { get; set; }
    public int PaymentMethodId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = null!;
    public DateOnly DueDate { get; set; }
    public decimal BaseValue { get; set; }
    public string Status { get; set; } = "Open";
    public DateOnly? ReceivedDate { get; set; }
    public decimal Fine { get; set; }
    public decimal Interest { get; set; }
    public decimal EarlyDiscount { get; set; }
    public decimal? ReceivedValue { get; set; }
    public long OrderInstallmentId { get; set; }
    public OrderInstallment OrderInstallment { get; set; } = null!;
}
