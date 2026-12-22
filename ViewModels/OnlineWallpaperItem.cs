using CommunityToolkit.Mvvm.ComponentModel;
using BingWallpaperWPF.Models;
using BingWallpaperWPF.Services;

namespace BingWallpaperWPF.ViewModels;

public partial class OnlineWallpaperItem : ObservableObject
{
    public OnlineWallpaperItem(WallpaperInfo info)
    {
        Info = info;
        ThumbnailUrl = !string.IsNullOrEmpty(info.UrlBase)
            ? $"{BingApiService.BuildAbsoluteUrl(info.UrlBase)}_640x360.jpg"
            : BingApiService.BuildImageUrl(BingApiService.BuildAbsoluteUrl(info.Url), "640x360");
    }

    public WallpaperInfo Info { get; }
    public string Title => Info.Title;
    public string Copyright => Info.Copyright;
    public string Date => Info.StartDate;
    public string ThumbnailUrl { get; }

    [ObservableProperty]
    private bool _isDownloaded;

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private string? _localFilePath;

    public string DownloadButtonText => IsDownloading
        ? "下载中..."
        : IsDownloaded ? "已下载" : "下载";

    partial void OnIsDownloadedChanged(bool value)
    {
        OnPropertyChanged(nameof(DownloadButtonText));
    }

    partial void OnIsDownloadingChanged(bool value)
    {
        OnPropertyChanged(nameof(DownloadButtonText));
    }
}
