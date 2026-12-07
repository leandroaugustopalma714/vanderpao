using System.Collections.ObjectModel;
using Distribuidora.Mobile.Models;
using Distribuidora.Mobile.Services;

namespace Distribuidora.Mobile;

public partial class OrdersPage : ContentPage
{
    private readonly Guid _cycleId;
    private readonly DraftCycleService _cycles;
    private readonly DraftOrderRepository _repository;
    private readonly LocalCatalogRepository _catalog;
    private readonly SalesApiService _api;
    private readonly ApiSession _session;
    private DraftCycle _cycle = new();
    public ObservableCollection<DraftVisit> Visits { get; } = [];

    public OrdersPage(Guid cycleId, DraftCycleService cycles, DraftOrderRepository repository,
        LocalCatalogRepository catalog, SalesApiService api, ApiSession session)
    {
        InitializeComponent();
        _cycleId = cycleId;
        _cycles = cycles;
        _repository = repository;
        _catalog = catalog;
        _api = api;
        _session = session;
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        _cycle = await _cycles.GetStateAsync(_cycleId);
        Visits.Clear();
        foreach (var visit in _cycle.Visits.OrderBy(item => item.VisitOrder)) Visits.Add(visit);
        var record = await _repository.GetAsync(_cycleId, _session.UserId);
        if (record is null) { await DisplayAlertAsync("Ciclo", "Rascunho local não encontrado.", "OK"); return; }
        StatusLabel.Text = record.Status;
        var completed = _cycle.Visits.Count(item => item.Status != "Pendente");
        ProgressLabel.Text = $"{completed} de {_cycle.Visits.Count} visitas concluídas · {_cycle.Visits.Count(item => item.Status == "PedidoRegistrado")} pedidos";
        var next = DraftCycleService.NextVisit(_cycle);
        NextCustomerLabel.Text = next?.CustomerName ?? (record.Status == "ClosedNoOrders" ? "Ciclo encerrado sem pedidos" : "Rota concluída");
        OrderButton.IsEnabled = next is not null;
        HistoryButton.IsEnabled = next is not null;
        SkipButton.IsEnabled = next is not null;
        SendButton.IsEnabled = record.Status == "ReadyToSend" || record.Status == "Rejected";
        if (record.Status == "Sent") SendButton.Text = "Enviado";
        else SendButton.Text = record.Status == "ReadyToSend" ? "Enviar pedidos" : "Enviar";
        ResultLabel.IsVisible = false;
        if (record.ServerBatchId is not null && Guid.TryParse(record.ServerBatchId, out var batchId))
        {
            try
            {
                var result = await _api.GetOrderResultAsync(batchId);
                if (result is not null)
                {
                    ResultLabel.Text = string.Join(" · ", result.Orders.Select(order =>
                        $"{order.CustomerName}: {order.Status}" + (order.Receivables.Count == 0 ? string.Empty :
                            " · " + string.Join(", ", order.Receivables.Select(receivable => $"P{receivable.Number} {receivable.BaseValue:C} {receivable.Status}")))));
                    if (result.Status == "Cancelled") ResultLabel.Text = $"Lote cancelado: {result.CancellationReason}";
                    ResultLabel.IsVisible = true;
                }
            }
            catch (HttpRequestException) { ResultLabel.Text = "Conecte-se à API para atualizar o resultado do lote."; ResultLabel.IsVisible = true; }
        }
    }

    private async void OnHistoryClicked(object? sender, EventArgs e)
    {
        var visit = DraftCycleService.NextVisit(_cycle);
        if (visit is null) return;
        try
        {
            var history = await _api.GetCustomerHistoryAsync(visit.CustomerId);
            if (history is null || history.Orders.Count == 0) { await DisplayAlertAsync("Histórico", "Este cliente ainda não tem vendas confirmadas.", "OK"); return; }
            var text = string.Join("\n\n", history.Orders.Take(5).Select(order =>
                $"{order.Status} · total atendido {order.FinalTotal:C}\n" + string.Join(", ", order.Items.Select(item => $"{item.ProductName}: {item.QuantityFulfilled}"))));
            await DisplayAlertAsync($"Histórico · {history.CustomerName}", text, "Fechar");
        }
        catch (HttpRequestException) { await DisplayAlertAsync("Histórico", "Conecte-se à API para consultar o histórico do cliente.", "OK"); }
    }

    private async void OnAddOrderClicked(object? sender, EventArgs e)
    {
        var visit = DraftCycleService.NextVisit(_cycle);
        if (visit is null) return;
        await Navigation.PushAsync(new OrderComposerPage(_cycleId, visit.CustomerId, _cycles, _catalog, _api, _session));
    }

    private async void OnEditOrderClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: DraftVisit visit } || visit.Status != "PedidoRegistrado") return;
        var record = await _repository.GetAsync(_cycleId, _session.UserId);
        if (record is null || record.Status is "Sent" or "Sending") return;
        var action = await DisplayActionSheetAsync(visit.CustomerName, "Fechar", null, "Editar pedido", "Remover pedido");
        if (action == "Editar pedido")
            await Navigation.PushAsync(new OrderComposerPage(_cycleId, visit.CustomerId, _cycles, _catalog, _api, _session));
        else if (action == "Remover pedido")
        {
            var reason = await DisplayActionSheetAsync("Motivo obrigatório", "Cancelar", null, "Não fará pedido", "Local fechado", "Indisponível", "Outro");
            if (reason is null or "Cancelar") return;
            var note = reason == "Outro" ? await DisplayPromptAsync("Observação", "Informe o motivo") : null;
            try { await _cycles.RemoveOrderAsync(_cycleId, visit.CustomerId, reason, note); await RefreshAsync(); }
            catch (InvalidOperationException exception) { await DisplayAlertAsync("Pedido", exception.Message, "OK"); }
        }
    }

    private async void OnSkipClicked(object? sender, EventArgs e)
    {
        var reason = await DisplayActionSheetAsync("Motivo obrigatório", "Cancelar", null, "Não fará pedido", "Local fechado", "Indisponível", "Outro");
        if (reason is null or "Cancelar") return;
        var note = reason == "Outro" ? await DisplayPromptAsync("Observação", "Informe o motivo") : null;
        try { await _cycles.SkipNextAsync(_cycleId, reason, note); await RefreshAsync(); }
        catch (InvalidOperationException exception) { await DisplayAlertAsync("Visita", exception.Message, "OK"); }
    }

    private async void OnSendClicked(object? sender, EventArgs e)
    {
        var confirm = await DisplayAlertAsync("Enviar pedidos", "Enviar este lote concluído para a loja?", "Enviar", "Voltar");
        if (!confirm) return;
        SendButton.IsEnabled = false;
        try
        {
            var result = await _cycles.SendAsync(_cycleId);
            await DisplayAlertAsync("Lote enviado", $"A loja recebeu {result?.OrderCount ?? 0} pedidos.", "OK");
            await RefreshAsync();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            await DisplayAlertAsync("Envio", exception.Message, "OK");
            await RefreshAsync();
        }
        finally { SendButton.IsEnabled = true; }
    }

    private async void OnPauseClicked(object? sender, EventArgs e)
    {
        await _cycles.PauseAsync(_cycleId);
        await Navigation.PopAsync();
    }
}
