using System.ComponentModel.DataAnnotations;

namespace Distribuidora.Web.Models;

public sealed class CreateSellerViewModel
{
    [Required, StringLength(120, MinimumLength = 2)] public string Name { get; set; } = string.Empty;
    [Required, StringLength(180, MinimumLength = 3)] public string Login { get; set; } = string.Empty;
    [Required, MinLength(12), DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
}
