// 檢查 agent、skill 與 Git 設定。用法：dotnet run --file check-harness.cs
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

Console.OutputEncoding = Encoding.UTF8;
const string envFile = "Web/.env";
var failed = 0;

Report(Git("rev-parse", "HEAD") is not null, "Git 已建立第一個 commit", "請參考手冊 Step 5，確認已開啟 coldchain-dashboard 資料夾，並完成 Git 初始化和第一次 commit。");
Report(Git("check-ignore", envFile) == envFile, "Web/.env 不會進入 Git", "請參考手冊 Step 5，確認專案根目錄的 .gitignore 有單獨一行 .env。");
Report(string.IsNullOrEmpty(Git("ls-files", envFile)), "Web/.env 沒有被 Git 追蹤", "請在手冊 Step 5 開啟的專案根目錄執行 git rm --cached Web/.env，停止追蹤並保留本機檔案。");
CheckEnv();

var hasWorkflow = File.Exists(".github/skills/dev-workflow/SKILL.md");
CheckAgent("Spec", 10, hasWorkflow ? ["read", "search", "edit", "agent"] : ["read", "search", "edit"],
    hasWorkflow ? ["spec-writing", "dev-workflow"] : ["spec-writing"]);
CheckAgent("Coder", 11, ["read", "search", "edit", "execute"], ["spec-coding"]);
CheckHook();
CheckAgent("Reviewer", 13, ["read", "search"], ["review-checklist"]);
if (!hasWorkflow) Console.WriteLine("略過  工作流 dev-workflow 還沒建立（手冊 Step 14）");

Console.WriteLine(failed > 0 ? $"\n有 {failed} 項需要處理" : "\n全部通過");
return failed > 0 ? 1 : 0;

void CheckAgent(string name, int step, string[] tools, string[] skills)
{
    var file = $".github/agents/{name.ToLowerInvariant()}.agent.md";
    if (!File.Exists(file)) { Console.WriteLine($"略過  {file} 還沒建立（手冊 Step {step}）"); return; }
    var fix = $"請對照手冊 Step {step}，核對 {file} 的檔頭設定。";
    var header = Header(file);
    Report(Value(header, "name") == name && Value(header, "description") != "", $"{name} 的名稱與描述", fix);
    var actual = Items(header, "tools");
    Report(actual.ToHashSet().SetEquals(tools), $"{name} 的工具：{string.Join("、", tools)}",
        $"目前是「{(actual.Length > 0 ? string.Join("、", actual) : "沒有設定")}」。{fix}");
    foreach (var skill in skills)
    {
        var skillFile = $".github/skills/{skill}/SKILL.md";
        var skillHeader = File.Exists(skillFile) ? Header(skillFile) : "";
        var skillStep = skill == "dev-workflow" ? 14 : step;
        Report(Items(header, "skills").Contains(skill) && Value(skillHeader, "name") == skill && Value(skillHeader, "description") != "",
            $"{name} 的 skill：{skill}", $"請對照手冊 Step {skillStep}，確認 {skillFile} 存在、name 與資料夾同名，且已填寫 description。再核對 Step {step} 的 {file} 是否在 skills 列出 {skill}。");
    }
}

// 只檢查格式，不顯示內容
void CheckEnv()
{
    const string key = "ConnectionStrings__ColdChain=";
    var lines = File.Exists(envFile) ? File.ReadAllLines(envFile).Where(l => l.Trim() != "").ToArray() : [];
    if (lines.Length == 1 && lines[0].Contains("Host=伺服器;") && lines[0].Contains("Username=帳號;") && lines[0].Contains("Password=密碼;"))
    {
        Console.WriteLine("略過  Web/.env 還沒填入連線資訊（手冊 Step 6）");
        return;
    }
    string[] problems = lines.Length != 1 || !lines[0].StartsWith(key)
        ? [$"要剛好一行，開頭是 {key}"]
        : [.. new[] { "Host", "Port", "Database", "Username", "Password", "SslMode" }.Where(name =>
        {
            var value = Regex.Match(lines[0][key.Length..], $@"(?:^|;){name}=([^;]*)(?:;|$)").Groups[1].Value;
            return value == "" || value != value.Trim() || value is "伺服器" or "帳號" or "密碼";
        }).Select(name => $"{name} 沒填好，或前後有空格")];
    Report(problems.Length == 0, "Web/.env 的連線資訊", $"{string.Join("；", problems)}。請對照手冊 Step 6，核對 Web/.env 的設定。");
}

void CheckHook()
{
    const string script = ".github/hooks/build-check.cs", agent = ".github/agents/coder.agent.md";
    if (!File.Exists(script)) { Console.WriteLine($"略過  {script} 還沒建立（手冊 Step 12）"); return; }
    Report(File.Exists(agent) && Regex.IsMatch(Header(agent), @"^hooks:\s*\n\s+Stop:[\s\S]*build-check\.cs", RegexOptions.Multiline),
        "Coder 的 hook：build-check.cs", $"請對照手冊 Step 11，確認 {agent} 的 hooks 位於兩行 --- 之間且縮排正確，再依 Step 12 核對 {script}。");
}

void Report(bool ok, string name, string howToFix)
{
    Console.WriteLine($"{(ok ? "通過" : "失敗")}  {name}");
    if (ok) return;
    failed++;
    Console.WriteLine($"      處理方式：{howToFix}");
}

static string? Git(params string[] arguments)
{
    try
    {
        var info = new ProcessStartInfo("git", arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : null;
    }
    catch (System.ComponentModel.Win32Exception) { return null; }
}

static string Header(string file) =>
    Regex.Match(File.ReadAllText(file).Replace("\r\n", "\n"), @"\A---\n(.*?)\n---", RegexOptions.Singleline).Groups[1].Value;

static string Value(string header, string key) =>
    Regex.Match(header, $@"^{key}:[ \t]*(.+)$", RegexOptions.Multiline).Groups[1].Value.Trim().Trim('\'', '"');

// 同時接受 ['a', 'b']、a, b 和多行清單
static string[] Items(string header, string key) =>
    [.. Regex.Split(Regex.Match(header, $@"^{key}:[ \t]*(.*(?:\n[ \t]*-.*)*)", RegexOptions.Multiline).Groups[1].Value, @"[\s,\[\]'""]+")
        .Where(item => item is not ("" or "-"))];
