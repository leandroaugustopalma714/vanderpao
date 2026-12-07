using System.ComponentModel.DataAnnotations;

namespace Distribuidora.Web.Models;

public sealed class EditCustomerViewModel
{
    public int Id { get; set; }
    [Required, StringLength(160)] public string LegalName { get; set; } = string.Empty;
    [StringLength(160)] public string? TradeName { get; set; }
    [StringLength(20)] public string? TaxId { get; set; }
    [StringLength(30)] public string? Phone { get; set; }
    [EmailAddress, StringLength(180)] public string? Email { get; set; }
    [StringLength(140)] public string? Street { get; set; }
    [StringLength(20)] public string? Number { get; set; }
    [StringLength(80)] public string? Neighborhood { get; set; }
    [StringLength(12)] public string? PostalCode { get; set; }
    [StringLength(100)] public string? City { get; set; }
    [StringLength(2, MinimumLength = 2)] public string? State { get; set; }
}
