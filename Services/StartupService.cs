using System;
using Microsoft.Win32;

namespace To_Do.Services
{
    /// <summary>
    /// 开机自启动服务
    /// </summary>
    public static class StartupService
    {
        private const string AppName = "TimeRecord";
        private const string RegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

        /// <summary>
        /// 检查是否已设置开机自启动
        /// </summary>
        public static bool IsStartupEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RegistryKey, false);
                return key?.GetValue(AppName) != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 设置开机自启动
        /// </summary>
        public static bool SetStartup(bool enable)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RegistryKey, true);
                if (key == null) return false;

                if (enable)
                {
                    // 获取当前可执行文件路径
                    var exePath = Environment.ProcessPath;
                    if (string.IsNullOrEmpty(exePath)) return false;

                    key.SetValue(AppName, $"\"{exePath}\"");
                }
                else
                {
                    key.DeleteValue(AppName, false);
                }
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置开机自启动失败: {ex.Message}");
                return false;
            }
        }
    }
}
