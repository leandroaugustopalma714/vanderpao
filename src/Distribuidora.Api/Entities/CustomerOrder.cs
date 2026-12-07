namespace Distribuidora.Api.Entities;

public sealed class CustomerOrder
{
    public long Id { get; set; }
    public Guid OrderGeneralId { get; set; }
    public OrderGeneral OrderGeneral { get; set; } = null!;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public long VisitId { get; set; }
    public Visit Visit { get; set; } = null!;
    public string PaymentCondition { get; set; } = "7/14";
    public string Status { get; set; } = "Received";
    public decimal ExpectedTotal { get; set; }
    public decimal? FinalTotal { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<OrderInstallment> Installments { get; set; } = new List<OrderInstallment>();
    public Sale? Sale { get; set; }
}
