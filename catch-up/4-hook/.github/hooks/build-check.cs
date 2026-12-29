// Coder 交付前自動執行：建置成功才放行，失敗就把錯誤交回 Coder 修正。
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

const int MaxRetries = 2;
const string LogFile = ".github/hooks/build-check.log";
Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);

// Copilot 從標準輸入傳入執行資訊；在終端機手動執行時沒有輸入，最多等 5 秒
var input = "";
if (Console.IsInputRedirected)
{
    var reading = Task.Run(Console.In.ReadToEnd);
    if (reading.Wait(5000)) input = reading.Result;
}
var info = string.IsNullOrWhiteSpace(input) ? null : JsonNode.Parse(input);
var id = (info?["agent_id"] ?? info?["session_id"])?.ToString() ?? "manual";

var projects = new[] { "Web", "Tests" }.Where(Directory.Exists).ToList();
var errors = projects.Count == 0 ? ["找不到 Web 專案"] : projects.SelectMany(Build).Distinct().Take(5).ToList();
if (errors.Count == 0)
{
    Log("建置成功，放行");
    Console.WriteLine("{}");
    return;
}

var failures = File.Exists(LogFile) ? File.ReadLines(LogFile).Count(l => l.Contains("退回") && l.EndsWith(id)) : 0;
var detail = string.Join("\n", errors);
if (id != "manual" && failures >= MaxRetries)
{
    Log($"建置仍然失敗，停止重試：{errors[0]}");
    Console.WriteLine(new JsonObject { ["modifiedResponse"] = $"BUILD FAILED\n{detail}" }.ToJsonString());
    return;
}

Log($"建置失敗，退回 Coder：{errors[0]}");
Console.WriteLine(new JsonObject
{
    ["decision"] = "block",
    ["reason"] = $"dotnet build 失敗。只修正下列建置錯誤，完成後再交付：\n{detail}"
}.ToJsonString());

void Log(string message)
{
    var line = $"{DateTime.Now:HH:mm:ss} {message} | {id}";
    File.AppendAllText(LogFile, line + "\n");
    Console.Error.WriteLine(line);
}

static IEnumerable<string> Build(string project)
{
    var start = new ProcessStartInfo("dotnet", ["build", project, "--nologo", "-v", "quiet", "-nodeReuse:false", "-p:UseSharedCompilation=false"])
    {
        RedirectStandardOutput = true,
        StandardOutputEncoding = Encoding.UTF8
    };
    start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode == 0) return [];

    var root = Directory.GetCurrentDirectory() + Path.DirectorySeparatorChar;
    var found = Regex.Matches(output, @"^.*\berror\b.*$", RegexOptions.Multiline)
        .Select(m => Regex.Replace(m.Value.Trim().Replace(root, ""), @"\s*\[[^\]]*\]$", "")).ToList();
    return found.Count > 0 ? found : [$"{project} 建置失敗，結束代碼 {process.ExitCode}"];
}
