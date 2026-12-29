using Npgsql;

public record Reading(string StoreId, string StoreName, DateTime RecordedAtUtc, double TemperatureC, string? Note);

public class ReadingsDb(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("ColdChain")
        ?? throw new InvalidOperationException("Web/.env 缺少 ConnectionStrings__ColdChain");

    /// <summary>讀取全部讀數，依門市與時間排序。</summary>
    public async Task<List<Reading>> ListAsync()
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            SELECT store_id, store_name, recorded_at_utc, temperature_c, note
            FROM freezer_readings
            ORDER BY store_id, recorded_at_utc
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<Reading>();
        while (await reader.ReadAsync())
        {
            rows.Add(new Reading(reader.GetString(0), reader.GetString(1), reader.GetDateTime(2), reader.GetDouble(3),
                reader.IsDBNull(4) ? null : reader.GetString(4)));
        }
        return rows;
    }
}
