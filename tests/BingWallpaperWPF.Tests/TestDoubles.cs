using System.Net;
using BingWallpaperWPF.Models;
using BingWallpaperWPF.Services;

namespace BingWallpaperWPF.Tests;

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BingWallpaperTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        try { Directory.Delete(Path, true); } catch { }
    }
}

internal sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, int, HttpResponseMessage> _respond;

    public StubHttpHandler(Func<HttpRequestMessage, int, HttpResponseMessage> respond)
    {
        _respond = respond;
    }

    public int CallCount { get; private set; }
    public List<Uri> RequestedUris { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CallCount++;
        RequestedUris.Add(request.RequestUri!);
        return Task.FromResult(_respond(request, CallCount));
    }

    public static HttpResponseMessage Text(string content, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(content) };

    public static HttpResponseMessage Bytes(byte[] content)
        => new(HttpStatusCode.OK) { Content = new ByteArrayContent(content) };
}

internal sealed class FakeBingApiService : IBingApiService
{
    public List<WallpaperInfo> Wallpapers { get; set; } = new();
    public Func<Task>? BeforeFetchReturns { get; set; }
    public List<(string Locale, int N, int Retries)> FetchCalls { get; } = new();
    public List<(string Url, string DestPath, int Retries)> DownloadCalls { get; } = new();
    public string DefaultResolution { get; set; } = "1920x1080";

    public async Task<List<WallpaperInfo>> FetchWallpapersAsync(
        string locale = "zh-CN", int n = 8, int idx = 0, int retries = 3, CancellationToken ct = default)
    {
        FetchCalls.Add((locale, n, retries));
        if (BeforeFetchReturns != null)
            await BeforeFetchReturns();
        return Wallpapers.Take(n).ToList();
    }

    public Task DownloadImageAsync(string url, string destPath, int retries = 3, CancellationToken ct = default)
    {
        DownloadCalls.Add((url, destPath, retries));
        Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
        File.WriteAllBytes(destPath, new byte[] { 1, 2, 3 });
        return Task.CompletedTask;
    }

    public string GetDefaultResolution() => DefaultResolution;
}

internal sealed class FakeWallpaperService : IWallpaperService
{
    public List<string> SetCalls { get; } = new();
    public List<string> OpenCalls { get; } = new();
    public bool Result { get; set; } = true;

    public bool SetDesktopWallpaper(string imagePath)
    {
        SetCalls.Add(imagePath);
        return Result;
    }

    public void OpenFile(string path) => OpenCalls.Add(path);
}

internal sealed class FakeDialogService : IDialogService
{
    public List<string> Errors { get; } = new();
    public List<string> Infos { get; } = new();
    public bool QuestionAnswer { get; set; } = true;

    public void ShowError(string message, string title = "错误") => Errors.Add(message);
    public void ShowInfo(string message, string title = "成功") => Infos.Add(message);
    public void ShowWarning(string message, string title = "提示") { }
    public bool ShowQuestion(string message, string title = "确认") => QuestionAnswer;
    public string? ShowSaveFileDialog(string fileName, string filter) => null;
}

internal sealed class FakeAutoStartService : IAutoStartService
{
    public bool Enabled { get; set; }
    public int RepairCalls { get; private set; }

    public bool IsAutoStartEnabled() => Enabled;
    public void SetAutoStart(bool enable) => Enabled = enable;

    public bool RepairAutoStartPath()
    {
        RepairCalls++;
        return false;
    }
}

internal sealed class TestServices
{
    public TestServices(string dataDirectory)
    {
        Data = new DataService(dataDirectory);
        Download = new WallpaperDownloadService(Api, Data);
        Services = new AppServices(Dialog, Api, Data, Download, Wallpaper, AutoStart);
    }

    public FakeBingApiService Api { get; } = new();
    public FakeWallpaperService Wallpaper { get; } = new();
    public FakeDialogService Dialog { get; } = new();
    public FakeAutoStartService AutoStart { get; } = new();
    public DataService Data { get; }
    public WallpaperDownloadService Download { get; }
    public AppServices Services { get; }

    public static WallpaperInfo CreateWallpaper(string date, string title) => new()
    {
        StartDate = date,
        Title = title,
        Copyright = "© Test",
        Url = $"/th?id=OHR.{title}_ZH-CN123_1920x1080.jpg&rf=LaDigue_1920x1080.jpg",
        UrlBase = $"/th?id=OHR.{title}_ZH-CN123",
    };
}
