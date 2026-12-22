using BingWallpaperWPF.Services;
using Microsoft.Win32;

namespace BingWallpaperWPF.Tests;

public class AutoStartServiceTests : IDisposable
{
    private const string ParentKeyPath = @"Software\BingWallpaperGUI.Tests";
    private readonly string _keyPath = $@"{ParentKeyPath}\{Guid.NewGuid():N}";

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_keyPath, false);
        using (var parent = Registry.CurrentUser.OpenSubKey(ParentKeyPath))
        {
            if (parent == null || parent.SubKeyCount > 0 || parent.ValueCount > 0)
                return;
        }
        Registry.CurrentUser.DeleteSubKey(ParentKeyPath, false);
    }

    [Fact]
    public void SetAutoStart_WritesQuotedCommandAndRemovesIt()
    {
        var service = new AutoStartService(_keyPath, @"C:\Program Files\Bing 壁纸\BingWallpaperGUI.exe");

        service.SetAutoStart(true);

        Assert.True(service.IsAutoStartEnabled());
        Assert.Equal("\"C:\\Program Files\\Bing 壁纸\\BingWallpaperGUI.exe\" --auto-start", ReadValue());

        service.SetAutoStart(false);

        Assert.False(service.IsAutoStartEnabled());
        Assert.Null(ReadValue());
    }

    [Fact]
    public void RepairAutoStartPath_RewritesStalePath()
    {
        new AutoStartService(_keyPath, @"D:\Old\BingWallpaperGUI.exe").SetAutoStart(true);
        var service = new AutoStartService(_keyPath, @"E:\New\BingWallpaperGUI.exe");

        Assert.True(service.RepairAutoStartPath());
        Assert.Equal(service.ExpectedCommand, ReadValue());
        Assert.False(service.RepairAutoStartPath());
    }

    [Fact]
    public void RepairAutoStartPath_KeepsOtherCopyThatStillExists()
    {
        using var temp = new TempDirectory();
        string otherExe = Path.Combine(temp.Path, "publish", "BingWallpaperGUI.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(otherExe)!);
        File.WriteAllBytes(otherExe, new byte[] { 0 });
        var other = new AutoStartService(_keyPath, otherExe);
        other.SetAutoStart(true);
        var service = new AutoStartService(_keyPath, Path.Combine(temp.Path, "bin", "BingWallpaperGUI.exe"));

        Assert.False(service.RepairAutoStartPath());
        Assert.Equal(other.ExpectedCommand, ReadValue());
    }

    [Fact]
    public void RepairAutoStartPath_DoesNothingWhenDisabled()
    {
        var service = new AutoStartService(_keyPath, @"E:\New\BingWallpaperGUI.exe");

        Assert.False(service.RepairAutoStartPath());
        Assert.Null(ReadValue());
    }

    private string? ReadValue()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
        return key?.GetValue("BingWallpaperGUI") as string;
    }
}
