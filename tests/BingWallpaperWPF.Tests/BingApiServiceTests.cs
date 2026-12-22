using System.Net;
using BingWallpaperWPF.Services;

namespace BingWallpaperWPF.Tests;

public class BingApiServiceTests
{
    private static readonly Func<int, TimeSpan> NoDelay = _ => TimeSpan.Zero;

    [Theory]
    [InlineData("UHD", "https://bing.com/th?id=OHR.A_UHD.jpg")]
    [InlineData("1366x768", "https://bing.com/th?id=OHR.A_1366x768.jpg")]
    public void BuildImageUrl_ReplacesDefaultResolution(string resolution, string expected)
    {
        Assert.Equal(expected, BingApiService.BuildImageUrl("https://bing.com/th?id=OHR.A_1920x1080.jpg", resolution));
    }

    [Fact]
    public void BuildAbsoluteUrl_KeepsAbsoluteAndResolvesRelative()
    {
        Assert.Equal("https://example.com/a.jpg", BingApiService.BuildAbsoluteUrl("https://example.com/a.jpg"));
        Assert.Equal("https://bing.com/th?id=X", BingApiService.BuildAbsoluteUrl("/th?id=X"));
    }

    [Theory]
    [InlineData("一个郁郁葱葱的王国", "一个郁郁葱葱的王国")]
    [InlineData("Hello, World!", "Hello__World")]
    [InlineData("???", "BingWallpaper")]
    [InlineData("", "BingWallpaper")]
    public void SanitizeFileName_ReplacesInvalidCharacters(string title, string expected)
    {
        Assert.Equal(expected, BingApiService.SanitizeFileName(title));
    }

    [Theory]
    [InlineData(3840, 2160, "UHD")]
    [InlineData(5120, 2880, "UHD")]
    [InlineData(1920, 1080, "1920x1080")]
    [InlineData(2560, 1440, "1920x1080")]
    [InlineData(1920, 1200, "1920x1200")]
    [InlineData(1366, 768, "1366x768")]
    [InlineData(1024, 768, "1024x768")]
    [InlineData(0, 0, "1920x1080")]
    public void MatchResolution_PrefersAspectRatioThenArea(int width, int height, string expected)
    {
        Assert.Equal(expected, BingApiService.MatchResolution(width, height));
    }

    [Fact]
    public async Task FetchWallpapersAsync_ParsesResponse()
    {
        const string json = """{"images":[{"startdate":"20261222","title":"测试","url":"/a_1920x1080.jpg","urlbase":"/a"}]}""";
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Text(json));
        var api = new BingApiService(handler, NoDelay);

        var result = await api.FetchWallpapersAsync("en-US", n: 1);

        var image = Assert.Single(result);
        Assert.Equal("20261222", image.StartDate);
        Assert.Equal("测试", image.Title);
        Assert.Contains("mkt=en-US", handler.RequestedUris[0].Query);
        Assert.Contains("n=1", handler.RequestedUris[0].Query);
    }

    [Fact]
    public async Task FetchWallpapersAsync_RetriesThenSucceeds()
    {
        var handler = new StubHttpHandler((_, call) => call < 3
            ? StubHttpHandler.Text("", HttpStatusCode.ServiceUnavailable)
            : StubHttpHandler.Text("""{"images":[]}"""));
        var api = new BingApiService(handler, NoDelay);

        var result = await api.FetchWallpapersAsync(retries: 3);

        Assert.Empty(result);
        Assert.Equal(3, handler.CallCount);
    }

    [Fact]
    public async Task FetchWallpapersAsync_ThrowsAfterAllRetriesFail()
    {
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Text("", HttpStatusCode.InternalServerError));
        var api = new BingApiService(handler, NoDelay);

        await Assert.ThrowsAsync<InvalidOperationException>(() => api.FetchWallpapersAsync(retries: 4));
        Assert.Equal(4, handler.CallCount);
    }

    [Fact]
    public async Task FetchWallpapersAsync_PropagatesCancellation()
    {
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Text("{}"));
        var api = new BingApiService(handler, NoDelay);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => api.FetchWallpapersAsync(ct: cts.Token));
    }

    [Fact]
    public async Task DownloadImageAsync_WritesFileWithoutLeavingTempFiles()
    {
        using var temp = new TempDirectory();
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0x00 };
        var api = new BingApiService(new StubHttpHandler((_, _) => StubHttpHandler.Bytes(bytes)), NoDelay);
        string dest = Path.Combine(temp.Path, "sub", "a.jpg");

        await api.DownloadImageAsync("https://bing.com/a.jpg", dest);

        Assert.Equal(bytes, File.ReadAllBytes(dest));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(dest)!));
    }

    [Fact]
    public async Task DownloadImageAsync_FailureLeavesNoFiles()
    {
        using var temp = new TempDirectory();
        var api = new BingApiService(
            new StubHttpHandler((_, _) => StubHttpHandler.Text("", HttpStatusCode.NotFound)), NoDelay);
        string dest = Path.Combine(temp.Path, "a.jpg");

        await Assert.ThrowsAsync<InvalidOperationException>(() => api.DownloadImageAsync("https://bing.com/a.jpg", dest, retries: 2));

        Assert.Empty(Directory.GetFiles(temp.Path));
    }
}
