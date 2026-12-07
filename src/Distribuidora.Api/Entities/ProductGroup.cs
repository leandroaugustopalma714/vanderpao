namespace Distribuidora.Api.Entities;

public sealed class ProductGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
    public List<Product> Products { get; set; } = [];
}
