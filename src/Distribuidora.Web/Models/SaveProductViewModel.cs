using System.ComponentModel.DataAnnotations;

namespace Distribuidora.Web.Models;

public sealed class SaveProductViewModel
{
    [Required, StringLength(40)]
    [Display(Name = "Código")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(120)]
    [Display(Name = "Nome do produto")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Descrição")]
    public string? Description { get; set; }

    [StringLength(80)]
    [Display(Name = "Grupo")]
    public string? GroupName { get; set; }

    [Required, StringLength(24)]
    [Display(Name = "Unidade")]
    public string Unit { get; set; } = "unidade";

    [Range(typeof(decimal), "0", "9999999999")]
    [Display(Name = "Preço")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    [Display(Name = "Estoque disponível")]
    public int AvailableStock { get; set; }

    [Required]
    [Display(Name = "Data de validade")]
    public DateOnly ExpirationDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
}
