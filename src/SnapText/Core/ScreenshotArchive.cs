using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace SnapText.Core;

/// <summary>
/// 截图存档：把整屏截图保存到预设文件夹（默认 图片\SnapText\Screenshots）。
/// 文件名为 SnapText-yyyyMMdd-HHmmss.png，同一秒重名时自动追加 -2、-3…
/// </summary>
internal static class ScreenshotArchive
{
    /// <summary>默认文件夹：图片\SnapText\Screenshots。</summary>
    public static string DefaultFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "SnapText", "Screenshots");

    /// <summary>解析设置里的文件夹：留空用默认；支持 %ENV% 环境变量；去掉首尾空白与引号。</summary>
    public static string ResolveFolder(string? configured)
    {
        var text = configured?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(text)) return DefaultFolder;
        return Environment.ExpandEnvironmentVariables(text);
    }

    /// <summary>生成不冲突的文件路径（纯命名逻辑，供单元测试）。</summary>
    public static string BuildFilePath(string folder, DateTime time)
    {
        var baseName = $"SnapText-{time:yyyyMMdd-HHmmss}";
        var path = Path.Combine(folder, baseName + ".png");
        if (!File.Exists(path)) return path;

        for (var i = 2; ; i++)
        {
            var candidate = Path.Combine(folder, $"{baseName}-{i}.png");
            if (!File.Exists(candidate)) return candidate;
        }
    }

    /// <summary>保存为 PNG（自动创建目录），返回实际写入的文件路径。</summary>
    public static string Save(Bitmap bitmap, string? configuredFolder, DateTime? now = null)
    {
        var folder = ResolveFolder(configuredFolder);
        Directory.CreateDirectory(folder);
        var path = BuildFilePath(folder, now ?? DateTime.Now);
        bitmap.Save(path, ImageFormat.Png);
        Log.Info("Screenshot saved: " + path);
        return path;
    }
}
