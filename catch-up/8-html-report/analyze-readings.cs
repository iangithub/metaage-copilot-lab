#:package Npgsql@10.0.4
#:property PublishAot=false
// 從 coldchain-dashboard 執行。只輸出門市摘要，不輸出連線資訊、備註或逐筆資料。
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Npgsql;

Console.OutputEncoding = new UTF8Encoding(false);
const double threshold = -15;
var hour = TimeSpan.FromHours(1);
var taiwan = TimeSpan.FromHours(8);
var sample = args is ["--sample"];
if (!sample && args.Length != 0) return Error("可用參數為 --sample，省略時查詢 PostgreSQL。");

try
{
    var rows = sample ? ReadSample() : await Query();
    var valid = rows.Where(r => !string.IsNullOrWhiteSpace(r.StoreId)
        && r.RecordedAtUtc.HasValue && r.TemperatureC is double value && double.IsFinite(value)).ToList();
    // 同店同時刻的重複讀數全部排除，避免重複計數或任意選擇衝突值。
    var clean = valid.GroupBy(r => (r.StoreId, r.RecordedAtUtc))
        .Where(g => g.Count() == 1).Select(g => g.First())
        .OrderBy(r => r.RecordedAtUtc).ToList();
    if (clean.Count == 0) return Error("沒有有效讀數，請檢查資料來源、空值及重複時間。");

    var stores = clean.GroupBy(r => r.StoreId).Select(group =>
    {
        int run = 0, longest = 0, high = 0, gaps = 0;
        DateTimeOffset? previous = null;
        var dailyPeak = new SortedDictionary<string, double>();
        foreach (var row in group)
        {
            var time = row.RecordedAtUtc!.Value.ToOffset(taiwan);
            var temp = row.TemperatureC!.Value;
            if (previous.HasValue && time - previous.Value > hour)
            {
                gaps++;
                run = 0;
            }
            if (temp > threshold) { high++; run++; }
            else run = 0;
            longest = Math.Max(longest, run);
            previous = time;
            var day = time.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (!dailyPeak.TryGetValue(day, out var peak) || temp > peak) dailyPeak[day] = temp;
        }
        return new
        {
            id = group.Key, name = group.Last().StoreName, readings = group.Count(),
            above = high, longestRun = longest, peakC = dailyPeak.Values.Max(), gaps, dailyPeak
        };
    }).OrderByDescending(s => s.longestRun).ThenByDescending(s => s.peakC)
      .ThenByDescending(s => s.above).ThenBy(s => s.id, StringComparer.Ordinal).ToList();

    var report = new
    {
        source = sample ? "sample-data.json" : "PostgreSQL/freezer_readings",
        from = clean.First().RecordedAtUtc!.Value.ToOffset(taiwan),
        to = clean.Last().RecordedAtUtc!.Value.ToOffset(taiwan),
        totalRows = rows.Count, validRows = clean.Count,
        invalidRows = rows.Count - valid.Count, duplicateRowsExcluded = valid.Count - clean.Count,
        thresholdC = threshold, gapOverMinutes = hour.TotalMinutes,
        top3 = stores.Where(s => s.above > 0).Take(3).Select(s => s.id), stores
    };
    Console.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.CjkUnifiedIdeographs)
    }));
    return 0;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
    or NpgsqlException or ArgumentException or InvalidOperationException or InvalidCastException or TimeoutException)
{
    return Error(sample ? "無法讀取範例資料，請確認 sample-data.json 的路徑及格式。"
        : "讀取失敗，請確認 Step 6 的設定、資料庫連線、查詢權限及欄位。請勿貼出連線字串。");
}

static List<Reading> ReadSample()
{
    var path = "docs/sample-data.json";
    if (!File.Exists(path)) path = "../catch-up/offline/docs/sample-data.json";
    return JsonSerializer.Deserialize<List<Reading>>(File.ReadAllText(path),
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }) ?? [];
}

static async Task<List<Reading>> Query()
{
    const string key = "ConnectionStrings__ColdChain";
    var connectionString = Environment.GetEnvironmentVariable(key);
    if (connectionString is null)
    {
        var entry = File.ReadLines("Web/.env").Select(line => line.Split('=', 2))
            .FirstOrDefault(pair => pair.Length == 2 && pair[0].Trim() == key);
        connectionString = entry?[1].Trim().Trim('"', '\'');
    }
    if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException();
    await using var db = new NpgsqlConnection(connectionString);
    await db.OpenAsync();
    await using var transaction = await db.BeginTransactionAsync();
    await using var readOnly = new NpgsqlCommand("SET TRANSACTION READ ONLY", db, transaction);
    await readOnly.ExecuteNonQueryAsync();
    await using var select = new NpgsqlCommand("""
        SELECT store_id, store_name, recorded_at_utc, temperature_c::double precision
        FROM freezer_readings
        """, db, transaction);
    await using var reader = await select.ExecuteReaderAsync();
    var rows = new List<Reading>();
    while (await reader.ReadAsync())
    {
        rows.Add(new Reading(
            reader.IsDBNull(0) ? null : reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetString(1),
            reader.IsDBNull(2) ? null : new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc)),
            reader.IsDBNull(3) ? null : reader.GetDouble(3)));
    }
    return rows;
}

static int Error(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}

record Reading(string? StoreId, string? StoreName, DateTimeOffset? RecordedAtUtc, double? TemperatureC);
