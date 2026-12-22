using BingWallpaperWPF.ViewModels;

namespace BingWallpaperWPF.Tests;

public class MainViewModelTests
{
    [Fact]
    public void Constructor_UsesDefaultResolutionAndRepairsAutoStartPathWhenEnabled()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        t.Api.DefaultResolution = "UHD";
        t.AutoStart.Enabled = true;

        var vm = new MainViewModel(t.Services);

        Assert.Equal("UHD", vm.SelectedResolution);
        Assert.True(vm.IsAutoStartEnabled);
        Assert.Equal(1, t.AutoStart.RepairCalls);
    }

    [Fact]
    public async Task RunAutoStartAsync_UsesExtendedRetriesSetsWallpaperAndCloses()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        t.Api.Wallpapers = new() { TestServices.CreateWallpaper("20261222", "A") };
        var vm = new MainViewModel(t.Services);
        bool closed = false;
        vm.RequestClose += (_, _) => closed = true;

        await vm.RunAutoStartAsync();

        Assert.True(closed);
        Assert.True(t.Api.FetchCalls[0].Retries > 3);
        Assert.True(t.Api.DownloadCalls[0].Retries > 3);
        var setPath = Assert.Single(t.Wallpaper.SetCalls);
        Assert.EndsWith("20261222_A_1920x1080_zh-CN.jpg", setPath);
    }

    [Fact]
    public async Task RunAutoStartAsync_ClosesEvenWhenBingReturnsNothing()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        var vm = new MainViewModel(t.Services);
        bool closed = false;
        vm.RequestClose += (_, _) => closed = true;

        await vm.RunAutoStartAsync();

        Assert.True(closed);
        Assert.Empty(t.Wallpaper.SetCalls);
        Assert.StartsWith("自动模式更新失败", vm.StatusText);
    }

    [Fact]
    public async Task Fetch_DownloadsAndEnablesCommands()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        t.Api.Wallpapers = new() { TestServices.CreateWallpaper("20261222", "A") };
        var vm = new MainViewModel(t.Services) { SelectedLocale = "en-US" };

        await vm.FetchCommand.ExecuteAsync(null);

        Assert.True(vm.HasDownloadedImage);
        Assert.True(vm.IsIdle);
        Assert.True(vm.SetWallpaperCommand.CanExecute(null));
        Assert.Contains("2026-12-22", vm.InfoText);
        Assert.EndsWith("_en-US.jpg", t.Api.DownloadCalls[0].DestPath);
        Assert.Empty(t.Wallpaper.SetCalls);
    }

    [Fact]
    public void ValidateCurrentImage_ClearsStateWhenFileDeleted()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        string today = DateTime.Now.ToString("yyyyMMdd");
        string file = Path.Combine(temp.Path, $"{today}_今日_1920x1080_zh-CN.jpg");
        File.WriteAllBytes(file, new byte[] { 1 });
        var vm = new MainViewModel(t.Services);
        vm.LoadTodayWallpaperIfExists();
        Assert.True(vm.HasDownloadedImage);

        File.Delete(file);
        vm.ValidateCurrentImage();

        Assert.False(vm.HasDownloadedImage);
        Assert.Equal(string.Empty, vm.InfoText);
    }
}
