namespace Distribuidora.Core.Contracts;

public sealed record PaymentMethodDto(int Id, string Name, bool Active);
public sealed record SavePaymentMethodRequest(string Name);
