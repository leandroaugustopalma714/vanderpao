namespace Distribuidora.Core.Contracts;

public sealed record UserDto(int Id, string Name, string Login, string Role, bool Active);

public sealed record CreateSellerRequest(string Name, string Login, string Password);

public sealed record LoginRequest(string Login, string Password);

public sealed record LoginResponse(int UserId, string AccessToken, string Name, string Role);
