namespace Distribuidora.Mobile.Services;

public sealed class ApiSession
{
    private const string UrlKey = "api-base-url";
    private string? _token;
    public string ServerUrl { get; private set; } = Preferences.Default.Get(UrlKey, DefaultServerUrl());
    public string? AccessToken => _token;
    public int UserId { get; private set; }
    public string? Name { get; private set; }
    public string? Role { get; private set; }

    public void SetServerUrl(string serverUrl)
    {
        if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            throw new ArgumentException("Informe uma URL completa começando com http:// ou https://.", nameof(serverUrl));
        ServerUrl = uri.ToString().TrimEnd('/') + "/";
        Preferences.Default.Set(UrlKey, ServerUrl);
    }

    public async Task RestoreAsync()
    {
        _token = await SecureStorage.Default.GetAsync("access-token");
        if (_token is null) return;
        var id = Preferences.Default.Get("user-id", 0);
        UserId = id;
        Name = Preferences.Default.Get("user-name", string.Empty);
        Role = Preferences.Default.Get("user-role", string.Empty);
    }

    public async Task SaveAsync(int userId, string accessToken, string name, string role)
    {
        await SecureStorage.Default.SetAsync("access-token", accessToken);
        _token = accessToken;
        UserId = userId;
        Name = name;
        Role = role;
        Preferences.Default.Set("user-id", userId);
        Preferences.Default.Set("user-name", name);
        Preferences.Default.Set("user-role", role);
    }

    public async Task ClearAsync()
    {
        SecureStorage.Default.Remove("access-token");
        _token = null;
        UserId = 0;
        Name = null;
        Role = null;
        Preferences.Default.Remove("user-id");
        Preferences.Default.Remove("user-name");
        Preferences.Default.Remove("user-role");
    }

    private static string DefaultServerUrl()
    {
#if ANDROID
        return "http://10.0.2.2:5080/";
#else
        return "http://localhost:5080/";
#endif
    }
}
