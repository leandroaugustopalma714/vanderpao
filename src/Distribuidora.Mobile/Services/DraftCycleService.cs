using System.Net;
using System.Text.Json;
using Distribuidora.Core.Contracts;
using Distribuidora.Mobile.Models;

namespace Distribuidora.Mobile.Services;

public sealed class DraftCycleService(DraftOrderRepository repository, ApiSession session, SalesApiService api)
{
    private static readonly string[] SkipReasons = ["Não fará pedido", "Local fechado", "Indisponível", "Outro"];

    public Task<IReadOnlyList<DraftCycleRecord>> GetAllAsync(CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(session.UserId, cancellationToken);

    public async Task<DraftCycleRecord> StartNewAsync(CancellationToken cancellationToken = default)
    {
        ActiveRouteDto? route;
        try { route = await api.SynchronizeRouteAsync(cancellationToken); }
        catch (HttpRequestException) { route = await repository.GetCachedRouteAsync(session.UserId, cancellationToken); }
        catch (TaskCanceledException) { route = await repository.GetCachedRouteAsync(session.UserId, cancellationToken); }
        if (route is null || route.Visits.Count == 0)
            throw new InvalidOperationException("Sincronize uma carteira com clientes ativos antes de iniciar um ciclo.");

        var previous = await GetAllAsync(cancellationToken);
        foreach (var active in previous.Where(item => item.IsActive))
        {
            active.IsActive = false;
            if (active.Status is "InProgress" or "ReadyToSend" or "Rejected") active.Status = "Paused";
            await repository.SaveAsync(active, cancellationToken);
        }

        var cycle = new DraftCycle
        {
            SellerId = session.UserId,
            RouteStartedAtUtc = DateTime.UtcNow,
            RoutePlanId = route.RoutePlanId,
            RouteEffectiveAtUtc = route.EffectiveAtUtc,
            Visits = route.Visits.OrderBy(visit => visit.VisitOrder).Select(visit => new DraftVisit
            {
                CustomerId = visit.CustomerId,
                CustomerName = visit.CustomerName,
                VisitCode = visit.VisitCode,
                VisitOrder = visit.VisitOrder
            }).ToList()
        };
        var record = new DraftCycleRecord
        {
            Id = cycle.Id.ToString(), SellerId = session.UserId, IsActive = true,
            CreatedAtUtc = cycle.RouteStartedAtUtc, Status = "InProgress",
            PayloadJson = JsonSerializer.Serialize(cycle)
        };
        await repository.SaveAsync(record, cancellationToken);
        return record;
    }

    public async Task<DraftCycleRecord> ActivateAsync(Guid cycleId, CancellationToken cancellationToken = default)
    {
        var all = await GetAllAsync(cancellationToken);
        var record = all.FirstOrDefault(item => item.Id == cycleId.ToString());
        if (record is null) throw new InvalidOperationException("Rascunho não encontrado.");
        if (record.Status is "Sent" or "ClosedNoOrders") throw new InvalidOperationException("Esse ciclo já foi encerrado.");
        foreach (var active in all.Where(item => item.IsActive && item.Id != record.Id))
        {
            active.IsActive = false;
            if (active.Status is "InProgress" or "ReadyToSend" or "Rejected") active.Status = "Paused";
            await repository.SaveAsync(active, cancellationToken);
        }
        record.IsActive = true;
        record.Status = record.Status == "ReadyToSend" ? "ReadyToSend" : "InProgress";
        await repository.SaveAsync(record, cancellationToken);
        return record;
    }

    public async Task PauseAsync(Guid cycleId, CancellationToken cancellationToken = default)
    {
        var record = await GetRecordAsync(cycleId, cancellationToken);
        record.IsActive = false;
        if (record.Status is "InProgress" or "ReadyToSend" or "Rejected") record.Status = "Paused";
        await repository.SaveAsync(record, cancellationToken);
    }

    public async Task SetOrderAsync(Guid cycleId, int customerId, DraftCustomerOrder order, CancellationToken cancellationToken = default)
    {
        var (record, cycle) = await LoadAsync(cycleId, cancellationToken);
        await ResolveBeforeEditAsync(record, cancellationToken);
        EnsureEditable(record);
        var visit = cycle.Visits.SingleOrDefault(item => item.CustomerId == customerId)
            ?? throw new InvalidOperationException("Cliente não pertence à rota deste ciclo.");
        if (visit.Status == "Pendente" && NextVisit(cycle)?.CustomerId != customerId)
            throw new InvalidOperationException("Atenda somente o próximo cliente da sequência.");
        ValidateOrder(order);
        order.Items = order.Items.GroupBy(item => item.ProductId).Select(group =>
        {
            var first = group.First();
            first.Quantity = group.Sum(item => item.Quantity);
            return first;
        }).ToList();
        visit.Order = order;
        visit.Status = "PedidoRegistrado";
        visit.SkipReason = null;
        visit.Note = null;
        await SaveCycleAsync(record, cycle, cancellationToken);
    }

    public async Task SkipNextAsync(Guid cycleId, string reason, string? note, CancellationToken cancellationToken = default)
    {
        var (record, cycle) = await LoadAsync(cycleId, cancellationToken);
        await ResolveBeforeEditAsync(record, cancellationToken);
        EnsureEditable(record);
        if (!SkipReasons.Contains(reason) || reason == "Outro" && string.IsNullOrWhiteSpace(note))
            throw new InvalidOperationException("Selecione um motivo válido; 'Outro' exige uma observação.");
        var visit = NextVisit(cycle) ?? throw new InvalidOperationException("Todas as visitas já foram concluídas.");
        visit.Status = "Pulado";
        visit.SkipReason = reason;
        visit.Note = note?.Trim();
        await SaveCycleAsync(record, cycle, cancellationToken);
    }

    public async Task RemoveOrderAsync(Guid cycleId, int customerId, string reason, string? note, CancellationToken cancellationToken = default)
    {
        var (record, cycle) = await LoadAsync(cycleId, cancellationToken);
        await ResolveBeforeEditAsync(record, cancellationToken);
        EnsureEditable(record);
        if (!SkipReasons.Contains(reason) || reason == "Outro" && string.IsNullOrWhiteSpace(note))
            throw new InvalidOperationException("Remover o pedido exige motivo de pulo válido.");
        var visit = cycle.Visits.SingleOrDefault(item => item.CustomerId == customerId && item.Status == "PedidoRegistrado")
            ?? throw new InvalidOperationException("Pedido local não encontrado.");
        visit.Order = null;
        visit.Status = "Pulado";
        visit.SkipReason = reason;
        visit.Note = note?.Trim();
        await SaveCycleAsync(record, cycle, cancellationToken);
    }

    public async Task<OrderGeneralSummaryDto?> SendAsync(Guid cycleId, CancellationToken cancellationToken = default)
    {
        var (record, cycle) = await LoadAsync(cycleId, cancellationToken);
        if (record.Status == "Sent") return null;
        EnsureEditable(record);
        if (cycle.Visits.Any(visit => visit.Status == "Pendente"))
            throw new InvalidOperationException("Conclua ou pule todas as visitas antes do envio.");
        var orderedVisits = cycle.Visits.Where(visit => visit.Status == "PedidoRegistrado").ToArray();
        if (orderedVisits.Length == 0) throw new InvalidOperationException("Ciclos sem pedidos são encerrados localmente e não enviados.");
        record.SendId ??= Guid.NewGuid();
        var sendId = record.SendId.Value;
        var request = BuildRequest(cycle, sendId);
        record.Status = "Sending";
        await repository.SaveAsync(record, cancellationToken);
        try
        {
            var prior = await api.FindBySendIdAsync(sendId, cancellationToken);
            var result = prior ?? await api.SubmitAsync(request, cancellationToken);
            record.Status = "Sent";
            record.ServerBatchId = result?.Id.ToString();
            record.IsActive = false;
            await repository.SaveAsync(record, cancellationToken);
            return result;
        }
        catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            record.Status = "Rejected";
            record.SendId = null;
            record.IsActive = true;
            await repository.SaveAsync(record, cancellationToken);
            throw new InvalidOperationException("A API rejeitou os dados. Corrija o rascunho; o próximo envio usará um identificador novo.", exception);
        }
        catch
        {
            record.Status = "ReadyToSend";
            await repository.SaveAsync(record, cancellationToken);
            throw;
        }
    }

