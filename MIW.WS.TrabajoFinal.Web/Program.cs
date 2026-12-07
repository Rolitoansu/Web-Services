using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MIW.WS.TrabajoFinal.Web.Helpers;
using MIW.WS.TrabajoFinal.Web.Services;

// Los formularios envían los decimales con punto (1.399) sea cual sea el idioma del servidor.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

RequireSettings(builder.Configuration, "ApplicationSettings:APIEndPoint", "ApplicationSettings:SecurityEndPoint");

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<BackendExceptionFilter>();
    // Todos los formularios POST llevan token antiforgery (CSRF)
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/error/403";
    options.Cookie.Name = "TrabajoFinal.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<GasStationsService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<UsersService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Comprueba al arrancar que están todos los ajustes obligatorios.
static void RequireSettings(IConfiguration configuration, params string[] keys)
{
    var missing = keys.Where(k => string.IsNullOrWhiteSpace(configuration[k])).ToList();
    if (missing.Count > 0)
        throw new InvalidOperationException(
            "Faltan ajustes obligatorios: " + string.Join(", ", missing) +
            ". Defínelos como variables de entorno (p.ej. ApplicationSettings__APIEndPoint) o en appsettings.json.");
}
