namespace Distribuidora.Api.Entities;

public sealed class Customer
{
    public int Id { get; set; }
    public string LegalName { get; set; } = string.Empty;
    public string? TradeName { get; set; }
    public string? TaxId { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Street { get; set; }
    public string? Number { get; set; }
    public string? Neighborhood { get; set; }
    public string? PostalCode { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public bool Active { get; set; } = true;
    public int? SellerId { get; set; }
    public UserAccount? Seller { get; set; }
    public int VisitCode { get; set; }
    public int VisitOrder { get; set; }
    public DateTime? RouteEffectiveAtUtc { get; set; }
}
