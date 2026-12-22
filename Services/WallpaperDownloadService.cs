using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using BingWallpaperWPF.Models;

namespace BingWallpaperWPF.Services;

public class WallpaperDownloadService : IWallpaperDownloadService
{
    private readonly IBingApiService _bingApiService;
    private readonly IDataService _dataService;

    public WallpaperDownloadService(IBingApiService bingApiService, IDataService dataService)
    {
        _bingApiService = bingApiService;
        _dataService = dataService;
    }

    public string GetFilePath(WallpaperInfo wallpaper, string resolution, string locale)
    {
        string safeTitle = BingApiService.SanitizeFileName(wallpaper.Title);
        string dateStr = !string.IsNullOrEmpty(wallpaper.StartDate)
            ? wallpaper.StartDate
            : DateTime.Now.ToString("yyyyMMdd");
        string fileName = $"{dateStr}_{safeTitle}_{resolution}_{locale}.jpg";
        return Path.Combine(_dataService.DataDirectory, fileName);
    }

    public async Task<string> DownloadAsync(
        WallpaperInfo wallpaper,
        string resolution,
        string locale,
        CancellationToken ct = default,
        int retries = 3)
    {
        string destPath = GetFilePath(wallpaper, resolution, locale);
        if (!File.Exists(destPath))
        {
            string baseUrl = BingApiService.BuildAbsoluteUrl(wallpaper.Url);
            string imageUrl = BingApiService.BuildImageUrl(baseUrl, resolution);
            await _bingApiService.DownloadImageAsync(imageUrl, destPath, retries, ct);
        }

        _dataService.SaveMetadata(wallpaper, destPath);
        ct.ThrowIfCancellationRequested();
        return destPath;
    }
}
