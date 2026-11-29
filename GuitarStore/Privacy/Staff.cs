namespace GuitarStore.Privacy;

/// <summary>The application roles. Custodian maps each to a database role and a set of purposes.</summary>
public static class Roles
{
    public const string Sales = "Sales";
    public const string Workshop = "Workshop";
    public const string Analyst = "Analyst";
    public const string PrivacyOfficer = "PrivacyOfficer";
}

/// <summary>Someone who works here. <paramref name="ActorId"/> is what Custodian writes to the audit trail, so it is an id, not a name.</summary>
public sealed record StaffMember(string Key, string Name, Guid ActorId, string Role);

/// <summary>Four pretend staff members and the one shop they all work in. A real app gets these from its identity provider.</summary>
public static class Staff
{
    /// <summary>Custodian is multi-tenant; this shop is the only tenant.</summary>
    public static readonly Guid StoreTenant = Guid.Parse("7c1b5a3e-0d4f-4b8a-9e2d-1f6a0c3b5d71");

    public static StaffMember Sam { get; } = new("sam", "Sam", Guid.Parse("a1d6e3f0-1b2c-4d5e-8f90-000000000001"), Roles.Sales);

    public static StaffMember Lou { get; } = new("lou", "Lou", Guid.Parse("a1d6e3f0-1b2c-4d5e-8f90-000000000002"), Roles.Workshop);

    public static StaffMember Ana { get; } = new("ana", "Ana", Guid.Parse("a1d6e3f0-1b2c-4d5e-8f90-000000000003"), Roles.Analyst);

    public static StaffMember Pat { get; } = new("pat", "Pat", Guid.Parse("a1d6e3f0-1b2c-4d5e-8f90-000000000004"), Roles.PrivacyOfficer);

    public static IReadOnlyList<StaffMember> All { get; } = [Sam, Lou, Ana, Pat];

    public static StaffMember? Find(string? key) => All.FirstOrDefault(m => m.Key == key);
}
