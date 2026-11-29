namespace GuitarStore.Privacy;

/// <summary>Why the shop touches personal data. Every personal entity and every bit of code that reads one names one of these.</summary>
public static class Purposes
{
    /// <summary>Taking an order and getting the guitar to the customer.</summary>
    public const string Orders = "orders";

    /// <summary>Sales figures. Nothing is held for this purpose, so whoever works for it sees people masked.</summary>
    public const string Analytics = "analytics";

    /// <summary>Answering a customer who asks to be forgotten.</summary>
    public const string SubjectRights = "subject-rights";
}
