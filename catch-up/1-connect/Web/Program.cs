Console.OutputEncoding = System.Text.Encoding.UTF8;
EnvFile.Load();
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ReadingsDb>();
var app = builder.Build();

// 連線檢查：dotnet run --project Web -- check-db
if (args.Contains("check-db"))
{
    try
    {
        var rows = await app.Services.GetRequiredService<ReadingsDb>().ListAsync();
        Console.WriteLine($"連線成功：{rows.Count} 筆，{rows.Select(r => r.StoreId).Distinct().Count()} 間門市");
        foreach (var row in rows.Take(3)) Console.WriteLine($"{row.StoreId} {row.StoreName} {row.RecordedAtUtc:yyyy-MM-dd HH:mm} {row.TemperatureC}");
        return 0;
    }
    catch (Exception error)
    {
        Console.Error.WriteLine($"連線失敗：{error.Message}");
        return 1;
    }
}

app.MapGet("/", () => "資料庫連線程式已完成，網站尚未開發。");
app.Run();
return 0;
