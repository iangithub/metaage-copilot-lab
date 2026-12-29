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
