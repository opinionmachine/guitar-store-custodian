# Fretwork Guitars

A very small guitar shop, built to try out [Custodian](https://www.nuget.org/packages/Custodian.Core), a set of
.NET packages that put GDPR rules into the data-access layer. You mark up your entities with what is personal, why
you hold it and for how long, and the library decides who gets to read it, encrypts what you asked it to, and
answers "forget me" with one call.

I wanted to see how much of that works on an ordinary app before believing it. So: eight guitars on the wall, an
orders table, four pretend members of staff, and the same orders grid for all of them. It is a static-rendered
Blazor Web App on .NET 11 with EF Core 11 and PostgreSQL 16.

## Run it

You need Docker and the .NET 11 SDK.

```bash
docker compose up -d --wait
cd GuitarStore
dotnet run
```

Then open http://localhost:5199. The first start creates the tables, lets Custodian install its own schema and
row-level-security policies, and seeds the shop. `docker compose down -v` resets everything.

## Who sees what

Sign in on `/signin`. There is no password; a cookie carries the three claims Custodian cares about: a stable id for
the person, the shop they work in and their role.

| Staff | Role | On the orders page |
| --- | --- | --- |
| Sam | Sales | Every order in full. Can place orders and find a customer by email. |
| Lou | Workshop | Refused, with the exception text: Lou's role has no business with orders. |
| Ana | Analyst | Every order, with the people masked (`K***`, `k***@example.com`) and the totals intact. |
| Pat | Privacy officer | Refused on the grid, but can forget a customer on `/forget`. |
| Nobody | | Refused: no actor, no data. |

The page runs the same EF Core query for all of them. Nothing in the query changes; what comes back does.

At the bottom of the orders page there is an "under the hood" section. It opens two connections that Custodian
knows nothing about: the app's own read-only credential, which sees zero rows because the row-level-security
policy wants a tenant on the session, and the Postgres superuser, which sees every row and finds bytes where the
email addresses and shipping addresses should be.

## Where to look

- [`Model/Order.cs`](GuitarStore/Model/Order.cs): the classification. Purpose, lawful basis, retention and what
  happens when it runs out, then one attribute per personal property. `[Encrypted]` and `[BlindIndex]` on the email.
- [`Model/Guitar.cs`](GuitarStore/Model/Guitar.cs): no attributes at all. Custodian leaves the table alone, and the
  inventory page works without anyone signed in.
- [`Privacy/StorePolicy.cs`](GuitarStore/Privacy/StorePolicy.cs): which role may work for which purpose, and
  whether reading outside it is refused or masked.
- [`Data/OrderDesk.cs`](GuitarStore/Data/OrderDesk.cs): the only thing application code has to do itself. Each
  method opens `processing.Begin(purpose)` and then runs plain EF Core. Forgetting a customer is `EraseAsync`.
- [`Program.cs`](GuitarStore/Program.cs) and [`Auth/StaffSignIn.cs`](GuitarStore/Auth/StaffSignIn.cs): cookie
  authentication, then `UseAuthentication`, `UseAuthorization`, `UseCustodianContext`, in that order.
- [`Data/DevelopmentDatabase.cs`](GuitarStore/Data/DevelopmentDatabase.cs): schema creation as the owner role and the
  seed. The seed is the one place the app sets the actor by hand, because there is no HTTP request at startup.
- [`db/init.sql`](db/init.sql): six database logins. Custodian wants one credential per database role and never
  connects as the owner for ordinary work.

## Forgetting someone

Sign in as Pat, go to `/forget`, type `kim@example.com`. You get a receipt: when, how many rows per entity, and a
tombstone hash. Then sign in as Sam again. Kim's order has gone from the grid: an erased person's rows no longer open
for anyone through Custodian. The superuser view underneath still shows the row, with its guitar and its total and
`NULL` where the name, email and address were, so the books still add up. The key that encrypted Kim's fields is gone
too, and a tombstone records the erasure; the rights service has a `ReplayErasuresAsync` for bringing a restored backup
back in line. If Kim comes back and buys another guitar, the shop registers a new person: the old subject stays erased.

Erasure follows the entity's expiry action. `Order` is declared `OnExpiry = ExpiryAction.Anonymise`, so the row stays
and the person goes. An entity declared `Delete` would lose the row.

## Things worth knowing

- The library is free for development and evaluation and warns on startup that it has no licence key. Production
  use is a paid licence.
- The DBA view shows customer names in clear. That is the classification doing what it was told: the name is personal
  data but not marked `[Encrypted]`, the email and address are.
- `appsettings.Development.json` holds the connection strings, passwords and all. They are the throwaway credentials
  of the container `docker compose` starts, bound to localhost. Real ones belong in user secrets or environment
  variables.
- Encryption keys land in `GuitarStore/.keys/`, which is ignored by git. That is the development key store; the
  packages have a hook for a proper key vault.
- I left out the retention worker, multiple tenants, assisted access, break-glass and the mapped `/gdpr` endpoints.
  The orders grid, two refusals, one masking and one erasure were enough to see the shape of the thing.

## Packages

- [Custodian.EntityFrameworkCore](https://www.nuget.org/packages/Custodian.EntityFrameworkCore)
- [Custodian.PostgreSql](https://www.nuget.org/packages/Custodian.PostgreSql)
- [Custodian.KeyStores.Local](https://www.nuget.org/packages/Custodian.KeyStores.Local)
- [Custodian.AspNetCore](https://www.nuget.org/packages/Custodian.AspNetCore)
- [Npgsql.EntityFrameworkCore.PostgreSQL](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL)

MIT licensed. Fretwork Guitars, its staff and its customers are made up.
