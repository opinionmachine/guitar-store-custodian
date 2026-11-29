using Custodian.AspNetCore;
using GuitarStore.Auth;
using GuitarStore.Components;
using GuitarStore.Data;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

var keyDirectory = Path.Combine(
    builder.Environment.ContentRootPath,
    configuration["KeyStore:Directory"] ?? throw new InvalidOperationException("Set KeyStore:Directory."));
string ConnectionString(string name) =>
    configuration.GetConnectionString(name) ?? throw new InvalidOperationException($"Set ConnectionStrings:{name}.");

builder.Services.AddRazorComponents();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
builder.Services.AddAuthorization();
builder.Services.AddStore(role => ConnectionString(role.ToString()), keyDirectory);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await DevelopmentDatabase.CreateSchemaAsync(ConnectionString("Owner"), keyDirectory, CancellationToken.None);
    await DevelopmentDatabase.SeedAsync(app.Services, CancellationToken.None);
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

// Authentication first, so the middleware has a user to read; Custodian holds that user's actor for the length of the request.
app.UseAuthentication();
app.UseAuthorization();
app.UseCustodianContext();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapStaffSignIn();
app.MapRazorComponents<App>();

app.Run();
