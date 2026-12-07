using System;
using System.IO;
using System.Linq;

namespace MFAAvalonia.Helper;

public static class AppPaths
{
    private static bool _initialized;
    private static string _configDirectory = string.Empty;
    private static string _logsDirectory = string.Empty;
    private static string _tempDirectory = string.Empty;

    public static string InstallRoot => AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    public static string ContentRoot => InstallRoot;
    public static string DataRoot { get; private set; } = ResolveDefaultDataRoot();
    public static string ConfigDirectory => string.IsNullOrWhiteSpace(_configDirectory)
        ? Path.Combine(DataRoot, "Config")
        : _configDirectory;
    public static string InstancesDirectory => Path.Combine(ConfigDirectory, "instances");
    public static string ResourceDirectory => Path.Combine(ContentRoot, "resource");
    public static string AgentDirectory => Path.Combine(ContentRoot, "agent");
    public static string LogsDirectory => string.IsNullOrWhiteSpace(_logsDirectory)
        ? Path.Combine(DataRoot, "Logs")
        : _logsDirectory;
    public static string TempDirectory => string.IsNullOrWhiteSpace(_tempDirectory)
        ? Path.Combine(DataRoot, "Cache")
        : _tempDirectory;
    public static string CacheDirectory => TempDirectory;
    public static string TasksDirectory => Path.Combine(DataRoot, "Tasks");
    public static string RuntimeDirectory => Path.Combine(DataRoot, "Runtime");
    public static string TempResourceDirectory => Path.Combine(TempDirectory, "temp_res");
    public static string TempResourceUpdateDirectory => Path.Combine(TempDirectory, "temp_resource_update");
    public static string TempMfaDirectory => Path.Combine(TempDirectory, "temp_mfa");
    public static string TempMaaFwDirectory => Path.Combine(TempDirectory, "temp_maafw");
    public static string InterfaceJsonPath => Path.Combine(ContentRoot, "interface.json");
    public static string InterfaceJsoncPath => Path.Combine(ContentRoot, "interface.jsonc");
    public static string GlobalConfigPath => Path.Combine(DataRoot, "appsettings.json");
    public static string ChangesPath => Path.Combine(ContentRoot, "changes.json");
    public static string BackupDirectory => Path.Combine(ContentRoot, "backup");
    public static bool IsUsingIndependentDataRoot => !string.Equals(DataRoot, InstallRoot, StringComparison.OrdinalIgnoreCase);
    public static bool IsUsingLocalConfigDirectory => string.Equals(
        ConfigDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
        Path.Combine(InstallRoot, "config").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
        StringComparison.OrdinalIgnoreCase);

    public static void Initialize()
    {
        if (_initialized)
            return;

        DataRoot = ResolveDefaultDataRoot();
        _configDirectory = Path.Combine(DataRoot, "Config");
        _logsDirectory = Path.Combine(DataRoot, "Logs");
        _tempDirectory = Path.Combine(DataRoot, "Cache");

        Directory.CreateDirectory(ConfigDirectory);
        Directory.CreateDirectory(InstancesDirectory);
        Directory.CreateDirectory(ResourceDirectory);
        Directory.CreateDirectory(AgentDirectory);
        Directory.CreateDirectory(LogsDirectory);
        Directory.CreateDirectory(TempDirectory);
        Directory.CreateDirectory(TasksDirectory);
        Directory.CreateDirectory(RuntimeDirectory);
        Directory.CreateDirectory(BackupDirectory);
        MigrateLegacyUserData();

        LogInitializationStatus();

        _initialized = true;
    }

    private static string ResolveDefaultDataRoot()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
            localAppData = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(localAppData))
            throw new InvalidOperationException("无法确定 MubaiFlow 的本地应用数据目录。");

        return Path.Combine(localAppData, ProductInfo.DataDirectoryName);
    }

    private static void MigrateLegacyUserData()
    {
        try
        {
            var legacyConfigDirectory = Path.Combine(InstallRoot, "config");
            CopyMissingFiles(legacyConfigDirectory, ConfigDirectory);

            var legacyGlobalConfig = Path.Combine(InstallRoot, "appsettings.json");
            if (File.Exists(legacyGlobalConfig) && !File.Exists(GlobalConfigPath))
                File.Copy(legacyGlobalConfig, GlobalConfigPath);
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning($"旧目录配置兼容迁移未完成，原数据保持不变：{ex.Message}");
        }
    }

    private static void CopyMissingFiles(string sourceDirectory, string targetDirectory)
    {
        if (!Directory.Exists(sourceDirectory))
            return;

        foreach (var sourceFile in Directory.EnumerateFiles(sourceDirectory))
        {
            var targetFile = Path.Combine(targetDirectory, Path.GetFileName(sourceFile));
            if (!File.Exists(targetFile))
                File.Copy(sourceFile, targetFile);
        }

        foreach (var sourceSubdirectory in Directory.EnumerateDirectories(sourceDirectory))
        {
            var targetSubdirectory = Path.Combine(targetDirectory, Path.GetFileName(sourceSubdirectory));
            Directory.CreateDirectory(targetSubdirectory);
            CopyMissingFiles(sourceSubdirectory, targetSubdirectory);
        }
    }

    private static void LogInitializationStatus()
    {
        try
        {
            LoggerHelper.Info($"应用安装目录：{InstallRoot}");
            LoggerHelper.Info($"应用数据目录：{DataRoot}");
            LoggerHelper.Info($"是否使用独立数据目录：{IsUsingIndependentDataRoot}");
            LoggerHelper.Info($"配置目录：{ConfigDirectory}");
            LoggerHelper.Info($"是否使用本地配置目录：{IsUsingLocalConfigDirectory}");
            LoggerHelper.Info($"日志目录：{LogsDirectory}");
            LoggerHelper.Info($"缓存目录：{CacheDirectory}");
            LoggerHelper.Info($"任务目录：{TasksDirectory}");
            LoggerHelper.Info($"运行目录：{RuntimeDirectory}");

            var backupCount = Directory.Exists(ContentRoot)
                ? Directory.EnumerateFiles(ContentRoot, "*.backupMFA", SearchOption.AllDirectories).Count()
                : 0;
            var tempDirExists = Directory.Exists(TempDirectory);
            LoggerHelper.Info($"备份文件数量：{backupCount}");
            LoggerHelper.Info($"临时目录是否存在：{tempDirExists}");
        }
        catch
        {
            // Avoid breaking startup for diagnostics.
        }
    }

    public static void CleanupObsoleteExecutableBackups(Action<string>? logInfo = null, Action<string>? logWarning = null)
    {
        try
        {
            if (!Directory.Exists(InstallRoot))
                return;

            foreach (var backupFile in Directory.EnumerateFiles(InstallRoot, "*.backupMFA", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    File.SetAttributes(backupFile, FileAttributes.Normal);
                    File.Delete(backupFile);
                    logInfo?.Invoke($"已清理 backupMFA 文件：文件={backupFile}");
                }
                catch (Exception ex)
                {
                    logWarning?.Invoke($"清理 backupMFA 文件失败：文件={backupFile}，原因={ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            logWarning?.Invoke($"处理旧主程序 backupMFA 清理失败：原因={ex.Message}");
        }
    }
}
