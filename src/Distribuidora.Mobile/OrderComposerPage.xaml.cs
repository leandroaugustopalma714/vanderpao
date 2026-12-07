using System.Collections.ObjectModel;
using System.Globalization;
using Distribuidora.Mobile.Models;
using Distribuidora.Mobile.Services;
using Distribuidora.Core.Contracts;

namespace Distribuidora.Mobile;

public partial class OrderComposerPage : ContentPage
{
    private readonly Guid _cycleId;
    private readonly int _customerId;
    private readonly DraftCycleService _cycles;
    private readonly LocalCatalogRepository _catalog;
    private readonly SalesApiService _api;
    private readonly ApiSession _session;
    private readonly List<CachedProduct> _products = [];
    private readonly List<PaymentMethodDto> _methods = [];
    public ObservableCollection<DraftOrderItem> Cart { get; } = [];

    public OrderComposerPage(Guid cycleId, int customerId, DraftCycleService cycles,
        LocalCatalogRepository catalog, SalesApiService api, ApiSession session)
    {
        InitializeComponent();
        _cycleId = cycleId;
        _customerId = customerId;
        _cycles = cycles;
        _catalog = catalog;
        _api = api;
        _session = session;
        BindingContext = this;
        ConditionPicker.ItemsSource = new[] { "À vista", "7/14", "7/14/21" };
        ConditionPicker.SelectedIndex = 1;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var state = await _cycles.GetStateAsync(_cycleId);
            var visit = state.Visits.Single(item => item.CustomerId == _customerId);
            CustomerLabel.Text = visit.CustomerName;
            var today = DateTime.Today;
            _products.Clear();
            _products.AddRange((await _catalog.GetActiveProductsAsync()).Where(item => item.ExpirationDate is null || item.ExpirationDate.Value.Date >= today));
            GroupPicker.Items.Clear();
            GroupPicker.Items.Add("Todas as categorias");
            foreach (var group in _products.Select(item => item.GroupName ?? "Sem categoria").Distinct().Order()) GroupPicker.Items.Add(group);
            GroupPicker.SelectedIndex = 0;
            var methods = await _api.GetPaymentMethodsAsync();
            _methods.Clear();
            _methods.AddRange(methods);
            if (_methods.Count == 0) ErrorLabel.Text = "Nenhuma forma de pagamento foi sincronizada.";
            foreach (var picker in MethodPickers()) picker.ItemsSource = _methods;

            if (visit.Order is not null)
            {
                Cart.Clear();
                foreach (var item in visit.Order.Items) Cart.Add(new DraftOrderItem
                { ProductId = item.ProductId, ProductName = item.ProductName, UnitPrice = item.UnitPrice, Quantity = item.Quantity });
                ConditionPicker.SelectedItem = visit.Order.PaymentCondition;
                SelectPaymentMethods(visit.Order.PaymentMethodIds);
            }
            UpdateTotals();
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
        {
            ErrorLabel.Text = "O catálogo ainda não foi sincronizado. Volte e sincronize produtos antes de montar o pedido.";
        }
    }

    private void OnGroupChanged(object? sender, EventArgs e)
    {
        var group = GroupPicker.SelectedItem?.ToString();
        var filtered = group is null or "Todas as categorias" ? _products : _products.Where(item => (item.GroupName ?? "Sem categoria") == group).ToList();
        ProductPicker.ItemsSource = filtered;
        ProductPicker.SelectedIndex = -1;
        SelectedProductPrice.Text = "Selecione um produto";
    }

    private void OnProductChanged(object? sender, EventArgs e)
    {
        if (ProductPicker.SelectedItem is CachedProduct product)
            SelectedProductPrice.Text = $"{product.Price.ToString("C", CultureInfo.GetCultureInfo("pt-BR"))} · estoque informativo: {product.AvailableStock}";
    }

    private void OnAddItemClicked(object? sender, EventArgs e)
    {
        if (ProductPicker.SelectedItem is not CachedProduct product) { ErrorLabel.Text = "Selecione um produto."; return; }
        var existing = Cart.FirstOrDefault(item => item.ProductId == product.Id);
        if (existing is null) Cart.Add(new DraftOrderItem { ProductId = product.Id, ProductName = product.Name, UnitPrice = product.Price, Quantity = (int)QuantityStepper.Value });
        else { existing.Quantity += (int)QuantityStepper.Value; var index = Cart.IndexOf(existing); Cart[index] = existing; }
        QuantityStepper.Value = 1;
        ErrorLabel.Text = string.Empty;
        UpdateTotals();
    }

