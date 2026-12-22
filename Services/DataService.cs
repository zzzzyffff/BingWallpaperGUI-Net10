using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using BingWallpaperWPF.Models;

namespace BingWallpaperWPF.Services;

public partial class DataService : IDataService
{
    private static readonly Lazy<string> DefaultDataDirectoryLazy = new(ResolveDefaultDataDirectory);
    private static readonly JsonSerializerOptions MetadataJsonOptions = new() { WriteIndented = true };

    public DataService()
        : this(DefaultDataDirectory)
    {
    }

    public DataService(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        MetadataDirectory = Path.Combine(dataDirectory, ".metadata");
    }

    public static string DefaultDataDirectory => DefaultDataDirectoryLazy.Value;

    public string DataDirectory { get; }

    private string MetadataDirectory { get; }

    private static string ResolveDefaultDataDirectory()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var dir = new DirectoryInfo(baseDir);

        // 开发模式：如果 exe/dll 位于 bin/Debug|Release/... 下，且上级目录包含 .csproj，
        // 则将壁纸保存到项目根目录，与 Python 原版的开发模式行为保持一致。
        while (dir != null)
        {
            if (dir.Name.Equals("bin", StringComparison.OrdinalIgnoreCase))
            {
                var projectDir = dir.Parent;
                if (projectDir != null &&
                    Directory.EnumerateFiles(projectDir.FullName, "*.csproj").Any())
                {
                    return Path.Combine(projectDir.FullName, "wallpapers");
                }
            }
            dir = dir.Parent;
        }

        // 发布模式：使用 exe 所在目录
        return Path.Combine(baseDir, "wallpapers");
    }

    public void EnsureDirectories()
    {
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(MetadataDirectory);
    }

    public List<LocalWallpaper> GetLocalWallpapers()
    {
        Logger.Info($"开始扫描壁纸目录: {DataDirectory}");
        var list = EnumerateImageFiles()
            .OrderByDescending(f => f.LastWriteTime)
            .Select(CreateLocalWallpaper)
            .ToList();
        Logger.Info($"加载完成，返回 {list.Count} 条历史记录");
        return list;
    }

    public LocalWallpaper? GetTodayWallpaper()
    {
        var todayPrefix = DateTime.Now.ToString("yyyyMMdd");
        var file = EnumerateImageFiles()
            .Where(f => f.Name.StartsWith(todayPrefix, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.LastWriteTime)
            .FirstOrDefault();
        return file == null ? null : CreateLocalWallpaper(file);
    }

    public void SaveMetadata(WallpaperInfo wallpaper, string imagePath)
    {
        EnsureDirectories();
        string json = JsonSerializer.Serialize(wallpaper, MetadataJsonOptions);
        File.WriteAllText(GetMetadataPath(Path.GetFileName(imagePath)), json);
    }

    public void DeleteWallpaper(LocalWallpaper wallpaper)
    {
        if (File.Exists(wallpaper.File.FullName))
            File.Delete(wallpaper.File.FullName);
        if (!string.IsNullOrEmpty(wallpaper.MetadataPath) && File.Exists(wallpaper.MetadataPath))
            File.Delete(wallpaper.MetadataPath);
    }

    private IEnumerable<FileInfo> EnumerateImageFiles()
    {
        if (!Directory.Exists(DataDirectory))
            return Enumerable.Empty<FileInfo>();

        return new DirectoryInfo(DataDirectory)
            .EnumerateFiles()
            .Where(f => !f.Name.StartsWith("thumb_", StringComparison.OrdinalIgnoreCase))
            .Where(f => IsImageExtension(f.Extension));
    }

    private string GetMetadataPath(string imageFileName)
        => Path.Combine(MetadataDirectory, $"{imageFileName}.json");

    private LocalWallpaper CreateLocalWallpaper(FileInfo file)
    {
        var metaPath = GetMetadataPath(file.Name);
        var info = new LocalWallpaper { File = file, MetadataPath = metaPath };

        if (File.Exists(metaPath))
        {
            try
            {
                var data = JsonSerializer.Deserialize<WallpaperInfo>(File.ReadAllText(metaPath));
                if (data != null)
                {
                    info.Title = data.Title ?? string.Empty;
                    info.Copyright = data.Copyright ?? string.Empty;
                    info.Date = data.StartDate ?? string.Empty;
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"读取壁纸元数据失败: {metaPath}", ex);
            }
        }

        TryParseFileName(file.Name, info);
        return info;
    }

    private static void TryParseFileName(string fileName, LocalWallpaper info)
    {
        var match = FileNameRegex().Match(Path.GetFileNameWithoutExtension(fileName));
        if (match.Success)
        {
            info.Date = match.Groups[1].Value;
            info.Resolution = match.Groups[3].Value;
            info.Locale = match.Groups[4].Value;
        }
    }

    [GeneratedRegex(@"^(\d{8})_(.*)_((?:\d+x\d+)|UHD)_([a-zA-Z]{2}(?:-[a-zA-Z]{2})?)(?:_\d+)?$")]
    private static partial Regex FileNameRegex();

    private static bool IsImageExtension(string ext)
    {
        return ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".png", StringComparison.OrdinalIgnoreCase);
    }
}
