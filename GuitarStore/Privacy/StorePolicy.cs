using Custodian;

namespace GuitarStore.Privacy;

/// <summary>Who may process what. The classification sits on the entities; this is the other half a privacy officer would read.</summary>
public static class StorePolicy
{
    public static void Configure(CustodianOptionsBuilder o)
    {
        // Each application role gets a database role and the purposes it may work for.
        o.Roles.Map(Roles.Sales, DbRole.Writer, [Purposes.Orders]);
        o.Roles.Map(Roles.Workshop, DbRole.Reader, []);
        o.Roles.Map(Roles.Analyst, DbRole.Reader, [Purposes.Analytics]);
        o.Roles.Map(Roles.PrivacyOfficer, DbRole.Privacy, [Purposes.SubjectRights]);

        // Reading outside your purpose is refused, except for the analyst, who gets the row with the people masked.
        o.Access.OnPurposeViolation(ViolationMode.Deny);
        o.Access.ForRole(Roles.Analyst).OnPurposeViolation(ViolationMode.Mask);
    }
}
