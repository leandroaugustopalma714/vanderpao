namespace Distribuidora.Api.Services;

public sealed record InstallmentPreview(int Number, int DaysUntilDue, DateOnly DueDate, int PaymentMethodId, decimal BaseValue);

public sealed record PaymentReceiptCalculation(
    int DaysFromDue,
    decimal Fine,
    decimal Interest,
    decimal EarlyDiscount,
    decimal AmountReceived);

/// <summary>Single source of truth for the fixed payment rules documented for VanderPão.</summary>
public static class PaymentCalculator
{
    public static IReadOnlyList<InstallmentPreview> CreatePlan(
        decimal finalOrderTotal,
        string condition,
        IReadOnlyList<int> paymentMethodIds,
        DateOnly confirmationDate)
    {
        if (finalOrderTotal < 0) throw new ArgumentOutOfRangeException(nameof(finalOrderTotal));

        var (deadlines, discount) = condition switch
        {
            "À vista" => (new[] { 0 }, 0.18m),
            "7/14" => (new[] { 7, 14 }, 0m),
            "7/14/21" => (new[] { 7, 14, 21 }, 0m),
            _ => throw new ArgumentException("Condição de pagamento inválida.", nameof(condition))
        };

        if (paymentMethodIds.Count != deadlines.Length || paymentMethodIds.Any(id => id <= 0))
            throw new ArgumentException("Selecione uma forma de pagamento para cada parcela.", nameof(paymentMethodIds));

        var total = Money(finalOrderTotal * (1m - discount));
        var standardInstallment = Money(total / deadlines.Length);
        var result = new List<InstallmentPreview>(deadlines.Length);
        var allocated = 0m;
        for (var index = 0; index < deadlines.Length; index++)
        {
            var value = index == deadlines.Length - 1 ? total - allocated : standardInstallment;
            allocated += value;
            result.Add(new InstallmentPreview(index + 1, deadlines[index], confirmationDate.AddDays(deadlines[index]),
                paymentMethodIds[index], Money(value)));
        }
        return result;
    }

    public static PaymentReceiptCalculation CalculateReceipt(decimal baseValue, DateOnly dueDate, DateOnly receivedDate)
    {
        if (baseValue < 0) throw new ArgumentOutOfRangeException(nameof(baseValue));
        var days = receivedDate.DayNumber - dueDate.DayNumber;
        var fine = days > 0 ? Money(baseValue * 0.05m) : 0m;
        var interest = days > 0 ? Money(baseValue * 0.02m * days) : 0m;
        var earlyDiscount = days < 0 ? Money(baseValue * 0.01m * -days) : 0m;
        var amount = Money(baseValue + fine + interest - earlyDiscount);
        return new PaymentReceiptCalculation(days, fine, interest, earlyDiscount, amount);
    }

    private static decimal Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
