using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BingWallpaperWPF.Models;
using BingWallpaperWPF.Services;

namespace BingWallpaperWPF.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private const int PageSize = 10;
    private const int OnlineHistoryCount = 8;

    private readonly AppServices _services;
    private readonly IDialogService _dialogService;
    private List<LocalWallpaper> _allWallpapers = new();
    private CancellationTokenSource? _runningCts;
    private bool _isInitialized;
    private string _onlineLocale = "zh-CN";

    [ObservableProperty]
    private ObservableCollection<LocalWallpaper> _wallpapers = new();

    [ObservableProperty]
    private ObservableCollection<OnlineWallpaperItem> _onlineWallpapers = new();

    [ObservableProperty]
    private bool _isEmpty = true;

    [ObservableProperty]
    private bool _isOnlineEmpty;

    [ObservableProperty]
    private bool _isOnlineMode = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshOnlineCommand))]
    [NotifyCanExecuteChangedFor(nameof(DownloadOnlineCommand))]
    [NotifyCanExecuteChangedFor(nameof(DownloadAllCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string _onlineStatusText = "正在加载在线历史...";

    [ObservableProperty]
    private string? _selectedResolution;

    [ObservableProperty]
    private string? _selectedLocale;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    private int _currentPage = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    private int _pageCount = 1;

    [ObservableProperty]
    private string _pageInfo = string.Empty;

    public ObservableCollection<string> Resolutions { get; } = new(BingApiService.ValidResolutions);
    public ObservableCollection<string> Locales { get; } = new(BingApiService.ValidLocales);

    public HistoryViewModel(AppServices services, string? initialResolution = null, string? initialLocale = null)
    {
        _services = services;
        _dialogService = services.DialogService;
        SelectedResolution = initialResolution ?? services.BingApiService.GetDefaultResolution();
        SelectedLocale = initialLocale ?? "zh-CN";
        LoadWallpapers();
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized)
            return;

        _isInitialized = true;
        await RefreshOnlineAsync();
    }

    partial void OnSelectedLocaleChanged(string? value)
    {
        if (_isInitialized && !IsBusy && !string.IsNullOrEmpty(value))
            _ = RefreshOnlineAsync();
    }

    partial void OnSelectedResolutionChanged(string? value)
    {
        UpdateOnlineDownloadStates();
    }

    [RelayCommand]
    private void ShowOnline()
    {
        IsOnlineMode = true;
    }

    [RelayCommand]
    private void ShowLocal()
    {
        IsOnlineMode = false;
    }

    [RelayCommand(CanExecute = nameof(CanRunOnlineOperation))]
    private async Task RefreshOnlineAsync()
    {
        await RunOnlineOperationAsync(LoadOnlineWallpapersAsync);
    }

    private bool CanRunOnlineOperation => !IsBusy;

    private async Task LoadOnlineWallpapersAsync(CancellationToken ct)
    {
        string locale = SelectedLocale ?? "zh-CN";
        OnlineStatusText = "正在从 Bing 加载最近 8 天壁纸...";
        var images = await _services.BingApiService.FetchWallpapersAsync(
            locale: locale, n: OnlineHistoryCount, ct: ct);
        var items = images
            .GroupBy(image => $"{image.StartDate}|{image.UrlBase}")
            .Select(group => new OnlineWallpaperItem(group.First()))
            .ToList();
        ct.ThrowIfCancellationRequested();

        _onlineLocale = locale;
        OnlineWallpapers = new ObservableCollection<OnlineWallpaperItem>(items);
        IsOnlineEmpty = items.Count == 0;
        OnlineStatusText = items.Count == 0
            ? "Bing 暂未返回在线历史壁纸"
            : $"已加载 {items.Count} 张在线壁纸，可选择单张或批量下载";
        UpdateOnlineDownloadStates();
    }

    [RelayCommand(CanExecute = nameof(CanDownloadOnline))]
    private async Task DownloadOnlineAsync(OnlineWallpaperItem? item)
    {
        if (item == null || item.IsDownloaded)
            return;

        string resolution = SelectedResolution ?? "1920x1080";
        string locale = _onlineLocale;
        await RunOnlineOperationAsync(async ct =>
        {
            item.IsDownloading = true;
            try
            {
                OnlineStatusText = $"正在下载 {item.Date} · {item.Title}（{resolution}）...";
                string path = await _services.DownloadService.DownloadAsync(
                    item.Info, resolution, locale, ct);
                MarkAsDownloaded(item, path);
                ReloadLocalWallpapers(resetPage: false);
                OnlineStatusText = $"已保存：{Path.GetFileName(path)}";
            }
            finally
            {
                item.IsDownloading = false;
            }
        });
    }

    private bool CanDownloadOnline(OnlineWallpaperItem? item) =>
        !IsBusy && item is { IsDownloaded: false };

    [RelayCommand(CanExecute = nameof(CanDownloadAll))]
    private async Task DownloadAllAsync()
    {
        string resolution = SelectedResolution ?? "1920x1080";
        string locale = _onlineLocale;
        await RunOnlineOperationAsync(async ct =>
        {
            var pending = OnlineWallpapers.Where(item => !item.IsDownloaded).ToList();
            int succeeded = 0;
            int failed = 0;

            for (int i = 0; i < pending.Count; i++)
            {
                var item = pending[i];
                item.IsDownloading = true;
                try
                {
                    ct.ThrowIfCancellationRequested();
                    OnlineStatusText = $"正在下载 {i + 1}/{pending.Count}：{item.Title}（{resolution}）...";
                    string path = await _services.DownloadService.DownloadAsync(
                        item.Info, resolution, locale, ct);
                    MarkAsDownloaded(item, path);
                    succeeded++;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    failed++;
                    Logger.Error($"批量下载历史壁纸失败: {item.Date} {item.Title}", ex);
                }
                finally
                {
                    item.IsDownloading = false;
                }
            }

            ReloadLocalWallpapers(resetPage: false);
            OnlineStatusText = failed == 0
                ? $"批量下载完成，共保存 {succeeded} 张壁纸"
                : $"批量下载结束：成功 {succeeded} 张，失败 {failed} 张";
            if (failed > 0)
                _dialogService.ShowError($"有 {failed} 张壁纸下载失败，请查看状态信息或稍后重试");
        });
    }

    private bool CanDownloadAll() =>
        !IsBusy && OnlineWallpapers.Any(item => !item.IsDownloaded);

    [RelayCommand]
    private void SetOnlineWallpaper(OnlineWallpaperItem? item)
    {
        if (item?.LocalFilePath != null && File.Exists(item.LocalFilePath))
            SetWallpaperFile(item.LocalFilePath);
    }

    [RelayCommand]
    private void OpenOnlineFile(OnlineWallpaperItem? item)
    {
        if (item?.LocalFilePath != null && File.Exists(item.LocalFilePath))
            OpenFile(item.LocalFilePath);
    }

    [RelayCommand]
    private void SetWallpaper(LocalWallpaper? item)
    {
        if (item != null)
            SetWallpaperFile(item.File.FullName);
    }

    private void SetWallpaperFile(string path)
    {
        if (_services.WallpaperService.SetDesktopWallpaper(path))
            _dialogService.ShowInfo("壁纸已设置为桌面背景");
        else
            _dialogService.ShowError("无法设置壁纸");
    }

    [RelayCommand]
    private void OpenFile(LocalWallpaper? item)
    {
        if (item != null)
            OpenFile(item.File.FullName);
    }

    private void OpenFile(string path)
    {
        try
        {
            _services.WallpaperService.OpenFile(path);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"打开失败: {ex.Message}");
        }
    }

    [RelayCommand]
    private void Delete(LocalWallpaper? item)
    {
        if (item == null)
            return;

        if (!_dialogService.ShowQuestion($"确定要删除这张壁纸吗？\n\n{item.File.Name}"))
            return;

        try
        {
            _services.DataService.DeleteWallpaper(item);
            _allWallpapers.Remove(item);
            ShowCurrentPage();
            UpdateOnlineDownloadStates();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"删除失败: {ex.Message}");
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void PreviousPage()
    {
        CurrentPage--;
        ShowCurrentPage();
    }

    private bool CanGoPrevious => CurrentPage > 1;

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void NextPage()
    {
        CurrentPage++;
        ShowCurrentPage();
    }

    private bool CanGoNext => CurrentPage < PageCount;

    public void LoadWallpapers()
    {
        ReloadLocalWallpapers(resetPage: true);
    }

    private void ReloadLocalWallpapers(bool resetPage)
    {
        _allWallpapers = _services.DataService.GetLocalWallpapers();
        if (resetPage)
            CurrentPage = 1;
        ShowCurrentPage();
        Logger.Info($"HistoryViewModel 加载历史记录: 数量={_allWallpapers.Count}, IsEmpty={IsEmpty}");
    }

    private void ShowCurrentPage()
    {
        PageCount = Math.Max(1, (_allWallpapers.Count + PageSize - 1) / PageSize);
        CurrentPage = Math.Clamp(CurrentPage, 1, PageCount);
        Wallpapers = new ObservableCollection<LocalWallpaper>(
            _allWallpapers.Skip((CurrentPage - 1) * PageSize).Take(PageSize));
        IsEmpty = _allWallpapers.Count == 0;
        PageInfo = $"第 {CurrentPage} / {PageCount} 页  ·  共 {_allWallpapers.Count} 张";
    }

    private void MarkAsDownloaded(OnlineWallpaperItem item, string path)
    {
        item.LocalFilePath = path;
        item.IsDownloaded = true;
        DownloadOnlineCommand.NotifyCanExecuteChanged();
        DownloadAllCommand.NotifyCanExecuteChanged();
    }

    private void UpdateOnlineDownloadStates()
    {
        string resolution = SelectedResolution ?? "1920x1080";
        foreach (var item in OnlineWallpapers)
        {
            string path = _services.DownloadService.GetFilePath(item.Info, resolution, _onlineLocale);
            item.LocalFilePath = path;
            item.IsDownloaded = File.Exists(path);
        }
        DownloadOnlineCommand.NotifyCanExecuteChanged();
        DownloadAllCommand.NotifyCanExecuteChanged();
    }

    private async Task RunOnlineOperationAsync(Func<CancellationToken, Task> operation)
    {
        if (IsBusy)
            return;

        var cts = new CancellationTokenSource();
        _runningCts = cts;
        IsBusy = true;
        try
        {
            await operation(cts.Token);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            OnlineStatusText = "操作已取消";
            Logger.Info("在线历史壁纸操作已取消");
        }
        catch (Exception ex)
        {
            OnlineStatusText = $"操作失败：{ex.Message}";
            Logger.Error("在线历史壁纸操作失败", ex);
            _dialogService.ShowError(ex.Message);
        }
        finally
        {
            if (ReferenceEquals(_runningCts, cts))
            {
                _runningCts = null;
                IsBusy = false;
            }
            cts.Dispose();
        }
    }

    public void Cleanup()
    {
        _runningCts?.Cancel();
    }
}
