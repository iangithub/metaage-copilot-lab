# GitHub Copilot Multi Agent 工作坊｜活動前環境準備

請在活動前完成以下四個步驟，並逐項確認安裝與登入結果。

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

---

完成後，請開啟[完整操作手冊](./student-handbook.md)，接著完成 Step 5「開啟並檢查專案」。
