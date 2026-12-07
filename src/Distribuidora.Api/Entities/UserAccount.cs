namespace Distribuidora.Api.Entities;

public sealed class UserAccount
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Seller";
    public bool Active { get; set; } = true;
}
