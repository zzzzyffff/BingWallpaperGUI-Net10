using System.Collections.Generic;
using BingWallpaperWPF.Models;

namespace BingWallpaperWPF.Services;

public interface IDataService
{
    string DataDirectory { get; }
    void EnsureDirectories();
    List<LocalWallpaper> GetLocalWallpapers();
    LocalWallpaper? GetTodayWallpaper();
    void SaveMetadata(WallpaperInfo wallpaper, string imagePath);
    void DeleteWallpaper(LocalWallpaper wallpaper);
}
