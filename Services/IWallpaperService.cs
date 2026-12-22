namespace BingWallpaperWPF.Services;

public interface IWallpaperService
{
    bool SetDesktopWallpaper(string imagePath);
    void OpenFile(string path);
}
