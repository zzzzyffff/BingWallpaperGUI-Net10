using BingWallpaperWPF.Services;

namespace BingWallpaperWPF.Tests;

public class DataServiceTests
{
    [Fact]
    public void GetLocalWallpapers_ReadsMetadataAndParsesFileName()
    {
        using var temp = new TempDirectory();
        var data = new DataService(temp.Path);
        string image = Path.Combine(temp.Path, "20261220_标题_UHD_en-US.jpg");
        File.WriteAllBytes(image, new byte[] { 1 });
        data.SaveMetadata(TestServices.CreateWallpaper("20261220", "标题"), image);

        var wallpaper = Assert.Single(data.GetLocalWallpapers());

        Assert.Equal("标题", wallpaper.Title);
        Assert.Equal("© Test", wallpaper.Copyright);
        Assert.Equal("20261220", wallpaper.Date);
        Assert.Equal("UHD", wallpaper.Resolution);
        Assert.Equal("en-US", wallpaper.Locale);
    }

    [Fact]
    public void GetLocalWallpapers_SupportsLegacySuffixAndIgnoresNonImages()
    {
        using var temp = new TempDirectory();
        var data = new DataService(temp.Path);
        File.WriteAllBytes(Path.Combine(temp.Path, "20250101_旧版_1920x1080_zh-CN_2.jpg"), new byte[] { 1 });
        File.WriteAllBytes(Path.Combine(temp.Path, "thumb_20250101.jpg"), new byte[] { 1 });
        File.WriteAllText(Path.Combine(temp.Path, "notes.txt"), "x");

        var wallpaper = Assert.Single(data.GetLocalWallpapers());

        Assert.Equal("1920x1080", wallpaper.Resolution);
        Assert.Equal("zh-CN", wallpaper.Locale);
    }

    [Fact]
    public void GetLocalWallpapers_ReturnsEmptyWhenDirectoryMissing()
    {
        var data = new DataService(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        Assert.Empty(data.GetLocalWallpapers());
        Assert.Null(data.GetTodayWallpaper());
    }

    [Fact]
    public void GetTodayWallpaper_ReturnsOnlyTodaysFile()
    {
        using var temp = new TempDirectory();
        var data = new DataService(temp.Path);
        string today = DateTime.Now.ToString("yyyyMMdd");
        File.WriteAllBytes(Path.Combine(temp.Path, "20000101_旧_1920x1080_zh-CN.jpg"), new byte[] { 1 });
        File.WriteAllBytes(Path.Combine(temp.Path, $"{today}_今日_1920x1080_zh-CN.jpg"), new byte[] { 1 });

        var wallpaper = data.GetTodayWallpaper();

        Assert.NotNull(wallpaper);
        Assert.StartsWith(today, wallpaper!.File.Name);
    }

    [Fact]
    public void DeleteWallpaper_RemovesImageAndMetadata()
    {
        using var temp = new TempDirectory();
        var data = new DataService(temp.Path);
        string image = Path.Combine(temp.Path, "20261220_标题_1920x1080_zh-CN.jpg");
        File.WriteAllBytes(image, new byte[] { 1 });
        data.SaveMetadata(TestServices.CreateWallpaper("20261220", "标题"), image);
        var wallpaper = Assert.Single(data.GetLocalWallpapers());

        data.DeleteWallpaper(wallpaper);

        Assert.False(File.Exists(image));
        Assert.False(File.Exists(wallpaper.MetadataPath));
        Assert.Empty(data.GetLocalWallpapers());
    }
}