    public async Task<DraftCycle> GetStateAsync(Guid cycleId, CancellationToken cancellationToken = default) =>
        (await LoadAsync(cycleId, cancellationToken)).Cycle;

    public static DraftVisit? NextVisit(DraftCycle cycle) => cycle.Visits.Where(visit => visit.Status == "Pendente")
        .OrderBy(visit => visit.VisitOrder).FirstOrDefault();

    private static SubmitOrderGeneralRequest BuildRequest(DraftCycle cycle, Guid sendId) => new(
        sendId, DateTime.SpecifyKind(cycle.RouteStartedAtUtc, DateTimeKind.Utc),
        cycle.Visits.OrderBy(visit => visit.VisitOrder).Select(visit => new SubmittedVisitDto(
            visit.CustomerId, visit.VisitOrder, visit.Status,
            visit.Status == "Pulado" ? visit.SkipReason : null, visit.Status == "Pulado" ? visit.Note : null)).ToArray(),
        cycle.Visits.Where(visit => visit.Status == "PedidoRegistrado" && visit.Order is not null).Select(visit => new SubmittedOrderDto(
            visit.CustomerId, visit.Order!.PaymentCondition,
            visit.Order.Items.Select(item => new SubmittedItemDto(item.ProductId, item.Quantity, item.UnitPrice)).ToArray(),
            visit.Order.PaymentMethodIds.Select(id => new SubmittedInstallmentDto(id)).ToArray())).ToArray());

