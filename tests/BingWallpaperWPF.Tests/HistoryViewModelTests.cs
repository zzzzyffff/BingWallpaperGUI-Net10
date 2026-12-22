using BingWallpaperWPF.ViewModels;

namespace BingWallpaperWPF.Tests;

public class HistoryViewModelTests
{
    [Fact]
    public void Constructor_UsesSelectionPassedFromMainWindow()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);

        var vm = new HistoryViewModel(t.Services, "UHD", "ja-JP");

        Assert.Equal("UHD", vm.SelectedResolution);
        Assert.Equal("ja-JP", vm.SelectedLocale);
    }

    [Fact]
    public async Task InitializeAsync_LoadsOnlineItemsAndMarksDownloadedOnes()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        t.Api.Wallpapers = new() { TestServices.CreateWallpaper("20261222", "A"), TestServices.CreateWallpaper("20261221", "B") };
        File.WriteAllBytes(Path.Combine(temp.Path, "20261221_B_1920x1080_zh-CN.jpg"), new byte[] { 1 });

        var vm = new HistoryViewModel(t.Services, "1920x1080", "zh-CN");
        await vm.InitializeAsync();

        Assert.Equal(2, vm.OnlineWallpapers.Count);
        Assert.False(vm.OnlineWallpapers[0].IsDownloaded);
        Assert.True(vm.OnlineWallpapers[1].IsDownloaded);
        Assert.Equal(8, t.Api.FetchCalls[0].N);
    }

    [Fact]
    public async Task DownloadAll_UsesLocaleOfLoadedList_EvenIfSelectionChangedWhileLoading()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        t.Api.Wallpapers = new() { TestServices.CreateWallpaper("20261222", "A"), TestServices.CreateWallpaper("20261221", "B") };
        var gate = new TaskCompletionSource();
        t.Api.BeforeFetchReturns = () => gate.Task;

        var vm = new HistoryViewModel(t.Services, "1920x1080", "zh-CN");
        var init = vm.InitializeAsync();
        vm.SelectedLocale = "en-US";
        gate.SetResult();
        await init;

        t.Api.BeforeFetchReturns = null;
        await vm.DownloadAllCommand.ExecuteAsync(null);

        Assert.Equal(2, t.Api.DownloadCalls.Count);
        Assert.All(t.Api.DownloadCalls, call => Assert.EndsWith("_1920x1080_zh-CN.jpg", call.DestPath));
        Assert.All(vm.OnlineWallpapers, item => Assert.True(item.IsDownloaded));
        Assert.Equal(2, vm.Wallpapers.Count);
        Assert.Empty(t.Dialog.Errors);
    }

    [Fact]
    public async Task ChangingResolution_RecomputesDownloadedState()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        t.Api.Wallpapers = new() { TestServices.CreateWallpaper("20261222", "A") };
        File.WriteAllBytes(Path.Combine(temp.Path, "20261222_A_UHD_zh-CN.jpg"), new byte[] { 1 });

        var vm = new HistoryViewModel(t.Services, "1920x1080", "zh-CN");
        await vm.InitializeAsync();
        Assert.False(vm.OnlineWallpapers[0].IsDownloaded);

        vm.SelectedResolution = "UHD";

        Assert.True(vm.OnlineWallpapers[0].IsDownloaded);
    }

    [Fact]
    public async Task Delete_RemovesFileAndUpdatesOnlineState()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        t.Api.Wallpapers = new() { TestServices.CreateWallpaper("20261222", "A") };
        var vm = new HistoryViewModel(t.Services, "1920x1080", "zh-CN");
        await vm.InitializeAsync();
        await vm.DownloadOnlineCommand.ExecuteAsync(vm.OnlineWallpapers[0]);
        Assert.True(vm.OnlineWallpapers[0].IsDownloaded);

        vm.DeleteCommand.Execute(vm.Wallpapers[0]);

        Assert.True(vm.IsEmpty);
        Assert.False(vm.OnlineWallpapers[0].IsDownloaded);
    }

    [Fact]
    public void Paging_ShowsTenItemsPerPage()
    {
        using var temp = new TempDirectory();
        var t = new TestServices(temp.Path);
        for (int i = 1; i <= 23; i++)
            File.WriteAllBytes(Path.Combine(temp.Path, $"202612{i:00}_T{i}_1920x1080_zh-CN.jpg"), new byte[] { 1 });

        var vm = new HistoryViewModel(t.Services);

        Assert.Equal(3, vm.PageCount);
        Assert.Equal(10, vm.Wallpapers.Count);
        vm.NextPageCommand.Execute(null);
        vm.NextPageCommand.Execute(null);
        Assert.Equal(3, vm.CurrentPage);
        Assert.Equal(3, vm.Wallpapers.Count);
        Assert.False(vm.NextPageCommand.CanExecute(null));
    }
}
