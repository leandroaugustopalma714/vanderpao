namespace Distribuidora.Core.Contracts;

public sealed record SubmittedVisitDto(int CustomerId, int VisitOrderSnapshot, string Status, string? SkipReason, string? Note);
public sealed record SubmittedItemDto(int ProductId, int Quantity, decimal UnitPrice);
public sealed record SubmittedInstallmentDto(int PaymentMethodId);
public sealed record SubmittedOrderDto(int CustomerId, string PaymentCondition,
    IReadOnlyList<SubmittedItemDto> Items, IReadOnlyList<SubmittedInstallmentDto> Installments);
public sealed record SubmitOrderGeneralRequest(Guid SendId, DateTime RouteStartedAtUtc,
    IReadOnlyList<SubmittedVisitDto> Visits, IReadOnlyList<SubmittedOrderDto> Orders);

public sealed record OrderGeneralSummaryDto(Guid Id, Guid SendId, int SellerId, string Status, DateTime ReceivedAtUtc,
    int OrderCount, int SkippedVisitCount);

public sealed record CutLineDto(long OrderItemId, int CustomerId, string CustomerName, int ProductId,
    string ProductName, int QuantityRequested, int SuggestedQuantity, int QuantityFulfilled, bool ProductExpired);
public sealed record CutPreviewDto(Guid OrderGeneralId, string Status, IReadOnlyList<CutLineDto> Lines);
public sealed record SetCutLineRequest(long OrderItemId, int QuantityFulfilled);
public sealed record SetCutRequest(IReadOnlyList<SetCutLineRequest> Lines);
public sealed record OrderConfirmationDto(Guid OrderGeneralId, string Status, int SalesCreated, int ReceivablesCreated);
public sealed record CancelOrderGeneralRequest(string Reason);

public sealed record MobileResultItemDto(string ProductName, int QuantityRequested, int QuantityFulfilled, int QuantityCut);
public sealed record MobileResultReceivableDto(int Number, DateOnly DueDate, decimal BaseValue, string Status,
    DateOnly? ReceivedDate, decimal? ReceivedValue);
public sealed record MobileResultOrderDto(int CustomerId, string CustomerName, string Status,
    decimal ExpectedTotal, decimal? FinalTotal, IReadOnlyList<MobileResultItemDto> Items,
    IReadOnlyList<MobileResultReceivableDto> Receivables);
public sealed record MobileOrderGeneralResultDto(Guid Id, string Status, string? CancellationReason,
    IReadOnlyList<MobileResultOrderDto> Orders);

public sealed record SaleListDto(long Id, int CustomerId, string CustomerName, int SellerId,
    DateTime ConfirmedAtUtc, decimal FinalTotal, int ItemCount, int ReceivableCount);
public sealed record CustomerHistoryDto(int CustomerId, string CustomerName, IReadOnlyList<MobileResultOrderDto> Orders);

public sealed record ReceivableListDto(long Id, long SaleId, int CustomerId, string CustomerName,
    int Number, DateOnly DueDate, decimal BaseValue, string Status, DateOnly? ReceivedDate,
    decimal Fine, decimal Interest, decimal EarlyDiscount, decimal? ReceivedValue, string PaymentMethod);
public sealed record ReceiveReceivableRequest(DateOnly ReceivedDate);
public sealed record ReceivablePaymentPreviewDto(long Id, decimal BaseValue, DateOnly DueDate,
    DateOnly ReceivedDate, int DaysFromDue, decimal Fine, decimal Interest, decimal EarlyDiscount, decimal AmountReceived);
