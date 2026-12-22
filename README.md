# BingWallpaperGUI (.NET 10 WPF 重构版)

基于原 Python/tkinter 版本重构的 Windows 桌面壁纸工具，使用 **.NET 10 + WPF + MVVM** 实现。

[![Release](https://img.shields.io/github/v/release/zzzzyffff/BingWallpaperGUI-Net10)](https://github.com/zzzzyffff/BingWallpaperGUI-Net10/releases/latest)
[![License](https://img.shields.io/github/license/zzzzyffff/BingWallpaperGUI-Net10)](LICENSE)

## 下载

直接下载最新 Release 中的压缩包，解压后运行 `BingWallpaperGUI.exe` 即可使用（独立发布版本无需安装 .NET 运行时）。

👉 [Latest Release](https://github.com/zzzzyffff/BingWallpaperGUI-Net10/releases/latest)

## 功能特性

- 获取 Bing 每日壁纸
- 预览并一键设为桌面背景
- 保存到本地
- 在线浏览 Bing 最近 8 天历史壁纸，展示远程缩略图、标题、版权和日期
- 支持单张下载与批量下载，下载后可直接打开文件或设为桌面壁纸
- 查看本地已下载壁纸（缩略图、标题、版权、日期、分辨率、地区），每页 10 张并支持按需加载
- 相同日期、分辨率和地区的壁纸自动复用，避免重复下载
- 开机自动更换壁纸（通过注册表 `HKEY_CURRENT_USER\...\Run`）
- 支持多地区、多分辨率选择
- 根据主屏幕物理分辨率自动推荐最佳下载分辨率
- 深色主题界面
- 支持 `--auto-start` 命令行参数，自动下载并设置壁纸后退出
- 单实例运行，避免重复启动

## 项目结构

```
BingWallpaperGUI-Net10/
├── BingWallpaperWPF.csproj
├── app.manifest
├── App.xaml / App.xaml.cs
├── MainWindow.xaml / MainWindow.xaml.cs
├── Models/
│   ├── WallpaperInfo.cs
│   ├── LocalWallpaper.cs
│   └── BingApiResponse.cs
├── ViewModels/
│   ├── MainViewModel.cs
│   ├── HistoryViewModel.cs
│   └── OnlineWallpaperItem.cs
├── Services/                  # 接口 I*.cs + 实现
│   ├── AppServices.cs
│   ├── IBingApiService.cs / BingApiService.cs
│   ├── IWallpaperDownloadService.cs / WallpaperDownloadService.cs
│   ├── IWallpaperService.cs / WallpaperService.cs
│   ├── IAutoStartService.cs / AutoStartService.cs
│   ├── IDataService.cs / DataService.cs
│   ├── IDialogService.cs / DialogService.cs
│   └── Logger.cs
├── Views/
│   └── HistoryWindow.xaml / HistoryWindow.xaml.cs
├── Converters/
│   ├── BoolToVisibilityConverter.cs
│   ├── NullToVisibilityConverter.cs
│   ├── FilePathToThumbnailConverter.cs
│   ├── BingDateConverter.cs
│   └── InvertedBooleanToVisibilityConverter.cs
├── icon.ico
├── README.md
├── LICENSE
├── .gitignore
└── tests/BingWallpaperWPF.Tests/   # xUnit 单元测试
```

## 开发环境

- **.NET 10 SDK**（已安装 `10.0.301`）
- **Windows 10/11**
- **Visual Studio 2022** 或 **Visual Studio Code**（含 C# Dev Kit）

### 主要依赖

| 包 | 用途 |
|----|------|
| `CommunityToolkit.Mvvm` | MVVM 源生成器（`ObservableProperty`、`RelayCommand` 等） |

## 构建与运行

```bash
cd E:\MyPrograms\BingWallpaperGUI-Net10
dotnet build
dotnet run
```

运行单元测试：

```bash
dotnet test tests\BingWallpaperWPF.Tests
```

## 下载历史壁纸

1. 在主窗口点击「在线历史 / 已下载」。
2. 在「在线历史」中选择地区和下载分辨率。
3. 点击单张壁纸的「下载」，或使用「下载全部未下载」批量保存。
4. 下载后可切换「设为壁纸」「打开文件」，也可在「本地已下载」中统一管理。

在线数据来自 Bing 官方 `HPImageArchive` 接口，范围为最近 8 天（含当天，具体日期以接口返回为准）。更换地区会重新加载对应地区的标题和壁纸；更换分辨率会重新检查该规格是否已下载。

## 发布

```bash
# 框架依赖发布（体积小，需目标机器安装 .NET 10 Windows Desktop Runtime）
dotnet publish -c Release -r win-x64 --self-contained false

# 独立发布（无需安装 .NET 运行时，体积较大）
dotnet publish -c Release -r win-x64 --self-contained true
```

发布输出固定到项目根目录：

```
publish/
├── BingWallpaperGUI.exe
├── BingWallpaperGUI.dll
└── ...
```

## 数据目录

壁纸和元数据保存在 `wallpapers` 文件夹中：

- **开发模式**（`dotnet run` / Visual Studio 调试）：`E:\MyPrograms\BingWallpaperGUI-Net10\wallpapers\`
- **发布模式**（运行发布后的 exe）：`publish\wallpapers\`

```
wallpapers/
├── 20260622_xxx.jpg
└── .metadata/
    └── 20260622_xxx.jpg.json
```

## 与原 Python 版本的差异

| 项目 | 原 Python/tkinter 版本 | 本 WPF 版本 |
|------|------------------------|-------------|
| 运行时 | Python 3.13 + PIL + tkinter | .NET 10 + WPF |
| 架构 | Code-Behind | MVVM（CommunityToolkit.Mvvm） |
| 打包 | PyInstaller（多文件目录） | `dotnet publish` |
| 图片解码 | PIL + 手动 DLL | WPF BitmapImage（原生支持 JPG/PNG） |
| UI 风格 | tkinter 自绘 | WPF 样式/模板 |
| 自动启动 | 注册表 `Run` 项 | 注册表 `Run` 项 |

## 开源协议

本项目采用 [MIT 许可证](LICENSE) 开源。

## 注意事项

- 首次设置开机启动时，程序会将自己的路径写入注册表，并附加 `--auto-start` 参数。
- 自动启动模式下，窗口会隐藏，下载并设置壁纸后自动退出。
- 壁纸存储目录与程序同级，移动程序时请一并复制 `wallpapers` 文件夹。
- 删除历史壁纸时，会同时删除对应的图片文件和 `.metadata/` 下的 JSON 元数据。
