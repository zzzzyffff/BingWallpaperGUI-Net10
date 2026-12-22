using System;
using System.IO;
using Microsoft.Win32;

namespace BingWallpaperWPF.Services;

public class AutoStartService : IAutoStartService
{
    public const string DEFAULT_REGISTRY_KEY_PATH = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "BingWallpaperGUI";

    private readonly string _registryKeyPath;
    private readonly string _exePath;

    public AutoStartService()
        : this(DEFAULT_REGISTRY_KEY_PATH, Environment.ProcessPath
            ?? Path.Combine(AppContext.BaseDirectory, $"{AppName}.exe"))
    {
    }

    public AutoStartService(string registryKeyPath, string exePath)
    {
        _registryKeyPath = registryKeyPath;
        _exePath = Path.GetFullPath(exePath);
    }

    public string ExpectedCommand => $"\"{_exePath}\" --auto-start";

    public bool IsAutoStartEnabled()
    {
        try
        {
            return ReadValue() != null;
        }
        catch (Exception ex)
        {
            Logger.Error("读取开机启动注册表失败", ex);
            return false;
        }
    }

    public void SetAutoStart(bool enable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(_registryKeyPath, true)
            ?? Registry.CurrentUser.CreateSubKey(_registryKeyPath);

        if (enable)
        {
            key.SetValue(AppName, ExpectedCommand);
        }
        else
        {
            try
            {
                key.DeleteValue(AppName, false);
            }
            catch (Exception ex)
            {
                Logger.Error("删除开机启动注册表值失败", ex);
            }
        }
    }

    public bool RepairAutoStartPath()
    {
        try
        {
            string? current = ReadValue();
            if (current == null || string.Equals(current, ExpectedCommand, StringComparison.OrdinalIgnoreCase))
                return false;

            // 同一台机器上可能同时存在开发版与发布版，注册的 exe 仍存在时不抢占
            string? registeredExe = ParseExePath(current);
            if (registeredExe != null && File.Exists(registeredExe))
                return false;

            Logger.Info($"开机启动路径已过期，更新为当前程序: {current} -> {ExpectedCommand}");
            SetAutoStart(true);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error("修复开机启动注册表路径失败", ex);
            return false;
        }
    }

    private static string? ParseExePath(string command)
    {
        command = command.Trim();
        if (command.StartsWith('"'))
        {
            int end = command.IndexOf('"', 1);
            return end > 1 ? command[1..end] : null;
        }

        int space = command.IndexOf(' ');
        return space > 0 ? command[..space] : command;
    }

    private string? ReadValue()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_registryKeyPath, false);
        return key?.GetValue(AppName) as string;
    }
}