    private void OnRemoveItemClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: DraftOrderItem item }) Cart.Remove(item);
        UpdateTotals();
    }

    private void OnConditionChanged(object? sender, EventArgs e)
    {
        var count = ConditionPicker.SelectedIndex switch { 0 => 1, 1 => 2, 2 => 3, _ => 2 };
        Method1Label.IsVisible = Method1Picker.IsVisible = count >= 1;
        Method2Label.IsVisible = Method2Picker.IsVisible = count >= 2;
        Method3Label.IsVisible = Method3Picker.IsVisible = count >= 3;
        UpdateTotals();
    }

    private void OnMethodChanged(object? sender, EventArgs e) => UpdateTotals();

    private async void OnSaveOrderClicked(object? sender, EventArgs e)
    {
        try
        {
            var count = ConditionPicker.SelectedIndex switch { 0 => 1, 1 => 2, 2 => 3, _ => 0 };
            var ids = MethodPickers().Take(count).Select(picker => (picker.SelectedItem as PaymentMethodDto)?.Id ?? 0).ToList();
            await _cycles.SetOrderAsync(_cycleId, _customerId, new DraftCustomerOrder
            {
                PaymentCondition = ConditionPicker.SelectedItem?.ToString() ?? string.Empty,
                PaymentMethodIds = ids,
                Items = Cart.Select(item => new DraftOrderItem
                { ProductId = item.ProductId, ProductName = item.ProductName, UnitPrice = item.UnitPrice, Quantity = item.Quantity }).ToList()
            });
            await Navigation.PopAsync();
        }
        catch (InvalidOperationException exception) { ErrorLabel.Text = exception.Message; }
    }

    private void UpdateTotals()
    {
        var requestedTotal = decimal.Round(Cart.Sum(item => item.Quantity * item.UnitPrice), 2, MidpointRounding.AwayFromZero);
        var condition = ConditionPicker.SelectedItem?.ToString();
        var installmentCount = condition switch { "À vista" => 1, "7/14" => 2, "7/14/21" => 3, _ => 0 };
        var total = condition == "À vista" ? decimal.Round(requestedTotal * 0.82m, 2, MidpointRounding.AwayFromZero) : requestedTotal;
        TotalLabel.Text = $"Total previsto: {requestedTotal.ToString("C", CultureInfo.GetCultureInfo("pt-BR"))}";
        if (installmentCount <= 0) { PreviewLabel.Text = string.Empty; return; }
        var standard = decimal.Round(total / installmentCount, 2, MidpointRounding.AwayFromZero);
        var values = Enumerable.Range(0, installmentCount).Select(index => index == installmentCount - 1
            ? total - standard * (installmentCount - 1) : standard).ToArray();
        var deadlineDays = condition == "À vista" ? new[] { 0 } : condition == "7/14" ? new[] { 7, 14 } : new[] { 7, 14, 21 };
        PreviewLabel.Text = "Prévia das parcelas: " + string.Join(" · ", values.Select((value, index) =>
            $"{index + 1}: {value.ToString("C", CultureInfo.GetCultureInfo("pt-BR"))} (D+{deadlineDays[index]})"));
        var paymentPickers = MethodPickers().ToArray();
        SaveOrderButton.IsEnabled = Cart.Count > 0 && Enumerable.Range(0, installmentCount).All(index => paymentPickers[index].SelectedItem is PaymentMethodDto);
    }

    private IEnumerable<Picker> MethodPickers() { yield return Method1Picker; yield return Method2Picker; yield return Method3Picker; }

    private void SelectPaymentMethods(IReadOnlyList<int> ids)
    {
        var pickers = MethodPickers().ToArray();
        for (var i = 0; i < Math.Min(ids.Count, pickers.Length); i++)
            pickers[i].SelectedItem = _methods.FirstOrDefault(method => method.Id == ids[i]);
    }
}
