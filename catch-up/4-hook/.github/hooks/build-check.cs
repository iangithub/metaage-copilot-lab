// Step 12 手動加上 --manual 只建置 Web。Coder 交付時必須通過建置與測試。
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;

const int MaxRetries = 2;
const string LogFile = ".github/hooks/build-check.log";
Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);
var manual = args is ["--manual"];
var input = !manual && Console.IsInputRedirected ? Console.In.ReadToEnd() : "";
var info = string.IsNullOrWhiteSpace(input) ? null : JsonNode.Parse(input);
var id = manual ? "manual" : (info?["agent_id"] ?? info?["agentId"]
    ?? info?["session_id"] ?? info?["sessionId"])?.ToString() ?? "unknown";

var stage = "BUILD FAILED";
try
{
    if (!Run("build", "Web", "--nologo", "-v:q")) return;
    if (manual)
    {
        Log("Web 建置成功，手動檢查完成");
        return;
    }

    if (!Directory.Exists("Tests") || !Directory.EnumerateFiles("Tests", "*.csproj").Any())
    {
        Fail("找不到 Tests 測試專案，請建立專案並補齊自動化測試。");
        return;
    }
    if (!Run("build", "Tests", "--nologo", "-v:q")) return;

    stage = "TEST FAILED";
    // 每次使用獨立的報告目錄，避免讀到上次的結果。
    var results = Directory.CreateTempSubdirectory("coder-tests-");
    try
    {
        if (!Run("test", "Tests", "--no-build", "--results-directory", results.FullName,
            "--logger", "trx;LogFilePrefix=checks")) return;

        var reports = results.GetFiles("*.trx");
        if (reports.Length == 0) { Fail("沒有產生測試報告，請確認測試能執行。"); return; }
        var count = 0;
        foreach (var report in reports)
        {
            var root = XDocument.Load(report.FullName).Root!;
            var ns = root.Name.Namespace;
            var counters = root.Element(ns + "ResultSummary")?.Element(ns + "Counters");
            int total = (int?)counters?.Attribute("total") ?? 0;
            int passed = (int?)counters?.Attribute("passed") ?? 0;
            if (total == 0 || passed != total)
            {
                Fail($"測試通過 {passed}/{total}。至少要有一項測試，且不得失敗或略過。");
                return;
            }
            count += passed;
        }
        Log($"建置成功，測試 {count}/{count} 通過，放行");
        Console.WriteLine("{}");
    }
    finally
    {
        try { results.Delete(recursive: true); }
        catch (IOException) { Console.Error.WriteLine("無法清理暫存測試報告。"); }
        catch (UnauthorizedAccessException) { Console.Error.WriteLine("無法清理暫存測試報告。"); }
    }
}
catch (Exception ex) { Fail(ex.Message); }

bool Run(params string[] arguments)
{
    var start = new ProcessStartInfo("dotnet", arguments)
    {
        RedirectStandardOutput = true, RedirectStandardError = true
    };
    start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    if (process.ExitCode == 0) return true;
    var detail = (output.Result + "\n" + error.Result).Trim();
    Fail($"dotnet {arguments[0]} {arguments[1]} 失敗\n{detail[..Math.Min(detail.Length, 2000)]}");
    return false;
}

void Fail(string detail)
{
    if (manual)
    {
        Log($"建置失敗：{detail}");
        Environment.ExitCode = 1;
        return;
    }

    var retries = File.Exists(LogFile) ? File.ReadLines(LogFile).Reverse()
        .Where(line => line.EndsWith($" | {id}", StringComparison.Ordinal))
        .TakeWhile(line => line.Contains("退回 Coder")).Count() : 0;
    if (retries >= MaxRetries)
    {
        Log($"{stage}，停止重試：{detail.Split('\n')[0]}");
        Console.WriteLine(new JsonObject { ["modifiedResponse"] = $"{stage}\n{detail}" }.ToJsonString());
        return;
    }

    Log($"{stage}，退回 Coder：{detail.Split('\n')[0]}");
    Console.WriteLine(new JsonObject
    {
        ["decision"] = "block",
        ["reason"] = $"請修正下列問題後再交付，不得停用或略過測試。\n{detail}"
    }.ToJsonString());
}

void Log(string message)
{
    var line = $"{DateTime.Now:HH:mm:ss} {message} | {id}";
    File.AppendAllText(LogFile, line + "\n");
    Console.Error.WriteLine(line);
}
