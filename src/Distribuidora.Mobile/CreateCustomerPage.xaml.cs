using Distribuidora.Core.Contracts;
using Distribuidora.Mobile.Services;

namespace Distribuidora.Mobile;

public partial class CreateCustomerPage : ContentPage
{
    private readonly SalesApiService _api;

    public CreateCustomerPage(SalesApiService api)
    {
        InitializeComponent();
        _api = api;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LegalNameEntry.Text))
        {
            StatusLabel.Text = "Informe o nome do cliente.";
            return;
        }
        SaveButton.IsEnabled = false;
        try
        {
            var result = await _api.CreateCustomerAsync(new SaveCustomerRequest(
                LegalNameEntry.Text, TradeNameEntry.Text, TaxIdEntry.Text, PhoneEntry.Text, EmailEntry.Text,
                StreetEntry.Text, NumberEntry.Text, NeighborhoodEntry.Text, PostalCodeEntry.Text,
                CityEntry.Text, StateEntry.Text, 0, 0, 0));
            if (result is null) throw new HttpRequestException("A API não confirmou o cadastro.");
            await DisplayAlertAsync("Cliente cadastrado", "O cliente foi associado à sua carteira e será incluído na rota após 24 horas.", "OK");
            await Navigation.PopAsync();
        }
        catch (HttpRequestException exception)
        {
            StatusLabel.Text = exception.StatusCode == System.Net.HttpStatusCode.Unauthorized
                ? "Sua sessão expirou. Entre novamente para cadastrar o cliente."
                : "Não foi possível cadastrar. Confira os dados e a conexão.";
        }
        finally { SaveButton.IsEnabled = true; }
    }
}
