namespace Distribuidora.Api.Services;

public sealed record RequestedQuantity(int CustomerId, int VisitOrder, int Quantity);

public static class InventoryCutCalculator
{
    public static IReadOnlyDictionary<int, int> Suggest(int validAvailableStock, IReadOnlyCollection<RequestedQuantity> requests)
    {
        if (validAvailableStock < 0) throw new ArgumentOutOfRangeException(nameof(validAvailableStock));
        if (requests.Any(request => request.CustomerId <= 0 || request.Quantity <= 0))
            throw new ArgumentException("Cada pedido deve ter cliente e quantidade positiva.", nameof(requests));
        if (requests.Select(request => request.CustomerId).Distinct().Count() != requests.Count)
            throw new ArgumentException("Cada cliente pode aparecer uma única vez.", nameof(requests));

        var total = requests.Sum(request => request.Quantity);
        if (validAvailableStock >= total)
            return requests.ToDictionary(request => request.CustomerId, request => request.Quantity);
        if (validAvailableStock == 0 || total == 0)
            return requests.ToDictionary(request => request.CustomerId, _ => 0);

        var shares = requests.Select(request =>
        {
            var exactQuota = (decimal)validAvailableStock * request.Quantity / total;
            var whole = decimal.ToInt32(decimal.Floor(exactQuota));
            return new { request.CustomerId, request.VisitOrder, Quantity = whole, Remainder = exactQuota - whole };
        }).ToList();

        var remaining = validAvailableStock - shares.Sum(share => share.Quantity);
        var extraCustomerIds = shares.OrderByDescending(share => share.Remainder)
            .ThenBy(share => share.VisitOrder).Take(remaining).Select(share => share.CustomerId).ToHashSet();
        return shares.ToDictionary(share => share.CustomerId,
            share => share.Quantity + (extraCustomerIds.Contains(share.CustomerId) ? 1 : 0));
    }
}
