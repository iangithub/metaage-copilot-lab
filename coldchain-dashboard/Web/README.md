# Cold Chain Web

需要 .NET 10 SDK。從儲存庫根目錄執行：

```powershell
dotnet run --project Web -- check-db
```

程式優先使用環境變數 `ConnectionStrings__ColdChain`；只有變數不存在時，
才從網站目錄的 `.env` 載入該設定。檢查只讀取 PostgreSQL 的
`freezer_readings`，印出總筆數、欄位名稱與最多三筆 JSON 資料。
目前未指定排序，樣本以資料庫傳回順序為準。失敗時會印出原因並傳回結束代碼 1。
