using System.Collections.ObjectModel;
using System.Globalization;
using Distribuidora.Mobile.Models;
using Distribuidora.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Distribuidora.Mobile;

public partial class MainPage : ContentPage
{
    private readonly CatalogSyncService _syncService;
    private readonly LocalCatalogRepository _localCatalog;
    private readonly ApiSession _session;
    private readonly IServiceProvider _services;
    private readonly DraftCycleService _cycles;
    private readonly DraftOrderRepository _draftRepository;
    private readonly SalesApiService _salesApi;
    private DraftCycleRecord? _selectedCycle;

    public ObservableCollection<CachedProduct> Products { get; } = [];
    public ObservableCollection<DraftCycleRecord> Cycles { get; } = [];

    public MainPage(CatalogSyncService syncService, LocalCatalogRepository localCatalog, ApiSession session,
        IServiceProvider services, DraftCycleService cycles, DraftOrderRepository draftRepository, SalesApiService salesApi)
    {
        InitializeComponent();
        _syncService = syncService;
        _localCatalog = localCatalog;
        _session = session;
        _services = services;
        _cycles = cycles;
        _draftRepository = draftRepository;
        _salesApi = salesApi;
        BindingContext = this;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadLocalCatalogAsync();
        await LoadCyclesAsync();
    }

    private async Task LoadCyclesAsync()
    {
        Cycles.Clear();
        foreach (var cycle in await _cycles.GetAllAsync()) Cycles.Add(cycle);
    }

    private async Task LoadLocalCatalogAsync()
    {
        var products = await _localCatalog.GetActiveProductsAsync();
        Products.Clear();
        foreach (var product in products) Products.Add(product);
        SyncStatusLabel.Text = products.Count == 0
            ? "Nenhum produto salvo neste aparelho."
            : $"{products.Count} produtos disponíveis neste aparelho.";
        SyncDateLabel.Text = products.Count == 0
            ? "O catálogo será armazenado localmente após a primeira sincronização."
            : $"Atualizados em {products.Max(product => product.SyncedAtUtc).ToLocalTime():dd/MM/yyyy HH:mm}";
    }

    private async void OnSyncClicked(object? sender, EventArgs e)
    {
        SyncButton.IsEnabled = false;
        SyncButton.Text = "Sincronizando…";
        try
        {
            var count = await _syncService.SynchronizeAsync();
            await LoadLocalCatalogAsync();
            SyncStatusLabel.Text = $"Sincronização concluída · {count} produtos ativos.";
        }
        catch (HttpRequestException exception)
        {
            if (exception.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await _session.ClearAsync();
                Application.Current!.Windows[0].Page = _services.GetRequiredService<LoginPage>();
                return;
            }
            SyncStatusLabel.Text = "Sem conexão com a API. Exibindo o catálogo local.";
            await LoadLocalCatalogAsync();
        }
        catch (TaskCanceledException)
        {
            SyncStatusLabel.Text = "A conexão demorou para responder. Tente novamente.";
            await LoadLocalCatalogAsync();
        }
        finally
        {
            SyncButton.IsEnabled = true;
            SyncButton.Text = "Sincronizar";
        }
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        await _session.ClearAsync();
        Application.Current!.Windows[0].Page = _services.GetRequiredService<LoginPage>();
    }

    private async void OnStartCycleClicked(object? sender, EventArgs e)
    {
        try
        {
            var record = await _cycles.StartNewAsync();
            await LoadCyclesAsync();
            await Navigation.PushAsync(new OrdersPage(Guid.Parse(record.Id), _cycles, _draftRepository,
                _localCatalog, _salesApi, _session));
        }
        catch (Exception exception) when (exception is InvalidOperationException or HttpRequestException or TaskCanceledException)
        {
            await DisplayAlertAsync("Não foi possível iniciar", exception.Message, "OK");
        }
    }

    private async void OnCycleSelected(object? sender, SelectionChangedEventArgs e)
    {
        _selectedCycle = e.CurrentSelection.FirstOrDefault() as DraftCycleRecord;
        if (_selectedCycle is null) return;
        var cycleId = Guid.Parse(_selectedCycle.Id);
        try
        {
            if (!_selectedCycle.IsActive) await _cycles.ActivateAsync(cycleId);
            await Navigation.PushAsync(new OrdersPage(cycleId, _cycles, _draftRepository, _localCatalog, _salesApi, _session));
        }
        catch (InvalidOperationException exception) { await DisplayAlertAsync("Ciclo", exception.Message, "OK"); }
        finally { CycleList.SelectedItem = null; _selectedCycle = null; await LoadCyclesAsync(); }
    }

    private async void OnCreateCustomerClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new CreateCustomerPage(_salesApi));
    }
}
