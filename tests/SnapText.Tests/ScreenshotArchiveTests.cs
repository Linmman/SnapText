using System.Drawing;
using System.IO;
using SnapText.Core;

namespace SnapText.Tests;

/// <summary>截图存档：默认文件夹解析、命名、重名冲突与 PNG 落盘。</summary>
public class ScreenshotArchiveTests : IDisposable
{
    private readonly string _dir;

    public ScreenshotArchiveTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), $"snaptext-shot-{Guid.NewGuid():N}");
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void ResolveFolder_UsesDefaultWhenEmpty()
    {
        Assert.Equal(ScreenshotArchive.DefaultFolder, ScreenshotArchive.ResolveFolder(null));
        Assert.Equal(ScreenshotArchive.DefaultFolder, ScreenshotArchive.ResolveFolder(""));
        Assert.Equal(ScreenshotArchive.DefaultFolder, ScreenshotArchive.ResolveFolder("   "));
    }

    [Fact]
    public void DefaultFolder_IsUnderPicturesSnapTextScreenshots()
    {
        Assert.EndsWith(Path.Combine("SnapText", "Screenshots"), ScreenshotArchive.DefaultFolder);
    }

    [Fact]
    public void ResolveFolder_ExpandsEnvironmentVariablesAndTrimsQuotes()
    {
        var temp = Environment.GetEnvironmentVariable("TEMP")!;
        var expected = Path.Combine(temp, "shots");
        Assert.Equal(expected, ScreenshotArchive.ResolveFolder("  \"%TEMP%\\shots\"  "));
    }

    [Fact]
    public void BuildFilePath_UsesTimestampName()
    {
        var path = ScreenshotArchive.BuildFilePath(_dir, new DateTime(2026, 12, 17, 13, 55, 0));
        Assert.Equal(Path.Combine(_dir, "SnapText-20261217-135500.png"), path);
    }

    [Fact]
    public void BuildFilePath_AppendsCounterOnCollision()
    {
        Directory.CreateDirectory(_dir);
        var time = new DateTime(2026, 12, 17, 13, 55, 0);

        var first = ScreenshotArchive.BuildFilePath(_dir, time);
        File.WriteAllBytes(first, Array.Empty<byte>());
        var second = ScreenshotArchive.BuildFilePath(_dir, time);
        Assert.Equal(Path.Combine(_dir, "SnapText-20261217-135500-2.png"), second);

        File.WriteAllBytes(second, Array.Empty<byte>());
        var third = ScreenshotArchive.BuildFilePath(_dir, time);
        Assert.Equal(Path.Combine(_dir, "SnapText-20261217-135500-3.png"), third);
    }

    [Fact]
    public void Save_WritesPngAndCreatesFolder()
    {
        var time = new DateTime(2026, 12, 17, 13, 55, 0);
        using var bitmap = new Bitmap(8, 8);
        var path = ScreenshotArchive.Save(bitmap, _dir, time);

        Assert.True(File.Exists(path));
        var bytes = File.ReadAllBytes(path);
        Assert.True(bytes.Length > 8);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, bytes[..4]);   // PNG 魔数
    }
}
