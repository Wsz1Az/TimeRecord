using System;
using System.IO;
using System.Text.Json;

namespace To_Do.Models
{
    /// <summary>
    /// 应用程序设置
    /// </summary>
    public class AppSettings
    {
        /// <summary>
        /// 最小化到托盘
        /// </summary>
        public bool MinimizeToTray { get; set; } = true;

        /// <summary>
        /// 关闭时最小化到托盘（而不是退出）
        /// </summary>
        public bool CloseToTray { get; set; } = true;

        /// <summary>
        /// 开机自启动
        /// </summary>
        public bool StartWithWindows { get; set; } = false;

        /// <summary>
        /// 启动时最小化
        /// </summary>
        public bool StartMinimized { get; set; } = false;

        /// <summary>
        /// 自动备份
        /// </summary>
        public bool AutoBackup { get; set; } = false;

        /// <summary>
        /// 自动备份间隔（天）
        /// </summary>
        public int AutoBackupIntervalDays { get; set; } = 7;

        /// <summary>
        /// 上次备份时间
        /// </summary>
        public DateTime? LastBackupTime { get; set; }

        /// <summary>
        /// 备份保留数量
        /// </summary>
        public int BackupRetentionCount { get; set; } = 5;

        /// <summary>
        /// 备份路径
        /// </summary>
        public string BackupPath { get; set; } = string.Empty;

        private static readonly string SettingsFilePath;

        static AppSettings()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var appFolder = Path.Combine(appDataPath, "TimeRecord");
            if (!Directory.Exists(appFolder))
            {
                Directory.CreateDirectory(appFolder);
            }
            SettingsFilePath = Path.Combine(appFolder, "settings.json");
        }

        /// <summary>
        /// 加载设置
        /// </summary>
        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    var json = File.ReadAllText(SettingsFilePath);
                    return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch
            {
                // 如果读取失败，返回默认设置
            }
            return new AppSettings();
        }

        /// <summary>
        /// 保存设置
        /// </summary>
        public void Save()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(this, options);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存设置失败: {ex.Message}");
            }
        }
    }
}
