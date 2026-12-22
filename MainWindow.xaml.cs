using System;
using System.ComponentModel;
using System.Windows;
using BingWallpaperWPF.Services;
using BingWallpaperWPF.ViewModels;
using BingWallpaperWPF.Views;

namespace BingWallpaperWPF;

public partial class MainWindow : Window
{
    private readonly IDataService _dataService;

    public MainViewModel ViewModel { get; }

    public MainWindow(MainViewModel viewModel, IDataService dataService)
    {
        InitializeComponent();

        _dataService = dataService;
        ViewModel = viewModel;
        ViewModel.RequestOpenHistory += OnRequestOpenHistory;
        ViewModel.RequestClose += OnRequestClose;

        DataContext = ViewModel;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _dataService.EnsureDirectories();
        ViewModel.LoadTodayWallpaperIfExists();
    }

    private void OnRequestOpenHistory(object? sender, EventArgs e)
    {
        OpenHistoryWindow();
    }

    private void OnRequestClose(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(Close);
    }

    private void OpenHistoryWindow()
    {
        var historyWindow = new HistoryWindow(ViewModel.CreateHistoryViewModel())
        {
            Owner = this
        };
        historyWindow.ShowDialog();

        // 历史窗口中可能删除了当前预览的壁纸
        ViewModel.ValidateCurrentImage();
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        ViewModel.Cleanup();
    }
}
