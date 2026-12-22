using System.Threading;
using System.Threading.Tasks;
using BingWallpaperWPF.Models;

namespace BingWallpaperWPF.Services;

public interface IWallpaperDownloadService
{
    string GetFilePath(WallpaperInfo wallpaper, string resolution, string locale);

    Task<string> DownloadAsync(
        WallpaperInfo wallpaper,
        string resolution,
        string locale,
        CancellationToken ct = default,
        int retries = 3);
}
