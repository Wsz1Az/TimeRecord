using System;
using System.Windows;
using To_Do.Data;
using To_Do.Services;

using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace To_Do
{
    /// <summary>
    /// App.xaml 的交互逻辑
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                // 初始化数据库
                DatabaseManager.Initialize();
                
                // 初始化主题服务
                ThemeService.Instance.Initialize();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"数据库初始化失败：{ex.Message}\n\n应用程序将退出。",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(-1);
            }
        }
    }
}
