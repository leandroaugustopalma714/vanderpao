namespace Distribuidora.Api.Entities;

public sealed class Product
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? GroupId { get; set; }
    public ProductGroup? Group { get; set; }
    public string Unit { get; set; } = "unidade";
    public decimal Price { get; set; }
    public int AvailableStock { get; set; }
    public DateOnly ExpirationDate { get; set; }
    public bool Active { get; set; } = true;
}
