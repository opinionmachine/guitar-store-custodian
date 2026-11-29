using Custodian;
using Custodian.EntityFrameworkCore;
using Custodian.KeyStores.Local;
using Custodian.PostgreSql;
using GuitarStore.Privacy;
using Microsoft.EntityFrameworkCore;

namespace GuitarStore.Data;

public static class StoreHosting
{
    /// <summary>Registers Custodian and the shop's <see cref="StoreDb"/>. <paramref name="connectionString"/> gives the credential for each database role.</summary>
    public static IServiceCollection AddStore(this IServiceCollection services, Func<DbRole, string> connectionString, string keyDirectory)
    {
        services.AddCustodian(o =>
        {
            o.UsePostgreSql();

            // One credential per database role. Custodian picks the role from the signed-in user's purpose, never from the user.
            foreach (var role in Enum.GetValues<DbRole>())
            {
                o.Database.ConnectionString(role, connectionString(role));
            }

            // Keys on disk are fine for development. Production wants a key vault.
            o.KeyStore.UseLocal(keyDirectory);

            StorePolicy.Configure(o);
        });

        // Plain EF Core with the Npgsql provider; UseCustodian adds the enforcement.
        services.AddDbContext<StoreDb>((sp, db) => db.UseNpgsql().UseCustodian(sp));

        services.AddScoped<OrderDesk>();
        services.AddScoped<UnderTheHood>();

        return services;
    }
}
