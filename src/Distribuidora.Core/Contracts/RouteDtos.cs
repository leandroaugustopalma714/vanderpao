namespace Distribuidora.Core.Contracts;

public sealed record RouteEntryRequest(int CustomerId, int VisitCode, int VisitOrder);
public sealed record ScheduleRouteRequest(int SellerId, DateTime EffectiveAtUtc, IReadOnlyList<RouteEntryRequest> Entries);
public sealed record RouteVisitDto(int CustomerId, string CustomerName, int VisitCode, int VisitOrder);
public sealed record ActiveRouteDto(int SellerId, DateTime EffectiveAtUtc, long? RoutePlanId, IReadOnlyList<RouteVisitDto> Visits);
public sealed record RoutePlanDto(long Id, int SellerId, DateTime EffectiveAtUtc, IReadOnlyList<RouteVisitDto> Visits);
