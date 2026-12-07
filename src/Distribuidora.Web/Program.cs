var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<Distribuidora.Web.Services.ApiAuthenticationHeaderHandler>();
builder.Services.AddAuthentication("VanderPaoCookie").AddCookie("VanderPaoCookie", options =>
{
    options.LoginPath = "/Login/Index";
    options.LogoutPath = "/Login/Logout";
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
});
builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<Distribuidora.Web.Services.DistribuidoraApiClient>(client =>
{
    var apiUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5080/";
    client.BaseAddress = new Uri(apiUrl.EndsWith('/') ? apiUrl : $"{apiUrl}/");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<Distribuidora.Web.Services.ApiAuthenticationHeaderHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
