using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("MySql");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Configure a connection string in ConnectionStrings:MySql or the ConnectionStrings__MySql environment variable.");
}

builder.Services.AddDbContext<DistribuidoraDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 4, 0))));
builder.Services.AddDataProtection();
builder.Services.AddSingleton<AccessTokenService>();
builder.Services.AddSingleton<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddAuthentication(AccessTokenService.Scheme)
    .AddScheme<AuthenticationSchemeOptions, ApiTokenAuthenticationHandler>(AccessTokenService.Scheme, _ => { });
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    if (app.Configuration.GetValue<bool>("Database:CreateSchemaOnStartup"))
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<DistribuidoraDbContext>();
        await SchemaInitializer.InitializeAsync(database);
        var adminLogin = app.Configuration["BootstrapAdmin:Login"]?.Trim().ToUpperInvariant();
        var adminPassword = app.Configuration["BootstrapAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(adminLogin) && !string.IsNullOrEmpty(adminPassword))
        {
            if (adminPassword.Length < 12)
                throw new InvalidOperationException("BootstrapAdmin:Password precisa ter pelo menos 12 caracteres.");
            if (!await database.Users.AnyAsync(user => user.Login == adminLogin))
            {
                var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
                var admin = new UserAccount { Name = "Administrador VanderPão", Login = adminLogin, Role = "Admin" };
                admin.PasswordHash = hasher.HashPassword(admin, adminPassword);
                database.Users.Add(admin);
                await database.SaveChangesAsync();
            }
        }
        var paymentMethods = new[] { "Pix", "Boleto", "Dinheiro", "Crédito", "Débito" };
        foreach (var methodName in paymentMethods)
        {
            if (!await database.PaymentMethods.AnyAsync(method => method.Name == methodName))
                database.PaymentMethods.Add(new PaymentMethod { Name = methodName });
        }
        await database.SaveChangesAsync();
    }
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
