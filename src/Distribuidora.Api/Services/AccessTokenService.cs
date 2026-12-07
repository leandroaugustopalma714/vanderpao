using System.Security.Claims;
using System.Text;
using Distribuidora.Api.Entities;
using Microsoft.AspNetCore.DataProtection;

namespace Distribuidora.Api.Services;

public sealed class AccessTokenService(IDataProtectionProvider provider)
{
    public const string Scheme = "VanderPaoBearer";
    private readonly IDataProtector _protector = provider.CreateProtector("VanderPao.Api.AccessToken.v1");

    public string Issue(UserAccount user)
    {
        var expires = DateTimeOffset.UtcNow.AddHours(12);
        var payload = string.Join('\n', user.Id, user.Role, expires.ToUnixTimeSeconds(),
            Convert.ToBase64String(Encoding.UTF8.GetBytes(user.Name)));
        return _protector.Protect(payload);
    }

    public ClaimsPrincipal? Validate(string token)
    {
        try
        {
            var fields = _protector.Unprotect(token).Split('\n');
            if (fields.Length != 4 || !int.TryParse(fields[0], out var id) || id <= 0 ||
                !long.TryParse(fields[2], out var expiry) || expiry <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                return null;
            var name = Encoding.UTF8.GetString(Convert.FromBase64String(fields[3]));
            var identity = new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, id.ToString()),
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.Role, fields[1])
            ], Scheme);
            return new ClaimsPrincipal(identity);
        }
        catch
        {
            return null;
        }
    }
}
