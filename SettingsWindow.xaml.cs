using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using To_Do.Models;
using To_Do.Services;

using MessageBox = System.Windows.MessageBox;
using Application = System.Windows.Application;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace To_Do
{
    /// <summary>
    /// SettingsWindow.xaml 的交互逻辑
    /// </summary>
    public partial class SettingsWindow : Window
    {
        private readonly AppSettings _settings;
        private readonly BackupService _backupService;

        public bool SettingsChanged { get; private set; }
        public bool RequiresRestart { get; private set; }

        public SettingsWindow()
        {
            InitializeComponent();
            
            _settings = AppSettings.Load();
            _backupService = new BackupService();
            
            LoadSettings();
        }

        /// <summary>
        /// 加载设置到界面
        /// </summary>
        private void LoadSettings()
        {
            // 主题设置
            var currentTheme = ThemeService.Instance.CurrentTheme;
            LightThemeRadio.IsChecked = currentTheme == ThemeType.Light;
            DarkThemeRadio.IsChecked = currentTheme == ThemeType.Dark;
            
            MinimizeToTrayCheckBox.IsChecked = _settings.MinimizeToTray;
            CloseToTrayCheckBox.IsChecked = _settings.CloseToTray;
            StartWithWindowsCheckBox.IsChecked = _settings.StartWithWindows;
            StartMinimizedCheckBox.IsChecked = _settings.StartMinimized;
            AutoBackupCheckBox.IsChecked = _settings.AutoBackup;
            BackupIntervalTextBox.Text = _settings.AutoBackupIntervalDays.ToString();
            BackupRetentionTextBox.Text = _settings.BackupRetentionCount.ToString();
            
            // 备份路径
            BackupPathTextBox.Text = string.IsNullOrEmpty(_settings.BackupPath) 
                ? _backupService.DefaultBackupFolder 
                : _settings.BackupPath;
            
            // 上次备份时间
            if (_settings.LastBackupTime.HasValue)
            {
                LastBackupTimeText.Text = $"上次备份：{_settings.LastBackupTime.Value:yyyy-MM-dd HH:mm:ss}";
            }
            else
            {
                LastBackupTimeText.Text = "上次备份：从未";
            }

            // 更新自动备份设置可见性
            AutoBackupSettings.Visibility = _settings.AutoBackup ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 自动备份复选框变化
        /// </summary>
        private void AutoBackupCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            AutoBackupSettings.Visibility = AutoBackupCheckBox.IsChecked == true 
                ? Visibility.Visible 
                : Visibility.Collapsed;
        }

        /// <summary>
        /// 浏览备份路径
        /// </summary>
        private void BrowseBackupPath_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "选择备份保存位置",
                ShowNewFolderButton = true
            };

            if (!string.IsNullOrEmpty(BackupPathTextBox.Text) && Directory.Exists(BackupPathTextBox.Text))
            {
                dialog.SelectedPath = BackupPathTextBox.Text;
            }

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                BackupPathTextBox.Text = dialog.SelectedPath;
            }
        }

        /// <summary>
        /// 立即备份
        /// </summary>
        private void BackupNow_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var backupPath = _backupService.CreateBackup(
                    string.IsNullOrEmpty(_settings.BackupPath) ? null : _settings.BackupPath);
                
                _settings.LastBackupTime = DateTime.Now;
                _settings.Save();
                
                LastBackupTimeText.Text = $"上次备份：{DateTime.Now:yyyy-MM-dd HH:mm:ss}";
                
                MessageBox.Show($"备份成功！\n\n备份文件：{backupPath}", "备份完成", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"备份失败：{ex.Message}", "错误", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 从备份恢复
        /// </summary>
        private void RestoreBackup_Click(object sender, RoutedEventArgs e)
        {
            var openDialog = new OpenFileDialog
            {
                Filter = "备份文件 (*.zip)|*.zip",
                Title = "选择备份文件",
                InitialDirectory = string.IsNullOrEmpty(_settings.BackupPath) 
                    ? _backupService.DefaultBackupFolder 
                    : _settings.BackupPath
            };

            if (openDialog.ShowDialog() != true) return;

            var result = MessageBox.Show(
                "恢复备份将覆盖当前所有数据！\n\n确定要继续吗？\n\n恢复后需要重启应用程序。",
                "确认恢复",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                _backupService.RestoreBackup(openDialog.FileName);
                
                MessageBox.Show("恢复成功！应用程序将重新启动。", "恢复完成", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                
                // 重启应用
                RestartApplication();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"恢复失败：{ex.Message}", "错误", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 打开备份文件夹
        /// </summary>
        private void OpenBackupFolder_Click(object sender, RoutedEventArgs e)
        {
            var folder = string.IsNullOrEmpty(_settings.BackupPath) 
                ? _backupService.DefaultBackupFolder 
                : _settings.BackupPath;

            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            Process.Start("explorer.exe", folder);
        }

        /// <summary>
        /// 导出数据
        /// </summary>
        private void ExportData_Click(object sender, RoutedEventArgs e)
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "备份文件 (*.zip)|*.zip",
                Title = "导出数据",
                FileName = $"TimeRecord_Export_{DateTime.Now:yyyyMMdd}.zip"
            };

            if (saveDialog.ShowDialog() != true) return;

            try
            {
                var tempBackup = _backupService.CreateBackup();
                File.Copy(tempBackup, saveDialog.FileName, true);
                File.Delete(tempBackup);
                
                MessageBox.Show($"数据导出成功！\n\n文件：{saveDialog.FileName}", "导出完成", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出失败：{ex.Message}", "错误", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 导入数据
        /// </summary>
        private void ImportData_Click(object sender, RoutedEventArgs e)
        {
            var openDialog = new OpenFileDialog
            {
                Filter = "备份文件 (*.zip)|*.zip",
                Title = "导入数据"
            };

            if (openDialog.ShowDialog() != true) return;

            var result = MessageBox.Show(
                "导入数据将覆盖当前所有数据！\n\n建议先备份当前数据。\n\n确定要继续吗？",
                "确认导入",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                _backupService.RestoreBackup(openDialog.FileName);
                
                MessageBox.Show("导入成功！应用程序将重新启动。", "导入完成", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                
                RestartApplication();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入失败：{ex.Message}", "错误", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 保存设置
        /// </summary>
        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            // 验证输入
            if (!int.TryParse(BackupIntervalTextBox.Text, out int interval) || interval < 1)
            {
                MessageBox.Show("备份间隔必须是大于0的整数", "输入错误", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(BackupRetentionTextBox.Text, out int retention) || retention < 1)
            {
                MessageBox.Show("备份保留数量必须是大于0的整数", "输入错误", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 保存设置
            _settings.MinimizeToTray = MinimizeToTrayCheckBox.IsChecked == true;
            _settings.CloseToTray = CloseToTrayCheckBox.IsChecked == true;
            _settings.StartWithWindows = StartWithWindowsCheckBox.IsChecked == true;
            _settings.StartMinimized = StartMinimizedCheckBox.IsChecked == true;
            _settings.AutoBackup = AutoBackupCheckBox.IsChecked == true;
            _settings.AutoBackupIntervalDays = interval;
            _settings.BackupRetentionCount = retention;
            
            // 如果备份路径是默认路径，则存空字符串
            if (BackupPathTextBox.Text == _backupService.DefaultBackupFolder)
            {
                _settings.BackupPath = string.Empty;
            }
            else
            {
                _settings.BackupPath = BackupPathTextBox.Text;
            }

            _settings.Save();

            // 应用主题设置
            var newTheme = DarkThemeRadio.IsChecked == true ? ThemeType.Dark : ThemeType.Light;
            ThemeService.Instance.SetTheme(newTheme);

            // 设置开机自启动
            StartupService.SetStartup(_settings.StartWithWindows);

            SettingsChanged = true;
            DialogResult = true;
            Close();
        }

        /// <summary>
        /// 取消设置
        /// </summary>
        private void CancelSettings_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        /// <summary>
        /// 重启应用程序
        /// </summary>
        private void RestartApplication()
        {
            var exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
            {
                Process.Start(exePath);
            }
            Application.Current.Shutdown();
        }
    }
}
