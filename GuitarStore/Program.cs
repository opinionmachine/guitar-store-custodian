using GuitarStore.Components;
using GuitarStore.Data;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

var keyDirectory = configuration["KeyStore:Directory"] ?? throw new InvalidOperationException("Set KeyStore:Directory.");
string ConnectionString(string name) =>
    configuration.GetConnectionString(name) ?? throw new InvalidOperationException($"Set ConnectionStrings:{name}.");

builder.Services.AddRazorComponents();
builder.Services.AddStore(role => ConnectionString(role.ToString()), keyDirectory);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await DevelopmentDatabase.CreateSchemaAsync(ConnectionString("Owner"), keyDirectory, CancellationToken.None);
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.MapStaticAssets();
app.MapRazorComponents<App>();

app.Run();
