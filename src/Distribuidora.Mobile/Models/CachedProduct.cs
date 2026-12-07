using SQLite;

namespace Distribuidora.Mobile.Models;

[Table("products")]
public sealed class CachedProduct
{
    [PrimaryKey]
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? GroupName { get; set; }
    public string? Description { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int AvailableStock { get; set; }
    public DateTime? ExpirationDate { get; set; }
    public bool Active { get; set; }
    public DateTime SyncedAtUtc { get; set; }
}
