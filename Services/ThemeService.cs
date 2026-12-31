using System;
using System.IO;
using System.Text.Json;
using System.Windows;

using Application = System.Windows.Application;

namespace To_Do.Services
{
    /// <summary>
    /// 主题类型枚举
    /// </summary>
    public enum ThemeType
    {
        Light,
        Dark
    }

    /// <summary>
    /// 主题管理服务 - 负责主题的切换和持久化
    /// </summary>
    public class ThemeService
    {
        private static ThemeService? _instance;
        private static readonly object _lock = new object();
        
        private const string SettingsFileName = "theme_settings.json";
        private ThemeType _currentTheme = ThemeType.Light;
        private ResourceDictionary? _currentThemeDictionary;

        /// <summary>
        /// 获取单例实例
        /// </summary>
        public static ThemeService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new ThemeService();
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// 当前主题
        /// </summary>
        public ThemeType CurrentTheme
        {
            get => _currentTheme;
            private set => _currentTheme = value;
        }

        /// <summary>
        /// 主题变更事件
        /// </summary>
        public event EventHandler<ThemeType>? ThemeChanged;

        private ThemeService()
        {
            LoadSettings();
        }

        /// <summary>
        /// 初始化主题（应用启动时调用）
        /// </summary>
        public void Initialize()
        {
            ApplyTheme(_currentTheme);
        }

        /// <summary>
        /// 切换主题
        /// </summary>
        public void SetTheme(ThemeType theme)
        {
            if (_currentTheme == theme) return;

            _currentTheme = theme;
            ApplyTheme(theme);
            SaveSettings();
            ThemeChanged?.Invoke(this, theme);
        }

        /// <summary>
        /// 切换到另一个主题（浅色/深色之间切换）
        /// </summary>
        public void ToggleTheme()
        {
            SetTheme(_currentTheme == ThemeType.Light ? ThemeType.Dark : ThemeType.Light);
        }

        /// <summary>
        /// 应用指定主题
        /// </summary>
        private void ApplyTheme(ThemeType theme)
        {
            var app = Application.Current;
            if (app == null) return;

            // 移除旧的主题资源字典
            if (_currentThemeDictionary != null)
            {
                app.Resources.MergedDictionaries.Remove(_currentThemeDictionary);
            }

            // 加载新主题
            var themePath = theme switch
            {
                ThemeType.Dark => "Themes/DarkTheme.xaml",
                _ => "Themes/LightTheme.xaml"
            };

            try
            {
                var newThemeDictionary = new ResourceDictionary
                {
                    Source = new Uri(themePath, UriKind.Relative)
                };
                
                // 添加到应用资源的最前面，确保优先级最高
                app.Resources.MergedDictionaries.Insert(0, newThemeDictionary);
                _currentThemeDictionary = newThemeDictionary;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载主题失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取设置文件路径
        /// </summary>
        private string GetSettingsFilePath()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var appFolder = Path.Combine(appDataPath, "TimeRecord");
            Directory.CreateDirectory(appFolder);
            return Path.Combine(appFolder, SettingsFileName);
        }

        /// <summary>
        /// 加载设置
        /// </summary>
        private void LoadSettings()
        {
            try
            {
                var filePath = GetSettingsFilePath();
                if (File.Exists(filePath))
                {
                    var json = File.ReadAllText(filePath);
                    var settings = JsonSerializer.Deserialize<ThemeSettings>(json);
                    if (settings != null)
                    {
                        _currentTheme = Enum.TryParse<ThemeType>(settings.Theme, out var theme) 
                            ? theme 
                            : ThemeType.Light;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载主题设置失败: {ex.Message}");
                _currentTheme = ThemeType.Light;
            }
        }

        /// <summary>
        /// 保存设置
        /// </summary>
        private void SaveSettings()
        {
            try
            {
                var settings = new ThemeSettings { Theme = _currentTheme.ToString() };
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(GetSettingsFilePath(), json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存主题设置失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 主题设置数据类
        /// </summary>
        private class ThemeSettings
        {
            public string Theme { get; set; } = "Light";
        }
    }
}
