namespace BingWallpaperWPF.Services;

public sealed class AppServices
{
    public AppServices(
        IDialogService dialogService,
        IBingApiService bingApiService,
        IDataService dataService,
        IWallpaperDownloadService downloadService,
        IWallpaperService wallpaperService,
        IAutoStartService autoStartService)
    {
        DialogService = dialogService;
        BingApiService = bingApiService;
        DataService = dataService;
        DownloadService = downloadService;
        WallpaperService = wallpaperService;
        AutoStartService = autoStartService;
    }

    public IDialogService DialogService { get; }
    public IBingApiService BingApiService { get; }
    public IDataService DataService { get; }
    public IWallpaperDownloadService DownloadService { get; }
    public IWallpaperService WallpaperService { get; }
    public IAutoStartService AutoStartService { get; }

    public static AppServices CreateDefault()
    {
        var bingApi = new BingApiService();
        var data = new DataService();
        return new AppServices(
            new DialogService(),
            bingApi,
            data,
            new WallpaperDownloadService(bingApi, data),
            new WallpaperService(),
            new AutoStartService());
    }
}
