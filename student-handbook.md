# GitHub Copilot Multi Agent 工作坊：操作手冊

# A. 準備環境（活動前完成 Step 1 到 Step 5）

## Step 1　安裝 .NET 10 SDK

1. 到 [dotnet.microsoft.com](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) 下載 **.NET 10** 的 **SDK** 並安裝。不要選 Runtime，也不要選 .NET 11。
2. 開啟新的終端機，執行：

   ```
   dotnet --list-sdks
   ```

**完成**：清單裡有 `10.0` 開頭的版本。

## Step 2　安裝 Git

1. 到 [git-scm.com](https://git-scm.com/downloads) 下載並安裝。
2. 執行：

   ```
   git --version
   ```

**完成**：顯示版本號碼。

## Step 3　安裝 VS Code

1. 到 [code.visualstudio.com](https://code.visualstudio.com/) 下載並安裝。已經安裝的人，更新到最新版。
2. 選「說明 > 關於」。macOS 選「Code > 關於」。

**完成**：版本是 1.151 以上。

## Step 4　登入 GitHub Copilot

1. 在 VS Code 用 GitHub 帳號登入 Copilot。
2. 打開 Chat，輸入「你好」。

**完成**：Copilot 有回覆。

## Step 5　開啟並檢查專案

1. 在 VS Code 選「檔案 > 開啟資料夾」，打開下載的工作坊資料裡的 `coldchain-dashboard`。
2. 出現詢問時，選擇信任。
3. 如果 `Web` 裡沒有 `.env`，將同資料夾裡的 `.env.example` 複製成 `.env`，先保留範本值。
4. 選「終端機 > 新增終端機」。如果 `coldchain-dashboard` 還沒有自己的 Git 儲存庫，在這個資料夾逐行執行：

   ```
   git init
   git add .gitignore check-harness.cs global.json Web
   git commit -m "Start workshop"
   ```

5. 執行：

   ```
   dotnet run --file check-harness.cs
   ```

**完成**：檔案總管裡有 `Web` 資料夾、`.gitignore`、`check-harness.cs` 和 `global.json`。前三行都是「通過」，其他行顯示「略過」是正常的。

---

# B. 連接資料庫

## Step 6　填入連線資訊

1. 在檔案總管打開 `Web` 資料夾裡的 `.env`。
2. 把 `伺服器`、`帳號`、`密碼` 換成講師發放的值，其他內容不變，存檔。不要把密碼貼到 Chat。
3. 在終端機執行：

   ```
   dotnet run --file check-harness.cs
   ```

**完成**：「Web/.env 的連線資訊」是「通過」。

## Step 7　請 Copilot 連接資料庫

1. 打開 Chat，按 `+` 建立新對話。
2. **Session Target** 選 **Copilot**。出現資料夾選項時，選 `coldchain-dashboard`。
3. 模型選單有 **Optimize for** 時，選 **Efficiency**。
4. 貼上：

   ```
   請在現有的 Web 資料夾建立 .NET 10 網站專案，並連接 PostgreSQL。這次只做連線檢查，網站畫面之後再做。

   - 連線字串在 Web/.env 的 ConnectionStrings__ColdChain。不要讀取、顯示、修改或刪除這個檔案。
   - dotnet run 不會自動載入 .env，請讓程式在啟動時載入。已有同名的環境變數時，以環境變數為準。
   - 資料表是 freezer_readings，有哪些欄位請自己查。

   完成條件：在專案根目錄執行 dotnet run --project Web -- check-db，會印出總筆數和前 3 筆資料。請實際執行確認，連續失敗 2 次就停下來告訴我原因。
   ```

5. Copilot 要求執行指令或修改檔案時，看過內容後按 **Allow Once**。
6. Copilot 停止後，在終端機執行：

   ```
   dotnet run --project Web -- check-db
   ```

**完成**：顯示 1007 筆。

## Step 8　請 subagent 審查程式碼

在同一個對話貼上：

```
請用 subagent review 我的 code
```

**完成**：Chat 顯示審查結果。先不要修改程式。

---

# C. 建立 agent 和 skill

## Step 9　建立 Spec

1. 在 Chat 按 `+` 建立新對話。
2. 貼上整段：

~~~~
請建立一個 custom agent 和它的 skill，只建立檔案。

Agent：.github/agents/spec.agent.md，名稱 Spec
- 角色是需求分析師，負責和使用者討論需求，只寫 docs/spec.md，不寫程式，不讀取 Web/.env
- tools: ['read', 'search', 'edit']
- skills: ['spec-writing']，工作前先讀這個 skill 的檔案
- 規格完成後，請使用者確認

Skill：.github/skills/spec-writing/SKILL.md，內容照抄：

---
name: spec-writing
description: 把需求討論寫成可以實作與驗收的規格。當使用者要討論需求或撰寫 docs/spec.md 時使用。
---
# 撰寫規格

1. 先了解專案現有的程式和資料，再提問。
2. 一次問完會影響結果的問題，最多 3 題，附上你的建議，等使用者回答。
3. 寫成一頁以內的 `docs/spec.md`：目標、規則、編號的驗收條件、不做的事。
4. 只寫使用者要的功能。每一條規則都要能驗收。
5. 網站用 `dotnet run --project Web` 啟動，測試用 `dotnet test Tests` 執行。
~~~~

3. 在終端機執行：

   ```
   dotnet run --file check-harness.cs
   ```

**完成**：Spec 的三項都是「通過」。

## Step 10　建立 Coder

1. 在同一個對話貼上整段：

~~~~
請再建立一個 custom agent 和它的 skill，只建立檔案。

Agent：.github/agents/coder.agent.md，名稱 Coder
- 角色是實作工程師，依規格寫程式，或依審查結果只修正被指出的問題
- 不修改規格和 .github/，不讀取 Web/.env，也不讀 review-checklist
- tools: ['read', 'search', 'edit', 'execute']
- skills: ['spec-coding']，工作前先讀這個 skill 的檔案

Skill：.github/skills/spec-coding/SKILL.md，內容照抄：

---
name: spec-coding
description: 依照規格實作、測試與回報。當需要依 docs/spec.md 寫程式，或依審查結果修正程式時使用。
---
# 依照規格實作

1. 網站寫在 `Web` 專案，沿用現有的資料庫連線程式，不新增套件。
2. 用最少的程式完成規格，不加規格以外的功能。
3. 測試寫在 `Tests` 專案，使用 xUnit，每一條規則都有測試。測試使用假資料，不連線到資料庫。
4. `dotnet test Tests` 通過才算完成。不要啟動伺服器，由使用者啟動。
5. 完成後執行 `git add -A`，不要 commit。
6. 用 10 行以內回報：改了哪些檔案、測試結果、每個問題怎麼修正。
~~~~

2. 在終端機執行：

   ```
   dotnet run --file check-harness.cs
   ```

**完成**：Coder 的三項都是「通過」。

## Step 11　建立 Hook

1. 在檔案總管按「新增檔案」，檔名輸入 `.github/hooks/build-check.cs`。
2. 貼上並存檔：

~~~~csharp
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
~~~~

3. 打開 `.github/agents/coder.agent.md`，在第二個 `---` 的上一行貼上並存檔：

~~~~yaml
hooks:
  Stop:
    - type: command
      command: dotnet run --file .github/hooks/build-check.cs
      timeoutSec: 180
~~~~

4. 在終端機逐行執行：

   ```
   dotnet run --file .github/hooks/build-check.cs
   dotnet run --file check-harness.cs
   ```

**完成**：第一個指令顯示「建置成功，放行」，第二個指令的「Coder 的 hook」是「通過」。

## Step 12　建立 Reviewer

1. 在同一個對話貼上整段：

~~~~
請再建立一個 custom agent 和它的 skill，只建立檔案。

Agent：.github/agents/reviewer.agent.md，名稱 Reviewer
- 角色是獨立的程式碼審查者，自己讀檔案求證，不相信作者的說明，不讀取 Web/.env
- tools: ['read', 'search']
- skills: ['review-checklist']，工作前先讀這個 skill 的檔案

Skill：.github/skills/review-checklist/SKILL.md，內容照抄：

---
name: review-checklist
description: 程式碼審查的檢查清單與固定回覆格式。當需要審查程式碼是否符合規格時使用。
---
# 審查清單

1. 每一條驗收條件都有做到。
2. 每一條規則都有測試，包含剛好在邊界的情況。
3. 沒有資料或發生錯誤時，畫面有清楚的說明。
4. 來自資料庫的文字不會被當成 HTML 執行。

第一行只寫 `VERDICT: PASS` 或 `VERDICT: FAIL`。不符合任何一項就是 FAIL，並列出檔案與行號、問題、修正方式。
~~~~

2. 在終端機執行：

   ```
   dotnet run --file check-harness.cs
   ```

**完成**：Reviewer 的三項都是「通過」。

## Step 13　把 agent 包成工作流

1. 在同一個對話貼上整段：

~~~~
請把這三個 agent 包成一個工作流，只建立和修改檔案。

Skill：.github/skills/dev-workflow/SKILL.md，內容照抄：

---
name: dev-workflow
description: 依照 docs/spec.md 派工給 Coder、Reviewer 和 security-review 的開發流程。當使用者說「開工」或要求執行第 2 輪時使用。
---
# 開發工作流

你負責派工，不寫程式，也不自己審查。依序呼叫 subagent，一次一個：

第 1 輪
1. Coder：依照 `docs/spec.md` 實作。
2. Reviewer：審查 Coder 的成果。
3. Copilot 內建的 `security-review`：審查目前的 Git 變更。

第 2 輪，有問題或使用者要求才執行
4. Coder：一次修正所有問題。
5. Reviewer：複查，包含安全性問題。

Coder 的回覆以 `BUILD FAILED` 開頭時，停止流程並回報錯誤，不呼叫 Reviewer。
有問題就直接進第 2 輪，不要問使用者要修哪些。第 2 輪結束就停止，還有問題就列出來。
Subagent 看不到這個對話，要把它需要的資訊交代清楚。
無法呼叫 `security-review` 時，回報「安全性審查未執行」，不要自己代替。
每完成一步，告訴使用者誰做了什麼、抓到什麼問題、怎麼修正。

再修改 .github/agents/spec.agent.md：
- tools 加上 'agent'，skills 加上 'dev-workflow'
- 規格完成後，告訴使用者可以說「開工」
- 使用者說「開工」之前，不呼叫其他 agent
- 使用者說「開工」之後，讀 dev-workflow 的檔案，照著派工
~~~~

2. 在終端機執行：

   ```
   dotnet run --file check-harness.cs
   ```

**完成**：最後一行是「全部通過」，而且沒有「略過」。

## Step 14　保存到 Git

在終端機逐行執行：

```
git add -A
git commit -m "harness"
```

**完成**：執行 `git status`，顯示 `nothing to commit, working tree clean`。

---

# D. 用工作流開發網站

## Step 15　和 Spec 討論需求

1. 在 Chat 按 `+` 建立新對話。
2. Agent 選單選 **Spec**。
3. 貼上：

   ```
   我要做一個冷凍櫃溫度看板，資料來自專案已經連上的資料庫。
   店長要能看每間門市的溫度折線圖，也要有一份異常清單。一個頁面就好。
   ```

4. 用以下資訊回答 Spec 的問題：
   - 冷凍櫃正常溫度約 -20 度。
   - S05 高雄店每天凌晨除霜，會有單獨一筆升到約 -13 度。
   - S02 板橋店曾經斷線一小時，斷線前後的溫度都偏高。

**完成**：專案裡出現 `docs/spec.md`。

## Step 16　確認規格

1. 打開 `docs/spec.md`。
2. 確認異常規則和你的回答一致。
3. 確認驗收條件有編號。
4. 內容有錯時，在 Chat 告訴 Spec 要改哪裡。

**完成**：規格內容正確，而且還沒有開始寫網站。

## Step 17　開工

1. 點輸入框的權限選單，選 **Assisted permissions**。沒有這個選項就跳過。
2. 在同一個對話輸入：

   ```
   開工
   ```

**完成**：Chat 出現 Coder 開始工作的項目。

## Step 18　查看每個 agent 的工作

1. 點開 **Coder**，查看它寫了哪些檔案。
2. 打開 `.github/hooks/build-check.log`，查看 Coder 每次交付時的建置結果。
3. 點開 **Reviewer** 和 **security-review**，查看它們找到的問題。
4. 出現第 2 輪時，點開第二次的 **Coder** 和 **Reviewer**，查看修正和複查結果。

![alt text](image.png)


![alt text](image-1.png)

**完成**：Spec 顯示最後的總結。

## Step 19　開啟網站

1. 在終端機執行：

   ```
   dotnet test Tests
   ```

2. 測試通過後執行：

   ```
   dotnet run --project Web
   ```

3. 用瀏覽器打開終端機 `Now listening on` 後面的網址。

**完成**：網頁顯示門市溫度折線圖和異常清單，S03 台中店在 12/3 有溫度高峰。

## Step 20　驗收

1. 拿 `docs/spec.md` 的驗收條件，逐條對照網站。
2. 有不符合的項目時，先在執行網站的終端機按 `Ctrl + C` 停止網站。
3. 在 Spec 的對話貼上，並填入編號和你看到的狀況：

   ```
   驗收條件第 N 條不符合，我看到的是：
   請執行第 2 輪。
   ```

4. 修正後，重新執行：

   ```
   dotnet run --project Web
   ```

**完成**：每一條驗收條件都符合。

## Step 21　測試工作流會不會修正問題

Step 18 已經出現第 2 輪的人，跳過這一步。

1. 在執行網站的終端機按 `Ctrl + C` 停止網站。
2. 按 `Ctrl + Shift + F`（macOS 按 `Cmd + Shift + F`），搜尋規格裡的溫度門檻，例如 `-15`。
3. 在 `Web` 資料夾的程式裡把它改成 `-10`，存檔。不要修改測試和 `docs/spec.md`。
4. 在 Spec 的對話貼上：

   ```
   程式剛才有修改，規格沒有變。請 Reviewer 審查，有問題就執行第 2 輪，這次不用安全性審查。
   ```

**完成**：Reviewer 回報 `FAIL`，Coder 把門檻改回來，Reviewer 複查後回報 `PASS`。

---
