namespace Distribuidora.Core.Contracts;

public sealed record ProductDto(
    int Id,
    string Code,
    string Name,
    string? GroupName,
    string? Description,
    string Unit,
    decimal Price,
    int AvailableStock,
    DateOnly ExpirationDate,
    bool Active);

public sealed record SaveProductRequest(
    string Code,
    string Name,
    string? Description,
    string? GroupName,
    string Unit,
    decimal Price,
    int AvailableStock,
    DateOnly ExpirationDate);
