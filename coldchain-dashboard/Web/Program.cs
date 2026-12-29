using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Text.Json;
using Npgsql;

const string connectionKey = "ConnectionStrings__ColdChain";
string? connectionString;
try
{
    connectionString = Environment.GetEnvironmentVariable(connectionKey) ?? ReadDotEnv(connectionKey);
}
catch (FileNotFoundException)
{
    return Fail("未設定 ConnectionStrings__ColdChain，且找不到網站的 .env。");
}
catch (UnauthorizedAccessException)
{
    return Fail("網站程式沒有讀取 .env 的權限。");
}
catch (IOException)
{
    return Fail("網站程式無法載入 .env。");
}

if (string.IsNullOrWhiteSpace(connectionString))
    return Fail("ConnectionStrings__ColdChain 未設定或為空白。");

if (args is not ["check-db"])
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Configuration["ConnectionStrings:ColdChain"] = connectionString;
    await builder.Build().RunAsync();
    return 0;
}

Console.OutputEncoding = Encoding.UTF8;
try
{
    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    await using var command = new NpgsqlCommand("""
        SELECT
            (SELECT count(*) FROM freezer_readings),
            ARRAY(
                SELECT row_to_json(sample)::text
                FROM (SELECT * FROM freezer_readings LIMIT 3) AS sample
            ),
            ARRAY(
                SELECT attname::text
                FROM pg_catalog.pg_attribute
                WHERE attrelid = 'freezer_readings'::regclass
                  AND attnum > 0
                  AND NOT attisdropped
                ORDER BY attnum
            )
        """, connection);
    await using var reader = await command.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
        return Fail("PostgreSQL 未傳回檢查結果。");

    var count = reader.GetInt64(0);
    var samples = reader.GetFieldValue<string[]>(1);
    var columns = reader.GetFieldValue<string[]>(2);
    Console.WriteLine($"總筆數：{count}");
    Console.WriteLine($"欄位：{JsonSerializer.Serialize(columns)}");
    Console.WriteLine("前 3 筆資料：");
    foreach (var sample in samples)
        Console.WriteLine(sample);
    return 0;
}
catch (ArgumentException)
{
    return Fail("PostgreSQL 連線字串的格式或設定無效。");
}
catch (PostgresException ex)
{
    return Fail(ex.SqlState switch
    {
        "28P01" or "28000" => "PostgreSQL 拒絕驗證，請確認帳號、密碼和伺服器驗證規則。",
        "3D000" => "PostgreSQL 找不到連線字串指定的資料庫。",
        "42P01" => "PostgreSQL 在目前的搜尋路徑中找不到 freezer_readings。",
        "42501" => "PostgreSQL 帳號沒有查詢所需的權限。",
        _ => "PostgreSQL 拒絕連線或無法完成查詢，請檢查伺服器端日誌。"
    });
}
catch (NpgsqlException ex)
{
    return Fail(ex.InnerException switch
    {
        TimeoutException => "PostgreSQL 連線或查詢逾時。",
        AuthenticationException => "PostgreSQL 的 TLS 驗證失敗。",
        SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.NoData }
            => "無法解析 PostgreSQL 主機名稱。",
        SocketException { SocketErrorCode: SocketError.ConnectionRefused }
            => "PostgreSQL 主機拒絕 TCP 連線。",
        SocketException => "無法透過網路連線至 PostgreSQL。",
        _ => "無法完成 PostgreSQL 連線或查詢，請檢查網路與伺服器狀態。"
    });
}

static string? ReadDotEnv(string key)
{
    foreach (var line in File.ReadLines(".env"))
    {
        var separator = line.IndexOf('=');
        if (separator < 0 || !line.AsSpan(0, separator).Trim().SequenceEqual(key))
            continue;

        var value = line[(separator + 1)..].Trim();
        if (value.Length >= 2 && value[0] is '"' or '\'' && value[0] == value[^1])
            return value[1..^1];

        return value;
    }

    return null;
}

static int Fail(string message)
{
    Console.Error.WriteLine($"錯誤：{message}");
    return 1;
}
