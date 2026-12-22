namespace BingWallpaperWPF.Tests;

public class WallpaperDownloadServiceTests
{
    [Fact]
    public void GetFilePath_UsesDateTitleResolutionAndLocale()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);

        string path = t.Download.GetFilePath(TestServices.CreateWallpaper("20260621", "一个郁郁葱葱的王国"), "1920x1080", "zh-CN");

        Assert.Equal(Path.Combine(temp.Path, "20260621_一个郁郁葱葱的王国_1920x1080_zh-CN.jpg"), path);
    }

    [Fact]
    public async Task DownloadAsync_DownloadsWithResolutionUrlAndSavesMetadata()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);

        string path = await t.Download.DownloadAsync(TestServices.CreateWallpaper("20261222", "海"), "UHD", "en-US", retries: 7);

        var call = Assert.Single(t.Api.DownloadCalls);
        Assert.Equal(path, call.DestPath);
        Assert.Equal(7, call.Retries);
        Assert.StartsWith("https://bing.com/", call.Url);
        Assert.Contains("_UHD.jpg", call.Url);
        Assert.DoesNotContain("1920x1080", call.Url);
        Assert.True(File.Exists(Path.Combine(temp.Path, ".metadata", Path.GetFileName(path) + ".json")));
    }

    [Fact]
    public async Task DownloadAsync_ReusesExistingFile()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        var wallpaper = TestServices.CreateWallpaper("20261222", "海");
        string existing = t.Download.GetFilePath(wallpaper, "1920x1080", "zh-CN");
        File.WriteAllBytes(existing, new byte[] { 9 });

        string path = await t.Download.DownloadAsync(wallpaper, "1920x1080", "zh-CN");

        Assert.Equal(existing, path);
        Assert.Empty(t.Api.DownloadCalls);
        Assert.Equal(new byte[] { 9 }, File.ReadAllBytes(path));
    }
}
