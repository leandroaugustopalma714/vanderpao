namespace Distribuidora.Core.Contracts;

public sealed record CustomerDto(
    int Id,
    string LegalName,
    string? TradeName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Street,
    string? Number,
    string? Neighborhood,
    string? PostalCode,
    string? City,
    string? State,
    int? SellerId,
    int VisitCode,
    int VisitOrder,
    DateTime? RouteEffectiveAtUtc,
    bool Active);

public sealed record SaveCustomerRequest(
    string LegalName,
    string? TradeName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Street,
    string? Number,
    string? Neighborhood,
    string? PostalCode,
    string? City,
    string? State,
    int SellerId,
    int VisitCode,
    int VisitOrder);

public sealed record AssignCustomerRouteRequest(int SellerId, int VisitCode, int VisitOrder);

public sealed record UpdateCustomerProfileRequest(string LegalName, string? TradeName, string? TaxId,
    string? Phone, string? Email, string? Street, string? Number, string? Neighborhood,
    string? PostalCode, string? City, string? State);
