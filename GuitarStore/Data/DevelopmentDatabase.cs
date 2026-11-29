using Custodian;
using GuitarStore.Model;
using GuitarStore.Privacy;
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
        catch (NpgsqlException e) when (e is not PostgresException)
        {
            // A server that answered, with a wrong password or a missing role, says so itself. Only "nobody answered" is Docker's fault.
            throw new InvalidOperationException("Could not reach PostgreSQL on localhost:5432. Run `docker compose up -d` first.", e);
        }
    }

    /// <summary>Eight guitars and three orders, once, on an empty database.</summary>
    public static async Task SeedAsync(IServiceProvider app, CancellationToken cancellationToken)
    {
        await using var scope = app.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StoreDb>();

        // Guitars are not personal data: anyone can read them, signed in or not. Writing anything still needs a connection
        // that may write, and Custodian opens one only for a signed-in role. In a request the cookie and the middleware
        // supply that; at startup there is no request, so Sam from sales is signed in by hand for the whole seed.
        if (await db.Guitars.AnyAsync(cancellationToken))
        {
            return;
        }

        var processing = scope.ServiceProvider.GetRequiredService<IProcessingContext>();
        var subjects = scope.ServiceProvider.GetRequiredService<ISubjectRegistry>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        var sam = new ActorIdentity(
            new ActorId(Staff.Sam.ActorId.ToString()),
            new HashSet<string> { Roles.Sales },
            new TenantId(Staff.StoreTenant),
            CorrelationId: "seed");

        using var actor = processing.BeginActor(sam);
        using var purpose = processing.Begin(Purposes.Orders);

        var guitars = new List<Guitar>
        {
            new() { Make = "Fender", Model = "Player Telecaster", Year = 2019, Price = 749m, InStock = 2 },
            new() { Make = "Gibson", Model = "Les Paul Studio", Year = 2017, Price = 1499m, InStock = 1 },
            new() { Make = "Martin", Model = "D-28", Year = 1998, Price = 3200m, InStock = 1 },
            new() { Make = "Taylor", Model = "314ce", Year = 2021, Price = 1999m, InStock = 0 },
            new() { Make = "Yamaha", Model = "FG800", Year = 2023, Price = 229m, InStock = 3 },
            new() { Make = "Ibanez", Model = "RG550", Year = 2020, Price = 999m, InStock = 2 },
            new() { Make = "Gretsch", Model = "G5420T Electromatic", Year = 2022, Price = 899m, InStock = 1 },
            new() { Make = "Squier", Model = "Classic Vibe '60s Jazzmaster", Year = 2024, Price = 449m, InStock = 2 },
        };
        db.Guitars.AddRange(guitars);
        await db.SaveChangesAsync(cancellationToken);

        // Orders are personal data. Custodian encrypts, stamps and audits them on save; this code just adds rows.
        var firstCustomers = new (Guitar Guitar, int DaysAgo, string Name, string Email, string Address)[]
        {
            (guitars[0], 21, "Jo Nilsson", "jo@example.com", "Storgatan 12, Lindhamn"),
            (guitars[1], 9, "Kim Berg", "kim@example.com", "Kyrkogatan 3, Lindhamn"),
            (guitars[5], 2, "Alex Lund", "alex@example.com", "Ringvägen 44, Björkvik"),
        };

        foreach (var (guitar, daysAgo, name, email, address) in firstCustomers)
        {
            var subject = await subjects.RegisterAsync(email, cancellationToken);
            db.Orders.Add(new Order
            {
                CustomerSubjectId = subject.Value,
                GuitarId = guitar.Id,
                Total = guitar.Price,
                PlacedAt = clock.GetUtcNow().AddDays(-daysAgo),
                CustomerName = name,
                Email = email,
                ShippingAddress = address,
            });
            guitar.InStock--;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
