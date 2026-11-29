using System.Security.Claims;
using GuitarStore.Privacy;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace GuitarStore.Auth;

/// <summary>
/// A pretend sign-in: pick a staff member, get a cookie. Custodian does not care how the cookie came about; it reads three
/// claims from it on every request: who (a stable id, never a name), which shop (the tenant) and which role.
/// </summary>
public static class StaffSignIn
{
    public static ClaimsPrincipal PrincipalFor(StaffMember member) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, member.ActorId.ToString()),
                new Claim("tenant", Staff.StoreTenant.ToString()),
                new Claim(ClaimTypes.Role, member.Role),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme));

    /// <summary>The staff member behind a signed-in principal, or null when nobody is signed in.</summary>
    public static StaffMember? Current(ClaimsPrincipal? user)
    {
        var actor = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return actor is null ? null : Staff.All.FirstOrDefault(m => m.ActorId.ToString() == actor);
    }

    public static IEndpointRouteBuilder MapStaffSignIn(this IEndpointRouteBuilder app)
    {
        app.MapPost("/signin", async (HttpContext http, [FromForm] string staff) =>
        {
            if (Staff.Find(staff) is not { } member)
            {
                return Results.BadRequest("No such staff member.");
            }

            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, PrincipalFor(member));
            return Results.Redirect("/orders");
        }).DisableAntiforgery();

        app.MapPost("/signout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/");
        }).DisableAntiforgery();

        return app;
    }
}
