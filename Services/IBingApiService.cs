using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BingWallpaperWPF.Models;

namespace BingWallpaperWPF.Services;

public interface IBingApiService
{
    Task<List<WallpaperInfo>> FetchWallpapersAsync(
        string locale = "zh-CN", int n = 8, int idx = 0, int retries = 3, CancellationToken ct = default);

    Task DownloadImageAsync(string url, string destPath, int retries = 3, CancellationToken ct = default);

    string GetDefaultResolution();
}
