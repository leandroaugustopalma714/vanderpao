using System.ComponentModel.DataAnnotations;

namespace Distribuidora.Web.Models;

public sealed class SaveCustomerViewModel
{
    [Required, StringLength(160)]
    [Display(Name = "Razão social ou nome")]
    public string LegalName { get; set; } = string.Empty;

    [StringLength(160)]
    [Display(Name = "Nome fantasia")]
    public string? TradeName { get; set; }

    [StringLength(20)]
    [Display(Name = "CNPJ ou documento")]
    public string? TaxId { get; set; }

    [StringLength(30)]
    [Display(Name = "Telefone")]
    public string? Phone { get; set; }

    [EmailAddress, StringLength(180)]
    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    [StringLength(140)]
    [Display(Name = "Rua")]
    public string? Street { get; set; }

    [StringLength(20)]
    [Display(Name = "Número")]
    public string? Number { get; set; }

    [StringLength(80)]
    [Display(Name = "Bairro")]
    public string? Neighborhood { get; set; }

    [StringLength(12)]
    [Display(Name = "CEP")]
    public string? PostalCode { get; set; }

    [StringLength(100)]
    [Display(Name = "Cidade")]
    public string? City { get; set; }

    [StringLength(2, MinimumLength = 2)]
    [Display(Name = "UF")]
    public string? State { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Vendedor responsável")]
    public int SellerId { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Código de visita")]
    public int VisitCode { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Ordem da rota")]
    public int VisitOrder { get; set; }
}
