namespace Distribuidora.Core.Contracts;

public sealed record CategoryDto(int Id, string Name, bool Active);
public sealed record SaveCategoryRequest(string Name);
