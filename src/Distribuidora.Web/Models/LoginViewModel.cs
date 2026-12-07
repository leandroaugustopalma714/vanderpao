using System.ComponentModel.DataAnnotations;

namespace Distribuidora.Web.Models;

public sealed class LoginViewModel
{
    [Required, StringLength(180)] public string Login { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    public string? ReturnUrl { get; set; }
}
