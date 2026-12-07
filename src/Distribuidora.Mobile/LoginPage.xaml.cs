using Distribuidora.Mobile.Services;

namespace Distribuidora.Mobile;

public partial class LoginPage : ContentPage
{
    private readonly ApiAuthService _auth;
    private readonly ApiSession _session;
    private readonly MainPage _mainPage;
    private bool _checkingSession;

    public LoginPage(ApiAuthService auth, ApiSession session, MainPage mainPage)
    {
        InitializeComponent();
        _auth = auth;
        _session = session;
        _mainPage = mainPage;
        ServerUrlEntry.Text = session.ServerUrl;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_checkingSession) return;
        _checkingSession = true;
        try
        {
            if (await _auth.RestoreAndValidateAsync()) ShowCatalog();
            else if (_session.AccessToken is not null) StatusLabel.Text = "Sessão expirada. Entre novamente.";
        }
        catch (HttpRequestException)
        {
            StatusLabel.Text = "Não foi possível validar a sessão. Confira o endereço da API e entre novamente.";
        }
        finally { _checkingSession = false; }
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LoginEntry.Text) || string.IsNullOrEmpty(PasswordEntry.Text))
        {
            StatusLabel.Text = "Informe login e senha.";
            return;
        }

        LoginButton.IsEnabled = false;
        LoginButton.Text = "Entrando…";
        StatusLabel.Text = string.Empty;
        try
        {
            _session.SetServerUrl(ServerUrlEntry.Text?.Trim() ?? string.Empty);
            await _auth.LoginAsync(LoginEntry.Text, PasswordEntry.Text);
            PasswordEntry.Text = string.Empty;
            ShowCatalog();
        }
        catch (UnauthorizedAccessException exception) { StatusLabel.Text = exception.Message; }
        catch (HttpRequestException exception)
        {
            StatusLabel.Text = exception.StatusCode == System.Net.HttpStatusCode.Unauthorized
                ? "Login ou senha inválidos."
                : "API indisponível. Confira o endereço e a conexão da máquina.";
        }
        catch (ArgumentException exception) { StatusLabel.Text = exception.Message; }
        finally
        {
            LoginButton.IsEnabled = true;
            LoginButton.Text = "Entrar";
        }
    }

    private void ShowCatalog()
    {
        if (Application.Current?.Windows.Count > 0)
            Application.Current.Windows[0].Page = new NavigationPage(_mainPage);
    }
}
