using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace BingWallpaperWPF.Services;

public class WallpaperService : IWallpaperService
{
    private const int SPI_SETDESKWALLPAPER = 20;
    private const int SPIF_UPDATEINIFILE = 0x01;
    private const int SPIF_SENDCHANGE = 0x02;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, string pvParam, uint fWinIni);

    public bool SetDesktopWallpaper(string imagePath)
    {
        if (!File.Exists(imagePath))
        {
            Logger.Warning($"设置桌面壁纸失败，文件不存在: {imagePath}");
            return false;
        }

        try
        {
            if (SystemParametersInfoW(SPI_SETDESKWALLPAPER, 0, Path.GetFullPath(imagePath), SPIF_UPDATEINIFILE | SPIF_SENDCHANGE))
                return true;

            int error = Marshal.GetLastWin32Error();
            Logger.Error($"设置桌面壁纸失败: {imagePath}; Win32 错误码={error} ({Marshal.GetPInvokeErrorMessage(error)})");
            return false;
        }
        catch (Exception ex)
        {
            Logger.Error($"设置桌面壁纸失败: {imagePath}", ex);
            return false;
        }
    }

    public void OpenFile(string path)
    {
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
    }
}
