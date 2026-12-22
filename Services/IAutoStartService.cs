namespace BingWallpaperWPF.Services;

public interface IAutoStartService
{
    bool IsAutoStartEnabled();
    void SetAutoStart(bool enable);

    /// <summary>
    /// 已开启开机启动，但注册表中的 exe 已不存在时（例如程序被移动），改写为当前路径。
    /// 注册的 exe 仍存在（如另一份开发版/发布版）时保持不变。
    /// </summary>
    /// <returns>是否进行了改写。</returns>
    bool RepairAutoStartPath();
}
