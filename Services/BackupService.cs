using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using To_Do.Data;
using To_Do.Models;

namespace To_Do.Services
{
    /// <summary>
    /// 数据备份服务
    /// </summary>
    public class BackupService
    {
        private readonly string _defaultBackupFolder;

        public BackupService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _defaultBackupFolder = Path.Combine(appDataPath, "TimeRecord", "Backups");
            
            if (!Directory.Exists(_defaultBackupFolder))
            {
                Directory.CreateDirectory(_defaultBackupFolder);
            }
        }

        /// <summary>
        /// 获取默认备份文件夹
        /// </summary>
        public string DefaultBackupFolder => _defaultBackupFolder;

        /// <summary>
        /// 创建备份
        /// </summary>
        /// <param name="backupPath">备份保存路径（可选，为空则使用默认路径）</param>
        /// <returns>备份文件路径</returns>
        public string CreateBackup(string? backupPath = null)
        {
            var targetFolder = string.IsNullOrEmpty(backupPath) ? _defaultBackupFolder : backupPath;
            
            if (!Directory.Exists(targetFolder))
            {
                Directory.CreateDirectory(targetFolder);
            }

            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var backupFileName = $"TimeRecord_Backup_{timestamp}.zip";
            var backupFilePath = Path.Combine(targetFolder, backupFileName);

            // 获取数据库路径
            var dbPath = DatabaseManager.DatabasePath;
            
            // 获取附件文件夹路径
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var attachmentsFolder = Path.Combine(appDataPath, "TimeRecord", "Attachments");

            // 创建临时文件夹用于打包
            var tempFolder = Path.Combine(Path.GetTempPath(), $"TimeRecord_Backup_{timestamp}");
            Directory.CreateDirectory(tempFolder);

            try
            {
                // 复制数据库文件
                if (File.Exists(dbPath))
                {
                    File.Copy(dbPath, Path.Combine(tempFolder, "timerecord.db"), true);
                }

                // 复制附件文件夹
                if (Directory.Exists(attachmentsFolder))
                {
                    var destAttachmentsFolder = Path.Combine(tempFolder, "Attachments");
                    CopyDirectory(attachmentsFolder, destAttachmentsFolder);
                }

                // 创建备份信息文件
                var backupInfo = new
                {
                    BackupTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Version = "1.0.0",
                    AppName = "时间记录"
                };
                var infoJson = System.Text.Json.JsonSerializer.Serialize(backupInfo, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(Path.Combine(tempFolder, "backup_info.json"), infoJson);

                // 压缩为zip文件
                if (File.Exists(backupFilePath))
                {
                    File.Delete(backupFilePath);
                }
                ZipFile.CreateFromDirectory(tempFolder, backupFilePath);

                return backupFilePath;
            }
            finally
            {
                // 清理临时文件夹
                if (Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        /// <summary>
        /// 从备份恢复
        /// </summary>
        /// <param name="backupFilePath">备份文件路径</param>
        /// <returns>是否成功</returns>
        public bool RestoreBackup(string backupFilePath)
        {
            if (!File.Exists(backupFilePath))
            {
                throw new FileNotFoundException("备份文件不存在", backupFilePath);
            }

            var tempFolder = Path.Combine(Path.GetTempPath(), $"TimeRecord_Restore_{DateTime.Now:yyyyMMdd_HHmmss}");
            
            try
            {
                // 解压备份文件
                ZipFile.ExtractToDirectory(backupFilePath, tempFolder);

                // 验证备份文件
                var dbFile = Path.Combine(tempFolder, "timerecord.db");
                if (!File.Exists(dbFile))
                {
                    throw new InvalidDataException("备份文件无效：缺少数据库文件");
                }

                // 获取目标路径
                var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var appFolder = Path.Combine(appDataPath, "TimeRecord");
                var targetDbPath = Path.Combine(appFolder, "timerecord.db");
                var attachmentsFolder = Path.Combine(appFolder, "Attachments");

                // 备份当前数据（以防恢复失败）
                var currentBackupPath = targetDbPath + ".bak";
                if (File.Exists(targetDbPath))
                {
                    File.Copy(targetDbPath, currentBackupPath, true);
                }

                try
                {
                    // 恢复数据库
                    File.Copy(dbFile, targetDbPath, true);

                    // 恢复附件文件夹
                    var sourceAttachmentsFolder = Path.Combine(tempFolder, "Attachments");
                    if (Directory.Exists(sourceAttachmentsFolder))
                    {
                        if (Directory.Exists(attachmentsFolder))
                        {
                            Directory.Delete(attachmentsFolder, true);
                        }
                        CopyDirectory(sourceAttachmentsFolder, attachmentsFolder);
                    }

                    // 删除临时备份
                    if (File.Exists(currentBackupPath))
                    {
                        File.Delete(currentBackupPath);
                    }

                    return true;
                }
                catch
                {
                    // 恢复失败，还原之前的数据
                    if (File.Exists(currentBackupPath))
                    {
                        File.Copy(currentBackupPath, targetDbPath, true);
                        File.Delete(currentBackupPath);
                    }
                    throw;
                }
            }
            finally
            {
                // 清理临时文件夹
                if (Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        /// <summary>
        /// 获取备份列表
        /// </summary>
        public string[] GetBackupFiles(string? backupPath = null)
        {
            var folder = string.IsNullOrEmpty(backupPath) ? _defaultBackupFolder : backupPath;
            
            if (!Directory.Exists(folder))
            {
                return Array.Empty<string>();
            }

            return Directory.GetFiles(folder, "TimeRecord_Backup_*.zip")
                .OrderByDescending(f => f)
                .ToArray();
        }

        /// <summary>
        /// 清理旧备份
        /// </summary>
        public void CleanupOldBackups(int keepCount, string? backupPath = null)
        {
            var backups = GetBackupFiles(backupPath);
            
            if (backups.Length <= keepCount) return;

            foreach (var backup in backups.Skip(keepCount))
            {
                try
                {
                    File.Delete(backup);
                }
                catch
                {
                    // 忽略删除失败
                }
            }
        }

        /// <summary>
        /// 检查是否需要自动备份
        /// </summary>
        public bool NeedsAutoBackup(AppSettings settings)
        {
            if (!settings.AutoBackup) return false;
            
            if (!settings.LastBackupTime.HasValue) return true;

            var daysSinceLastBackup = (DateTime.Now - settings.LastBackupTime.Value).TotalDays;
            return daysSinceLastBackup >= settings.AutoBackupIntervalDays;
        }

        /// <summary>
        /// 执行自动备份
        /// </summary>
        public void PerformAutoBackup(AppSettings settings)
        {
            if (!NeedsAutoBackup(settings)) return;

            try
            {
                var backupPath = string.IsNullOrEmpty(settings.BackupPath) ? null : settings.BackupPath;
                CreateBackup(backupPath);
                
                // 清理旧备份
                CleanupOldBackups(settings.BackupRetentionCount, backupPath);
                
                // 更新上次备份时间
                settings.LastBackupTime = DateTime.Now;
                settings.Save();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"自动备份失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 复制目录
        /// </summary>
        private void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);

            foreach (var file in Directory.GetFiles(sourceDir))
            {
                var destFile = Path.Combine(destDir, Path.GetFileName(file));
                File.Copy(file, destFile, true);
            }

            foreach (var dir in Directory.GetDirectories(sourceDir))
            {
                var destSubDir = Path.Combine(destDir, Path.GetFileName(dir));
                CopyDirectory(dir, destSubDir);
            }
        }
    }
}