    private static void ValidateOrder(DraftCustomerOrder order)
    {
        if (order.PaymentCondition is not ("À vista" or "7/14" or "7/14/21"))
            throw new InvalidOperationException("Selecione uma condição de pagamento válida.");
        if (order.Items.Count == 0 || order.Items.Any(item => item.ProductId <= 0 || item.Quantity <= 0 || item.UnitPrice < 0))
            throw new InvalidOperationException("Adicione pelo menos um item com quantidade positiva.");
        var expectedCount = order.PaymentCondition == "À vista" ? 1 : order.PaymentCondition == "7/14" ? 2 : 3;
        if (order.PaymentMethodIds.Count != expectedCount || order.PaymentMethodIds.Any(id => id <= 0))
            throw new InvalidOperationException("Escolha a forma de pagamento de cada parcela.");
    }

    private static void EnsureEditable(DraftCycleRecord record)
    {
        if (!record.IsActive || record.Status is "Sent" or "ClosedNoOrders" or "Sending")
            throw new InvalidOperationException("Ative um rascunho editável antes de alterá-lo.");
        if (record.Status == "ReadyToSend") record.Status = "InProgress";
    }

    private async Task<(DraftCycleRecord Record, DraftCycle Cycle)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await GetRecordAsync(id, cancellationToken);
        return (record, JsonSerializer.Deserialize<DraftCycle>(record.PayloadJson)
            ?? throw new InvalidOperationException("O rascunho local está inválido."));
    }

    private async Task<DraftCycleRecord> GetRecordAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetAsync(id, session.UserId, cancellationToken)
        ?? throw new InvalidOperationException("Rascunho não encontrado para essa conta.");

    private async Task SaveCycleAsync(DraftCycleRecord record, DraftCycle cycle, CancellationToken cancellationToken)
    {
        if (record.Status == "Rejected") record.SendId = null;
        record.Status = cycle.Visits.All(visit => visit.Status != "Pendente")
            ? cycle.Visits.Any(visit => visit.Status == "PedidoRegistrado") ? "ReadyToSend" : "ClosedNoOrders"
            : "InProgress";
        record.PayloadJson = JsonSerializer.Serialize(cycle);
        if (record.Status == "ClosedNoOrders") record.IsActive = false;
        await repository.SaveAsync(record, cancellationToken);
    }

    private async Task ResolveBeforeEditAsync(DraftCycleRecord record, CancellationToken cancellationToken)
    {
        if (record.SendId is not Guid sendId) return;
        var accepted = await api.FindBySendIdAsync(sendId, cancellationToken);
        if (accepted is not null)
        {
            record.Status = "Sent";
            record.ServerBatchId = accepted.Id.ToString();
            record.IsActive = false;
            await repository.SaveAsync(record, cancellationToken);
            throw new InvalidOperationException("A API já recebeu esse lote. O rascunho foi marcado como enviado e não pode ser editado.");
        }
        record.SendId = null;
        if (record.Status == "ReadyToSend") record.Status = "InProgress";
        await repository.SaveAsync(record, cancellationToken);
    }
}
