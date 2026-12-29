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
