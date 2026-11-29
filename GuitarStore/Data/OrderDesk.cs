using Custodian;
using GuitarStore.Model;
using GuitarStore.Privacy;
using Microsoft.EntityFrameworkCore;

namespace GuitarStore.Data;

/// <summary>One row of the orders grid. The three personal fields are whatever Custodian let the reader have.</summary>
public sealed record OrderRow(
    int Id,
    string Guitar,
    decimal Total,
    DateTimeOffset PlacedAt,
    string? CustomerName,
    string? Email,
    string? ShippingAddress);

public sealed record NewOrder(int GuitarId, string CustomerName, string Email, string ShippingAddress);

/// <summary>
/// Everything the shop does with orders. Each method says why it is touching personal data, with <c>processing.Begin</c>,
/// and then runs ordinary EF Core. Custodian decides per field what the signed-in role gets back.
/// </summary>
public sealed class OrderDesk(
    StoreDb db,
    ISubjectRegistry subjects,
    ISubjectRightsService rights,
    IProcessingContext processing,
    TimeProvider clock)
{
    public async Task<IReadOnlyList<OrderRow>> ListAsync(CancellationToken cancellationToken)
    {
        using var orders = processing.Begin(Purposes.Orders);
        return await RowsAsync(db.Orders.AsNoTracking(), cancellationToken);
    }

    /// <summary>The same query for the analyst, who works for a purpose no order is held for.</summary>
    public async Task<IReadOnlyList<OrderRow>> ListForAnalyticsAsync(CancellationToken cancellationToken)
    {
        using var analytics = processing.Begin(Purposes.Analytics);
        return await RowsAsync(db.Orders.AsNoTracking(), cancellationToken);
    }

    /// <summary>Finds a customer's orders by email although the email column holds ciphertext: the blind index does the matching.</summary>
    public async Task<IReadOnlyList<OrderRow>> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        using var orders = processing.Begin(Purposes.Orders);
        if (await subjects.FindAsync(NormaliseEmail(email), cancellationToken) is not { } subject)
        {
            return [];
        }

        return await RowsAsync(db.Orders.AsNoTracking().Where(o => o.CustomerSubjectId == subject.Value), cancellationToken);
    }

    public async Task<Order> PlaceAsync(NewOrder order, CancellationToken cancellationToken)
    {
        var email = NormaliseEmail(order.Email);

        // Check the sale before touching the person: a refused order should leave no trace of who tried to place it.
        var guitar = await db.Guitars.SingleOrDefaultAsync(g => g.Id == order.GuitarId, cancellationToken)
            ?? throw new InvalidOperationException("That guitar is not in the catalogue.");
        if (guitar.InStock == 0)
        {
            throw new InvalidOperationException($"The {guitar.Make} {guitar.Model} is out of stock.");
        }

        // Registering the customer gives us their subject id; a customer who ordered before gets the same one back.
        SubjectId subject;
        using (processing.Begin(Purposes.Orders))
        {
            subject = await subjects.RegisterAsync(email, cancellationToken);
        }

        // Naming the subject on the scope ties the write to the person it is about.
        using (processing.Begin(Purposes.Orders, subject))
        {
            var placed = new Order
            {
                CustomerSubjectId = subject.Value,
                GuitarId = guitar.Id,
                Total = guitar.Price,
                PlacedAt = clock.GetUtcNow(),
                CustomerName = order.CustomerName.Trim(),
                Email = email,
                ShippingAddress = order.ShippingAddress.Trim(),
            };
            guitar.InStock--;
            db.Orders.Add(placed);
            await db.SaveChangesAsync(cancellationToken);
            return placed;
        }
    }

    /// <summary>
    /// A customer asks to be forgotten. One call: Custodian anonymises their orders (this entity's expiry action), destroys
    /// their key and records a tombstone, so a restored backup can be brought back in line with <c>ReplayErasuresAsync</c>.
    /// Null when the email is unknown.
    /// </summary>
    public async Task<ErasureReceipt?> ForgetAsync(string email, string reason, CancellationToken cancellationToken)
    {
        using var subjectRights = processing.Begin(Purposes.SubjectRights);
        if (await subjects.FindAsync(NormaliseEmail(email), cancellationToken) is not { } subject)
        {
            return null;
        }

        return await rights.EraseAsync(subject, reason, cancellationToken);
    }

    /// <summary>The blind index matches exact bytes, so one spelling of an address is used everywhere.</summary>
    public static string NormaliseEmail(string email) => email.Trim().ToLowerInvariant();

    private async Task<IReadOnlyList<OrderRow>> RowsAsync(IQueryable<Order> orders, CancellationToken cancellationToken)
    {
        // The personal query is kept as plain as the ones in Custodian's guide; the guitar names are looked up separately.
        var rows = await orders.OrderByDescending(o => o.PlacedAt).ToListAsync(cancellationToken);
        var guitars = await db.Guitars.AsNoTracking().ToDictionaryAsync(g => g.Id, g => $"{g.Make} {g.Model}", cancellationToken);
        return rows
            .Select(o => new OrderRow(o.Id, guitars.GetValueOrDefault(o.GuitarId, "?"), o.Total, o.PlacedAt, o.CustomerName, o.Email, o.ShippingAddress))
            .ToList();
    }
}
