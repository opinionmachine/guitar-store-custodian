using Custodian;
using GuitarStore.Privacy;

namespace GuitarStore.Model;

/// <summary>
/// A sale. The customer's details are kept to fulfil the order, two years after the last change, and are then
/// blanked while the row itself stays: the shop still needs to know what it sold and for how much.
/// </summary>
[PersonalDataEntity(
    Purpose = Purposes.Orders,
    LawfulBasis = LawfulBasis.Contract,
    Retention = "P2Y",
    Anchor = RetentionAnchor.LastActivity,
    OnExpiry = ExpiryAction.Anonymise)]
public sealed class Order
{
    public int Id { get; set; }

    /// <summary>Who the order is about. Custodian finds every row of a customer through this.</summary>
    [DataSubject]
    public Guid CustomerSubjectId { get; set; }

    public int GuitarId { get; set; }

    public decimal Total { get; set; }

    public DateTimeOffset PlacedAt { get; set; }

    /// <summary>Nullable, like the other personal fields: anonymisation nulls them and keeps the row.</summary>
    [PersonalData(DataCategory.Identity)]
    public string? CustomerName { get; set; }

    /// <summary>Stored encrypted. The blind index is what still lets the shop find an order by email.</summary>
    [PersonalData(DataCategory.Contact), Encrypted, BlindIndex]
    public string? Email { get; set; }

    [PersonalData(DataCategory.Location), Encrypted]
    public string? ShippingAddress { get; set; }
}
