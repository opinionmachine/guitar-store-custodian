using System.Net.Sockets;
using Custodian;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GuitarStore.Data;

/// <summary>Gets a fresh Docker database ready to use. Development only; a real deployment does this with migrations.</summary>
public static class DevelopmentDatabase
{
    /// <summary>Creates the shop's tables, then Custodian's own schema and the row-level-security policies, all as the owner role.</summary>
    public static async Task CreateSchemaAsync(string ownerConnectionString, string keyDirectory, CancellationToken cancellationToken)
    {
        try
        {
            // A second, throwaway container where every role resolves to the owner. The app itself never connects as the owner.
            await using var services = new ServiceCollection()
                .AddLogging()
                .AddStore(_ => ownerConnectionString, keyDirectory)
                .BuildServiceProvider();
            await using var scope = services.CreateAsyncScope();

            var db = scope.ServiceProvider.GetRequiredService<StoreDb>();
            await db.Database.EnsureCreatedAsync(cancellationToken);

            var owner = db.Database.GetDbConnection();
            await owner.OpenAsync(cancellationToken);
            await scope.ServiceProvider.GetRequiredService<ICustodianSchemaInstaller>().InstallAsync(owner, cancellationToken);
        }
        catch (Exception e) when (e is NpgsqlException or SocketException)
        {
            throw new InvalidOperationException("Could not reach PostgreSQL on localhost:5432. Run `docker compose up -d` first.", e);
        }
    }
}
