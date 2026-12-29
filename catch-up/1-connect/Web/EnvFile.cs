static class EnvFile
{
    /// <summary>載入 Web/.env。已經有同名的環境變數時，保留環境變數的值。</summary>
    public static void Load()
    {
        // 從專案根目錄或 Web 資料夾啟動都找得到
        var path = new[] { "Web/.env", ".env" }.FirstOrDefault(File.Exists);
        if (path is null) return;
        foreach (var line in File.ReadLines(path))
        {
            var split = line.IndexOf('=');
            if (split <= 0 || line.StartsWith('#')) continue;
            var name = line[..split].Trim();
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name)))
                Environment.SetEnvironmentVariable(name, line[(split + 1)..].Trim().Trim('"'));
        }
    }
}
