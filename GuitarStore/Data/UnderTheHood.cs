using Npgsql;

namespace GuitarStore.Data;

public sealed record RawTable(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);

/// <summary>
/// Two looks at the orders table from outside Custodian, for the curious. Neither connection is used for anything else.
/// </summary>
public sealed class UnderTheHood(IConfiguration configuration)
{
    /// <summary>
    /// The personal columns as the DBA sees them. The <c>postgres</c> superuser bypasses row-level security, which even the
    /// table's owner cannot (Custodian installs its policies with <c>FORCE ROW LEVEL SECURITY</c>). The point is what
    /// is in the encrypted columns: bytes, and nothing to decrypt them with.
    /// </summary>
    public async Task<RawTable> RawOrdersAsync(CancellationToken cancellationToken)
    {
        await using var dba = new NpgsqlConnection(configuration.GetConnectionString("Dba"));
        await dba.OpenAsync(cancellationToken);
        await using var command = dba.CreateCommand();
        command.CommandText = """SELECT "Id", "CustomerName", "Email", "ShippingAddress" FROM orders ORDER BY "Id" """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
        var rows = new List<IReadOnlyList<string>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(Enumerable.Range(0, reader.FieldCount).Select(i => Render(reader.GetValue(i))).ToList());
        }

        return new RawTable(columns, rows);
    }

    /// <summary>
    /// How many orders a plain connection with the application's own read-only credential can see when Custodian has not set
    /// the session up: none, because the row-level-security policy wants a tenant on the session and there is none.
    /// </summary>
    public async Task<long> CountAsPlainReaderAsync(CancellationToken cancellationToken)
    {
        await using var plain = new NpgsqlConnection(configuration.GetConnectionString("Reader"));
        await plain.OpenAsync(cancellationToken);
        await using var command = plain.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM orders";
        return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private static string Render(object value) => value switch
    {
        DBNull => "NULL",
        byte[] bytes => $"{Convert.ToHexString(bytes)[..Math.Min(24, bytes.Length * 2)]}… ({bytes.Length} bytes)",
        _ => value.ToString() ?? "",
    };
}
