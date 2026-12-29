// 跟上包：把某一步的檔案複製到專案。用法：dotnet run --file ../catch-up/copy.cs 3-coder
using System.Runtime.CompilerServices;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
var here = Path.GetDirectoryName(SourcePath())!;
var name = args.FirstOrDefault() ?? "";
var source = Path.Combine(here, name);
if (!File.Exists("check-harness.cs"))
{
    Console.WriteLine("請在 coldchain-dashboard 資料夾執行");
    return 1;
}
if (name == "" || !Directory.Exists(source))
{
    var names = Directory.GetDirectories(here).Select(Path.GetFileName).Order();
    Console.WriteLine($"請指定資料夾：{string.Join("、", names)}");
    return 1;
}

// 連線程式整份換掉，只保留 .env
if (name == "1-connect" && Directory.Exists("Web"))
{
    foreach (var directory in Directory.GetDirectories("Web")) Directory.Delete(directory, true);
    foreach (var file in Directory.GetFiles("Web").Where(file => Path.GetFileName(file) != ".env")) File.Delete(file);
}
foreach (var file in Directory.GetFiles(source, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }))
{
    var target = Path.GetRelativePath(source, file);
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(target))!);
    File.Copy(file, target, true);
    Console.WriteLine($"已複製 {target}");
}
return 0;

static string SourcePath([CallerFilePath] string path = "") => path;
