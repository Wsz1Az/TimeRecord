using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using To_Do.Controls;
using To_Do.Models;
using To_Do.Services;
using To_Do.ViewModels;

// 解决 WPF 和 WinForms 命名空间冲突
using Application = System.Windows.Application;
using Point = System.Windows.Point;
using ListBox = System.Windows.Controls.ListBox;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using DragEventArgs = System.Windows.DragEventArgs;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Cursors = System.Windows.Input.Cursors;
using Orientation = System.Windows.Controls.Orientation;
using CheckBox = System.Windows.Controls.CheckBox;
using Button = System.Windows.Controls.Button;
using MessageBox = System.Windows.MessageBox;
using Image = System.Windows.Controls.Image;
using TextBox = System.Windows.Controls.TextBox;
using DataFormats = System.Windows.DataFormats;
using DataObject = System.Windows.DataObject;
using DragDropEffects = System.Windows.DragDropEffects;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace To_Do
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly RecordService _recordService;
        private readonly AttachmentService _attachmentService;
        private readonly MainViewModel _viewModel;
        private Record? _currentRecord;
        private bool _isNewRecord;
        private bool _isSidebarExpanded = false;
        
        // 时间段设置
        private DateTime? _currentStartTime;
        private DateTime? _currentEndTime;
        private List<TimePeriod> _currentTimePeriods = new List<TimePeriod>();
        
        // 周期设置
        private RecurrenceRule? _currentRecurrence;
        
        // 子任务列表
        private List<SubTask> _currentSubTasks = new List<SubTask>();
        
        // 当前编辑的周期性任务实例日期（用于存储每日独立的子任务状态）
        private DateTime _currentInstanceDate = DateTime.Today;
        
        // 当前列表视图正在显示的日期（用于刷新时保持日期）
        private DateTime _currentViewDate = DateTime.Today;
        
        // 附件列表
        private List<Attachment> _currentAttachments = new List<Attachment>();

        // 系统托盘和设置
        private TrayIconManager? _trayIconManager;
        private AppSettings _appSettings;
        private BackupService _backupService;
        private bool _isExiting = false;

        public MainWindow()
        {
            InitializeComponent();

            _recordService = new RecordService();
            _attachmentService = new AttachmentService();
            _viewModel = new MainViewModel();
            _appSettings = AppSettings.Load();
            _backupService = new BackupService();
            DataContext = _viewModel;

            // 初始化日期选择器
            RecordDatePicker.SelectedDate = DateTime.Today;
            EnhancedCalendarControl.SelectedDate = DateTime.Today;

            // 加载今日记录
            LoadTodayRecords();

            // 加载日历信息
            LoadCalendarDayInfo(DateTime.Today);

            // 初始化系统托盘
            InitializeTrayIcon();

            // 执行自动备份检查
            _backupService.PerformAutoBackup(_appSettings);

            // 订阅主题变化事件
            ThemeService.Instance.ThemeChanged += OnThemeChanged;
            ApplyCurrentTheme();

            // 如果设置了启动时最小化
            if (_appSettings.StartMinimized)
            {
                Loaded += (s, e) =>
                {
                    Hide();
                    _trayIconManager?.Show();
                };
            }
        }

        /// <summary>
        /// 主题变化事件处理
        /// </summary>
        private void OnThemeChanged(object? sender, ThemeType theme)
        {
            ApplyCurrentTheme();
        }

        /// <summary>
        /// 应用当前主题
        /// </summary>
        private void ApplyCurrentTheme()
        {
            var isDark = ThemeService.Instance.CurrentTheme == ThemeType.Dark;
            
            // 更新窗口背景
            Background = (Brush)FindResource("WindowBackgroundBrush");
            
            // 更新主要面板背景
            if (FindName("CollapsedSidebar") is Border collapsedSidebar)
                collapsedSidebar.Background = (Brush)FindResource("PanelBackgroundBrush");
            if (FindName("ExpandedSidebar") is Border expandedSidebar)
                expandedSidebar.Background = (Brush)FindResource("PanelBackgroundBrush");
            if (FindName("EditPanelBorder") is Border editPanel)
                editPanel.Background = (Brush)FindResource("PanelBackgroundBrush");
            
            // 更新标题文字颜色
            if (FindName("DateHeader") is System.Windows.Controls.TextBlock dateHeader)
                dateHeader.Foreground = (Brush)FindResource("PrimaryTextBrush");
            if (FindName("DateSubHeader") is System.Windows.Controls.TextBlock dateSubHeader)
                dateSubHeader.Foreground = (Brush)FindResource("SecondaryTextBrush");
        }

        /// <summary>
        /// 初始化系统托盘图标
        /// </summary>
        private void InitializeTrayIcon()
        {
            _trayIconManager = new TrayIconManager(this);
            
            _trayIconManager.ShowWindowRequested += (s, e) => ShowMainWindow();
            _trayIconManager.ExitRequested += (s, e) => ExitApplication();
            _trayIconManager.SettingsRequested += (s, e) => 
            {
                ShowMainWindow();
                OpenSettings_Click(s, new RoutedEventArgs());
            };
        }

        /// <summary>
        /// 显示主窗口
        /// </summary>
        private void ShowMainWindow()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
            Focus();
        }

        /// <summary>
        /// 退出应用程序
        /// </summary>
        private void ExitApplication()
        {
            _isExiting = true;
            _trayIconManager?.Dispose();
            Application.Current.Shutdown();
        }

        /// <summary>
        /// 窗口状态改变事件
        /// </summary>
        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);

            if (WindowState == WindowState.Minimized && _appSettings.MinimizeToTray)
            {
                Hide();
                _trayIconManager?.Show();
            }
        }

        /// <summary>
        /// 窗口关闭事件
        /// </summary>
        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);

            if (!_isExiting && _appSettings.CloseToTray)
            {
                e.Cancel = true;
                Hide();
                _trayIconManager?.Show();
                _trayIconManager?.ShowBalloonTip("时间记录", "程序已最小化到系统托盘", System.Windows.Forms.ToolTipIcon.Info);
            }
            else
            {
                _trayIconManager?.Dispose();
            }
        }

        /// <summary>
        /// 打开设置窗口
        /// </summary>
        private void OpenSettings_Click(object? sender, RoutedEventArgs e)
        {
            var settingsWindow = new SettingsWindow
            {
                Owner = this
            };

            if (settingsWindow.ShowDialog() == true && settingsWindow.SettingsChanged)
            {
                // 重新加载设置
                _appSettings = AppSettings.Load();
            }
        }

        #region 侧边栏控制

        /// <summary>
        /// 切换侧边栏展开/收缩状态
        /// </summary>
        private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
        {
            _isSidebarExpanded = !_isSidebarExpanded;
            UpdateSidebarState();
        }

        /// <summary>
        /// 更新侧边栏显示状态
        /// </summary>
        private void UpdateSidebarState()
        {
            if (_isSidebarExpanded)
            {
                // 展开状态
                SidebarColumn.Width = new GridLength(400);
                CollapsedSidebar.Visibility = Visibility.Collapsed;
                ExpandedSidebar.Visibility = Visibility.Visible;

                // 刷新日历信息
                LoadCalendarDayInfo(EnhancedCalendarControl.CurrentMonth);
            }
            else
            {
                // 收缩状态
                SidebarColumn.Width = new GridLength(50);
                CollapsedSidebar.Visibility = Visibility.Visible;
                ExpandedSidebar.Visibility = Visibility.Collapsed;
            }
        }

        #endregion

        #region 日历事件

        /// <summary>
        /// 增强日历日期选择事件
        /// </summary>
        private void EnhancedCalendar_DateSelected(object? sender, DateTime date)
        {
            _viewModel.SelectedDate = date;
            LoadRecordsByDate(date);
        }

        /// <summary>
        /// 增强日历月份改变事件
        /// </summary>
        private void EnhancedCalendar_MonthChanged(object? sender, DateTime month)
        {
            LoadCalendarDayInfo(month);
        }

        /// <summary>
        /// 加载日历日期信息
        /// </summary>
        private void LoadCalendarDayInfo(DateTime month)
        {
            // 清除旧缓存
            EnhancedCalendarControl.ClearCache();

            // 获取月份的起止日期（包含前后显示的日期）
            var firstDayOfMonth = new DateTime(month.Year, month.Month, 1);
            var startDate = firstDayOfMonth.AddDays(-(int)firstDayOfMonth.DayOfWeek);
            var endDate = startDate.AddDays(42); // 6周

            // 获取日期范围内的所有记录
            var records = _recordService.GetRecordsByDateRange(startDate, endDate);

            // 获取所有带周期设置的计划
            var recurringPlans = _recordService.GetRecurringPlans();

            // 按日期分组
            var dayInfoDict = new Dictionary<DateTime, CalendarDayInfo>();
            var groupedRecords = records.GroupBy(r => r.RecordDate.Date);

            foreach (var group in groupedRecords)
            {
                var date = group.Key;
                var dayInfo = new CalendarDayInfo
                {
                    Date = date,
                    TodoCount = group.Count(r => r.Type == RecordType.Todo),
                    PlanCount = 0, // 计划数单独计算，考虑完成状态
                    NoteCount = group.Count(r => r.Type == RecordType.Note),
                    DoneCount = 0, // 已完成不在日历上显示
                    TodoTitles = group.Where(r => r.Type == RecordType.Todo)
                                      .Take(3)
                                      .Select(r => r.Title)
                                      .ToList(),
                    PlanTitles = new List<string>()
                };

                // 处理计划类型，考虑周期计划的完成状态
                var plans = group.Where(r => r.Type == RecordType.Plan).ToList();
                foreach (var plan in plans)
                {
                    // 检查是否是周期计划且该日期已完成
                    if (plan.Recurrence != null && plan.Recurrence.Type != RecurrenceType.None)
                    {
                        var isCompleted = plan.IsDateCompleted(date);
                        if (isCompleted)
                        {
                            // 已完成的周期计划不在日历上显示
                            continue;
                        }
                        else
                        {
                            dayInfo.PlanCount++;
                            if (dayInfo.PlanTitles.Count < 3)
                            {
                                dayInfo.PlanTitles.Add($"🔄 {plan.Title}");
                            }
                        }
                    }
                    else
                    {
                        // 非周期计划
                        dayInfo.PlanCount++;
                        if (dayInfo.PlanTitles.Count < 3)
                        {
                            dayInfo.PlanTitles.Add(plan.Title);
                        }
                    }
                }

                dayInfoDict[date] = dayInfo;
            }

            // 处理周期计划
            foreach (var plan in recurringPlans)
            {
                if (plan.Recurrence == null || plan.Recurrence.Type == RecurrenceType.None)
                    continue;

                // 遍历日期范围，查找匹配的日期
                for (var date = startDate; date <= endDate; date = date.AddDays(1))
                {
                    // 跳过已经在原始记录日期的计划
                    if (date.Date == plan.RecordDate.Date)
                        continue;

                    // 检查是否匹配周期
                    if (plan.IsDateInRecurrence(date))
                    {
                        if (!dayInfoDict.ContainsKey(date))
                        {
                            dayInfoDict[date] = new CalendarDayInfo
                            {
                                Date = date,
                                TodoCount = 0,
                                PlanCount = 0,
                                NoteCount = 0,
                                DoneCount = 0,
                                TodoTitles = new List<string>(),
                                PlanTitles = new List<string>()
                            };
                        }

                        // 检查该日期是否已完成
                        var isCompleted = plan.IsDateCompleted(date);
                        if (isCompleted)
                        {
                            // 已完成的周期计划不在日历上显示
                            continue;
                        }
                        else
                        {
                            dayInfoDict[date].PlanCount++;
                            if (dayInfoDict[date].PlanTitles.Count < 3)
                            {
                                dayInfoDict[date].PlanTitles.Add($"🔄 {plan.Title}");
                            }
                        }
                    }
                }
            }

            // 更新日历控件
            EnhancedCalendarControl.UpdateDayInfoBatch(dayInfoDict);
        }

        #endregion

        #region 数据加载

        /// <summary>
        /// 加载今日记录
        /// </summary>
        private void LoadTodayRecords()
        {
            // 记录当前视图日期
            _currentViewDate = DateTime.Today;
            
            var records = _recordService.GetTodayRecords();
            
            // 为所有记录设置上下文日期（用于周期计划的完成状态显示）
            foreach (var record in records)
            {
                record.ContextDate = DateTime.Today;
            }
            
            UpdateRecordsList(records, "今日记录", DateTime.Today.ToString("yyyy年MM月dd日 dddd"));
        }

        /// <summary>
        /// 加载指定日期的记录
        /// </summary>
        private void LoadRecordsByDate(DateTime date)
        {
            // 记录当前视图日期
            _currentViewDate = date;
            
            var records = _recordService.GetRecordsByDate(date);
            
            // 为所有记录设置上下文日期（用于周期计划的完成状态显示）
            foreach (var record in records)
            {
                record.ContextDate = date;
            }
            
            var dateStr = date.Date == DateTime.Today ? "今日记录" : date.ToString("MM月dd日");
            UpdateRecordsList(records, dateStr, date.ToString("yyyy年MM月dd日 dddd"));
        }

        /// <summary>
        /// 加载本周记录
        /// </summary>
        private void LoadWeekRecords()
        {
            // 计算本周的起止日期（周一到周日）
            var today = DateTime.Today;
            var dayOfWeek = (int)today.DayOfWeek;
            var monday = today.AddDays(dayOfWeek == 0 ? -6 : 1 - dayOfWeek);
            
            // 显示周视图
            ShowWeekView(monday);
        }

        /// <summary>
        /// 显示周视图
        /// </summary>
        private void ShowWeekView(DateTime startOfWeek)
        {
            // 隐藏普通列表、分组视图和月视图，显示周视图
            RecordsList.Visibility = Visibility.Collapsed;
            GroupedRecordsPanel.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Collapsed;
            MonthViewPanel.Visibility = Visibility.Collapsed;
            WeekViewPanel.Visibility = Visibility.Visible;

            // 更新标题
            var endOfWeek = startOfWeek.AddDays(6);
            DateHeader.Text = "本周记录";
            DateSubHeader.Text = $"{startOfWeek:MM月dd日} - {endOfWeek:MM月dd日}";

            // 清除并重新生成周视图内容
            WeekViewGrid.Children.Clear();
            
            var dayNames = new[] { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            
            for (int i = 0; i < 7; i++)
            {
                var date = startOfWeek.AddDays(i);
                var dayRecords = _recordService.GetRecordsByDate(date)
                    .OrderByDescending(r => r.IsImportant)  // 重要记录在前
                    .ThenByDescending(r => r.CreatedAt)
                    .ToList();
                
                // 为记录设置上下文日期
                foreach (var record in dayRecords)
                {
                    record.ContextDate = date;
                }
                
                // 创建该天的列
                var dayColumn = CreateWeekDayColumn(date, dayNames[i], dayRecords);
                Grid.SetColumn(dayColumn, i);
                WeekViewGrid.Children.Add(dayColumn);
            }
        }

        /// <summary>
        /// 创建周视图中的一天列
        /// </summary>
        private Border CreateWeekDayColumn(DateTime date, string dayName, List<Record> records)
        {
            var isToday = date.Date == DateTime.Today;
            
            var border = new Border
            {
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E5E7EB")),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Margin = new Thickness(0),
                MinWidth = 140
            };

            var stackPanel = new StackPanel { Margin = new Thickness(8) };

            // 日期头部
            var headerBorder = new Border
            {
                Background = isToday ? 
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EFF6FF")) : 
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F9FAFB")),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var headerStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            
            var dayNameText = new TextBlock
            {
                Text = dayName,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = isToday ? 
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B82F6")) : 
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6B7280")),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var dateText = new TextBlock
            {
                Text = date.ToString("MM/dd"),
                FontSize = 14,
                FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal,
                Foreground = isToday ? 
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B82F6")) : 
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1F2937")),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            headerStack.Children.Add(dayNameText);
            headerStack.Children.Add(dateText);
            headerBorder.Child = headerStack;
            stackPanel.Children.Add(headerBorder);

            // 记录数量
            var countText = new TextBlock
            {
                Text = $"{records.Count} 条记录",
                FontSize = 11,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            };
            stackPanel.Children.Add(countText);

            // 记录列表
            var scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            var recordsPanel = new StackPanel();
            
            foreach (var record in records)
            {
                var card = CreateWeekRecordCard(record, date);
                recordsPanel.Children.Add(card);
            }

            if (records.Count == 0)
            {
                var emptyText = new TextBlock
                {
                    Text = "无记录",
                    FontSize = 12,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D1D5DB")),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0)
                };
                recordsPanel.Children.Add(emptyText);
            }

            scrollViewer.Content = recordsPanel;
            stackPanel.Children.Add(scrollViewer);

            border.Child = stackPanel;
            return border;
        }

        /// <summary>
        /// 创建周视图中的记录卡片
        /// </summary>
        private Border CreateWeekRecordCard(Record record, DateTime contextDate)
        {
            var typeColor = record.Type switch
            {
                RecordType.Todo => "#FF6B6B",
                RecordType.Plan => "#DDA0DD",
                RecordType.Note => "#4ECDC4",
                RecordType.Done => "#95E1A3",
                RecordType.Ignored => "#9CA3AF",
                _ => "#999999"
            };

            // 检查是否是已完成的周期计划
            var isRecurringPlan = record.Type == RecordType.Plan && record.Recurrence != null && record.Recurrence.Type != RecurrenceType.None;
            var isCompleted = isRecurringPlan ? record.IsDateCompleted(contextDate) : record.Type == RecordType.Done;
            
            // 检查是否逾期
            var isOverdue = record.IsOverdue && !isCompleted && record.Type != RecordType.Done && record.Type != RecordType.Ignored;

            // 重要记录使用特殊边框
            var borderColor = record.IsImportant ? "#F59E0B" : (isOverdue ? "#EF4444" : "#E5E7EB");
            var bgColor = record.IsImportant ? "#FFFBEB" : (isOverdue ? "#FEF2F2" : "#FFFFFF");

            var card = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgColor)),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(borderColor)),
                BorderThickness = new Thickness(record.IsImportant ? 1.5 : 1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand,
                Tag = record
            };

            // 添加点击事件
            card.MouseLeftButtonUp += (s, e) =>
            {
                ShowEditPanel();
                LoadRecordToEditor(record);
            };

            var contentStack = new StackPanel();

            // 标题行（带颜色条和勾选状态）
            var titleGrid = new Grid();
            titleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
            titleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            titleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            titleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var colorBar = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(typeColor)),
                CornerRadius = new CornerRadius(1.5),
                Width = 3
            };
            Grid.SetColumn(colorBar, 0);

            // 确定标题颜色：逾期用红色，已完成用灰色，其他用默认
            var titleColor = isOverdue ? "#EF4444" : (isCompleted ? "#9CA3AF" : "#374151");
            
            var titleText = new TextBlock
            {
                Text = (isCompleted ? "✓ " : "") + record.Title,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(titleColor)),
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextDecorations = isCompleted ? TextDecorations.Strikethrough : null
            };
            Grid.SetColumn(titleText, 2);

            titleGrid.Children.Add(colorBar);
            titleGrid.Children.Add(titleText);

            // 重要标记
            if (record.IsImportant)
            {
                var starText = new TextBlock
                {
                    Text = "⭐",
                    FontSize = 10,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 0, 0)
                };
                Grid.SetColumn(starText, 3);
                titleGrid.Children.Add(starText);
            }

            contentStack.Children.Add(titleGrid);

            // 标签行：周期、逾期等
            var tagsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
            var hasTags = false;

            // 周期计划显示🔄标记
            if (isRecurringPlan && !isCompleted)
            {
                var recurringText = new TextBlock
                {
                    Text = "🔄 周期",
                    FontSize = 10,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A78BFA")),
                    Margin = new Thickness(0, 0, 6, 0)
                };
                tagsPanel.Children.Add(recurringText);
                hasTags = true;
            }

            // 逾期标记
            if (isOverdue)
            {
                var overdueTag = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2")),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(4, 1, 4, 1),
                    Margin = new Thickness(0, 0, 4, 0)
                };
                var overdueText = new TextBlock
                {
                    Text = "逾期",
                    FontSize = 9,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"))
                };
                overdueTag.Child = overdueText;
                tagsPanel.Children.Add(overdueTag);
                hasTags = true;
            }

            if (hasTags)
            {
                contentStack.Children.Add(tagsPanel);
            }

            card.Child = contentStack;
            return card;
        }

        /// <summary>
        /// 隐藏周视图，显示普通列表
        /// </summary>
        private void HideWeekView()
        {
            WeekViewPanel.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// 隐藏月视图
        /// </summary>
        private void HideMonthView()
        {
            MonthViewPanel.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// 加载本月记录
        /// </summary>
        private void LoadMonthRecords()
        {
            ShowMonthView();
        }

        /// <summary>
        /// 显示月视图
        /// </summary>
        private void ShowMonthView()
        {
            // 隐藏普通列表、分组视图和周视图
            RecordsList.Visibility = Visibility.Collapsed;
            GroupedRecordsPanel.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Collapsed;
            WeekViewPanel.Visibility = Visibility.Collapsed;
            MonthViewPanel.Visibility = Visibility.Visible;

            // 获取当月信息
            var today = DateTime.Today;
            var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);

            // 更新标题
            DateHeader.Text = "本月记录";
            DateSubHeader.Text = $"{today.Year}年{today.Month}月";

            // 清除并重新生成月视图
            MonthViewGrid.Children.Clear();
            MonthViewGrid.RowDefinitions.Clear();
            MonthViewGrid.ColumnDefinitions.Clear();

            // 创建7列（周一到周日）
            for (int i = 0; i < 7; i++)
            {
                MonthViewGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            // 添加表头行
            MonthViewGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var dayNames = new[] { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            for (int i = 0; i < 7; i++)
            {
                var headerText = new TextBlock
                {
                    Text = dayNames[i],
                    FontSize = 12,
                    FontWeight = FontWeights.Medium,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6B7280")),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 8, 0, 8)
                };
                Grid.SetRow(headerText, 0);
                Grid.SetColumn(headerText, i);
                MonthViewGrid.Children.Add(headerText);
            }

            // 计算第一天是周几（0=周日，需要转换为周一开始）
            var firstDayOfWeek = (int)firstDayOfMonth.DayOfWeek;
            var startOffset = firstDayOfWeek == 0 ? 6 : firstDayOfWeek - 1; // 转换为周一=0

            // 计算需要的行数
            var totalCells = startOffset + daysInMonth;
            var rowCount = (int)Math.Ceiling(totalCells / 7.0);

            // 添加日期行
            for (int i = 0; i < rowCount; i++)
            {
                MonthViewGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, MinHeight = 120 });
            }

            // 填充日期格子
            for (int day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(today.Year, today.Month, day);
                var cellIndex = startOffset + day - 1;
                var row = cellIndex / 7 + 1; // +1 因为第0行是表头
                var col = cellIndex % 7;

                var dayRecords = _recordService.GetRecordsByDate(date)
                    .OrderByDescending(r => r.IsImportant)  // 重要记录在前
                    .ThenByDescending(r => r.CreatedAt)
                    .ToList();
                
                // 为记录设置上下文日期
                foreach (var record in dayRecords)
                {
                    record.ContextDate = date;
                }

                var dayCell = CreateMonthDayCell(date, dayRecords);
                Grid.SetRow(dayCell, row);
                Grid.SetColumn(dayCell, col);
                MonthViewGrid.Children.Add(dayCell);
            }
        }

        /// <summary>
        /// 创建月视图中的日期格子
        /// </summary>
        private Border CreateMonthDayCell(DateTime date, List<Record> records)
        {
            var isToday = date.Date == DateTime.Today;

            var border = new Border
            {
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E5E7EB")),
                BorderThickness = new Thickness(0, 0, 1, 1),
                Margin = new Thickness(0),
                Background = isToday ?
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F9FF")) :
                    new SolidColorBrush(Colors.White),
                MinHeight = 110,
                Cursor = Cursors.Hand
            };

            // 点击格子时加载该日期的记录
            border.MouseLeftButtonUp += (s, e) =>
            {
                LoadRecordsByDate(date);
            };

            var stackPanel = new StackPanel { Margin = new Thickness(8) };

            // 日期头部 - 模仿周视图样式
            var headerBorder = new Border
            {
                Background = isToday ?
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EFF6FF")) :
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F9FAFB")),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 0, 0, 6)
            };

            var headerStack = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };

            var dateNum = new TextBlock
            {
                Text = date.Day.ToString(),
                FontSize = 14,
                FontWeight = isToday ? FontWeights.Bold : FontWeights.Medium,
                Foreground = isToday ?
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B82F6")) :
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1F2937")),
                VerticalAlignment = VerticalAlignment.Center
            };
            headerStack.Children.Add(dateNum);

            // 记录数量徽章
            if (records.Count > 0)
            {
                var countText = new TextBlock
                {
                    Text = $" · {records.Count}条",
                    FontSize = 11,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")),
                    VerticalAlignment = VerticalAlignment.Center
                };
                headerStack.Children.Add(countText);
            }

            headerBorder.Child = headerStack;
            stackPanel.Children.Add(headerBorder);

            // 记录预览（最多显示3条）
            var previewRecords = records.Take(3).ToList();
            foreach (var record in previewRecords)
            {
                var recordPreview = CreateMonthRecordPreview(record, date);
                stackPanel.Children.Add(recordPreview);
            }

            // 如果还有更多记录
            if (records.Count > 3)
            {
                var moreText = new TextBlock
                {
                    Text = $"+{records.Count - 3} 更多...",
                    FontSize = 10,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")),
                    Margin = new Thickness(0, 4, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                stackPanel.Children.Add(moreText);
            }

            // 没有记录时显示提示
            if (records.Count == 0)
            {
                var emptyText = new TextBlock
                {
                    Text = "无记录",
                    FontSize = 11,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D1D5DB")),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 8, 0, 0)
                };
                stackPanel.Children.Add(emptyText);
            }

            border.Child = stackPanel;
            return border;
        }

        /// <summary>
        /// 创建月视图中的记录预览条
        /// </summary>
        private Border CreateMonthRecordPreview(Record record, DateTime contextDate)
        {
            var typeColor = record.Type switch
            {
                RecordType.Todo => "#FF6B6B",
                RecordType.Plan => "#DDA0DD",
                RecordType.Note => "#4ECDC4",
                RecordType.Done => "#95E1A3",
                RecordType.Ignored => "#9CA3AF",
                _ => "#999999"
            };

            // 检查是否是已完成的周期计划
            var isRecurringPlan = record.Type == RecordType.Plan && record.Recurrence != null && record.Recurrence.Type != RecurrenceType.None;
            var isCompleted = isRecurringPlan ? record.IsDateCompleted(contextDate) : record.Type == RecordType.Done;
            
            // 检查是否逾期
            var isOverdue = record.IsOverdue && !isCompleted && record.Type != RecordType.Done && record.Type != RecordType.Ignored;

            // 重要记录和逾期记录使用特殊样式
            var borderColor = record.IsImportant ? "#F59E0B" : (isOverdue ? "#EF4444" : "#E5E7EB");
            var bgColor = record.IsImportant ? "#FFFBEB" : (isOverdue ? "#FEF2F2" : "#FFFFFF");

            var card = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgColor)),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(borderColor)),
                BorderThickness = new Thickness(record.IsImportant ? 1.5 : 1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 0, 0, 4)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // 颜色条
            var colorBar = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(typeColor)),
                CornerRadius = new CornerRadius(1.5),
                Width = 3
            };
            Grid.SetColumn(colorBar, 0);
            grid.Children.Add(colorBar);

            // 确定标题颜色：逾期用红色，已完成用灰色，其他用默认
            var titleColor = isOverdue ? "#EF4444" : (isCompleted ? "#9CA3AF" : "#374151");
            
            // 构建标题前缀
            var prefix = "";
            if (isCompleted) prefix = "✓ ";
            else if (isOverdue) prefix = "⚠ ";

            var titleText = new TextBlock
            {
                Text = prefix + record.Title,
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(titleColor)),
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextDecorations = isCompleted ? TextDecorations.Strikethrough : null,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(titleText, 2);
            grid.Children.Add(titleText);

            // 右侧图标：重要标记
            if (record.IsImportant)
            {
                var starText = new TextBlock
                {
                    Text = "⭐",
                    FontSize = 9,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(2, 0, 0, 0)
                };
                Grid.SetColumn(starText, 3);
                grid.Children.Add(starText);
            }

            card.Child = grid;
            return card;
        }

        /// <summary>
        /// 加载所有记录
        /// </summary>
        private void LoadAllRecords()
        {
            var records = _recordService.GetAllRecords();
            UpdateRecordsList(records, "全部记录", $"共 {records.Count} 条记录");
        }

        /// <summary>
        /// 按类型加载记录
        /// </summary>
        private void LoadRecordsByType(RecordType type)
        {
            var records = _recordService.GetRecordsByType(type);
            var typeName = type switch
            {
                RecordType.Todo => "待办事项",
                RecordType.Note => "笔记",
                RecordType.Done => "已完成",
                RecordType.Plan => "计划",
                _ => "记录"
            };
            UpdateRecordsList(records, typeName, $"共 {records.Count} 条");
        }

        /// <summary>
        /// 搜索记录
        /// </summary>
        private void SearchRecords(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                LoadTodayRecords();
                return;
            }

            var records = _recordService.SearchRecords(keyword);
            UpdateRecordsList(records, "搜索结果", $"找到 {records.Count} 条相关记录");
        }

        /// <summary>
        /// 更新记录列表
        /// </summary>
        private void UpdateRecordsList(List<Record> records, string header, string subHeader)
        {
            // 隐藏周视图和月视图
            HideWeekView();
            HideMonthView();
            
            // 为没有设置 ContextDate 的记录设置默认值（使用记录自己的日期）
            foreach (var record in records)
            {
                if (!record.ContextDate.HasValue)
                {
                    record.ContextDate = record.RecordDate.Date;
                }
            }

            DateHeader.Text = header;
            DateSubHeader.Text = subHeader;

            // 显示/隐藏空状态
            EmptyState.Visibility = records.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            GroupedRecordsPanel.Visibility = records.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            RecordsList.Visibility = Visibility.Collapsed;

            // 生成分组视图
            GenerateGroupedRecordsView(records);
        }

        // 存储分组展开状态
        private Dictionary<RecordType, bool> _groupExpandedStates = new Dictionary<RecordType, bool>
        {
            { RecordType.Todo, true },
            { RecordType.Plan, true },
            { RecordType.Note, true },
            { RecordType.Done, false },
            { RecordType.Ignored, false }
        };

        /// <summary>
        /// 生成分组记录视图
        /// </summary>
        private void GenerateGroupedRecordsView(List<Record> records)
        {
            GroupedRecordsContainer.Children.Clear();

            // 先将已完成的计划移动到"已完成"类别
            var processedRecords = new List<Record>();
            var completedPlanRecords = new List<Record>();
            
            foreach (var record in records)
            {
                if (record.Type == RecordType.Plan && IsRecordCompleted(record))
                {
                    // 已完成的计划放入已完成列表
                    completedPlanRecords.Add(record);
                }
                else
                {
                    processedRecords.Add(record);
                }
            }

            // 基础分组顺序：待办 -> 计划 -> 已完成 -> 已忽略 -> 笔记（笔记总是最后）
            var baseOrder = new[] { RecordType.Todo, RecordType.Plan, RecordType.Done, RecordType.Ignored };
            
            // 分离出有未完成记录的分组和全部已完成的分组
            var activeGroups = new List<(RecordType type, List<Record> records)>();
            var allCompletedGroups = new List<(RecordType type, List<Record> records)>();
            
            foreach (var type in baseOrder)
            {
                List<Record> groupRecords;
                
                if (type == RecordType.Done)
                {
                    // 已完成分组包含：原本的Done记录 + 已完成的计划
                    groupRecords = processedRecords
                        .Where(r => r.Type == type)
                        .Concat(completedPlanRecords)
                        .ToList();
                }
                else
                {
                    groupRecords = processedRecords
                        .Where(r => r.Type == type)
                        .ToList();
                }

                if (groupRecords.Count == 0) continue;

                // 检查是否所有记录都已完成
                var allCompleted = groupRecords.All(r => IsRecordCompleted(r));
                
                // 分组内排序：重要优先，未完成优先，然后按SortOrder，最后按创建时间
                var sortedRecords = groupRecords
                    .OrderByDescending(r => r.IsImportant)
                    .ThenBy(r => IsRecordCompleted(r))  // 未完成的在前
                    .ThenBy(r => r.SortOrder)           // 按手动排序
                    .ThenByDescending(r => r.CreatedAt)
                    .ToList();

                if (allCompleted)
                    allCompletedGroups.Add((type, sortedRecords));
                else
                    activeGroups.Add((type, sortedRecords));
            }
            
            // 先添加有未完成记录的分组
            foreach (var (type, groupRecords) in activeGroups)
            {
                var groupPanel = CreateRecordGroup(type, groupRecords);
                GroupedRecordsContainer.Children.Add(groupPanel);
            }
            
            // 再添加全部已完成的分组
            foreach (var (type, groupRecords) in allCompletedGroups)
            {
                var groupPanel = CreateRecordGroup(type, groupRecords);
                GroupedRecordsContainer.Children.Add(groupPanel);
            }
            
            // 最后添加笔记（笔记总是在最后）
            var noteRecords = processedRecords
                .Where(r => r.Type == RecordType.Note)
                .OrderByDescending(r => r.IsImportant)
                .ThenByDescending(r => r.CreatedAt)
                .ToList();
            
            if (noteRecords.Count > 0)
            {
                var notePanel = CreateRecordGroup(RecordType.Note, noteRecords);
                GroupedRecordsContainer.Children.Add(notePanel);
            }
        }

        /// <summary>
        /// 判断记录是否已完成
        /// </summary>
        private bool IsRecordCompleted(Record record)
        {
            var contextDate = record.ContextDate ?? record.RecordDate.Date;
            var isRecurringPlan = record.Type == RecordType.Plan && record.Recurrence != null && record.Recurrence.Type != RecurrenceType.None;
            return isRecurringPlan ? record.IsDateCompleted(contextDate) : (record.Type == RecordType.Done || record.Type == RecordType.Ignored);
        }

        /// <summary>
        /// 创建记录分组
        /// </summary>
        private Border CreateRecordGroup(RecordType type, List<Record> records)
        {
            // 使用更柔和的配色方案
            var (typeName, typeColor, headerBg, typeIcon) = type switch
            {
                RecordType.Todo => ("待办事项", "#F87171", "#FEF2F2", "○"),
                RecordType.Plan => ("计划", "#8B5CF6", "#FAF5FF", "◇"),
                RecordType.Note => ("笔记", "#0EA5E9", "#F0F9FF", "≡"),
                RecordType.Done => ("已完成", "#10B981", "#F0FDF4", "✓"),
                RecordType.Ignored => ("已忽略", "#9CA3AF", "#F9FAFB", "—"),
                _ => ("其他", "#6B7280", "#F9FAFB", "•")
            };

            var groupBorder = new Border
            {
                Background = new SolidColorBrush(Colors.White),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 0, 10),
                Padding = new Thickness(0),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E5E7EB")),
                BorderThickness = new Thickness(1)
            };

            var mainStack = new StackPanel();

            // 分组头部（可点击折叠）- 使用柔和背景
            var headerBorder = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(headerBg)),
                CornerRadius = new CornerRadius(10, 10, 0, 0),
                Padding = new Thickness(14, 10, 14, 10),
                Cursor = Cursors.Hand,
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E5E7EB")),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // 图标（使用简洁符号）
            var iconText = new TextBlock
            {
                Text = typeIcon,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(typeColor)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(iconText, 0);

            // 类型名称
            var titleText = new TextBlock
            {
                Text = typeName,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#374151")),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(titleText, 1);

            // 数量徽章 - 使用柔和样式
            var countText = new TextBlock
            {
                Text = records.Count.ToString(),
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(typeColor)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(countText, 2);

            // 展开/折叠箭头
            var isExpanded = _groupExpandedStates.GetValueOrDefault(type, true);
            var arrowText = new TextBlock
            {
                Text = isExpanded ? "∨" : "›",
                FontSize = 14,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(arrowText, 3);

            headerGrid.Children.Add(iconText);
            headerGrid.Children.Add(titleText);
            headerGrid.Children.Add(countText);
            headerGrid.Children.Add(arrowText);
            headerBorder.Child = headerGrid;

            // 记录内容区域 - 使用ListBox支持拖拽排序
            var contentListBox = new ListBox
            {
                Visibility = isExpanded ? Visibility.Visible : Visibility.Collapsed,
                Margin = new Thickness(10, 6, 10, 10),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Tag = type  // 存储类型用于验证拖拽
            };
            
            // 禁用 ListBox 内部 ScrollViewer
            ScrollViewer.SetHorizontalScrollBarVisibility(contentListBox, ScrollBarVisibility.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(contentListBox, ScrollBarVisibility.Disabled);
            
            // 设置ItemContainerStyle - 移除默认的蓝色选中效果
            var itemStyle = new Style(typeof(ListBoxItem));
            itemStyle.Setters.Add(new Setter(ListBoxItem.PaddingProperty, new Thickness(0)));
            itemStyle.Setters.Add(new Setter(ListBoxItem.MarginProperty, new Thickness(0)));
            itemStyle.Setters.Add(new Setter(ListBoxItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
            itemStyle.Setters.Add(new Setter(ListBoxItem.BackgroundProperty, Brushes.Transparent));
            itemStyle.Setters.Add(new Setter(ListBoxItem.BorderThicknessProperty, new Thickness(0)));
            
            // 设置控件模板，完全移除选中高亮
            var template = new ControlTemplate(typeof(ListBoxItem));
            var contentPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            contentPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            contentPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            template.VisualTree = contentPresenter;
            itemStyle.Setters.Add(new Setter(ListBoxItem.TemplateProperty, template));
            
            contentListBox.ItemContainerStyle = itemStyle;

            // 添加手动拖拽事件
            contentListBox.PreviewMouseLeftButtonDown += RecordListBox_PreviewMouseLeftButtonDown;
            contentListBox.PreviewMouseMove += RecordListBox_PreviewMouseMove;
            contentListBox.PreviewMouseLeftButtonUp += RecordListBox_PreviewMouseLeftButtonUp;

            foreach (var record in records)
            {
                var recordCard = CreateGroupedRecordCard(record);
                recordCard.Tag = record;  // 存储Record引用
                contentListBox.Items.Add(recordCard);
            }

            // 点击头部切换展开状态
            headerBorder.MouseLeftButtonUp += (s, e) =>
            {
                var newState = contentListBox.Visibility != Visibility.Visible;
                contentListBox.Visibility = newState ? Visibility.Visible : Visibility.Collapsed;
                arrowText.Text = newState ? "∨" : "›";
                _groupExpandedStates[type] = newState;
                
                // 更新圆角和边框
                if (newState)
                {
                    headerBorder.CornerRadius = new CornerRadius(10, 10, 0, 0);
                    headerBorder.BorderThickness = new Thickness(0, 0, 0, 1);
                }
                else
                {
                    headerBorder.CornerRadius = new CornerRadius(10);
                    headerBorder.BorderThickness = new Thickness(0);
                }
            };

            // 如果折叠状态，调整头部圆角和边框
            if (!isExpanded)
            {
                headerBorder.CornerRadius = new CornerRadius(10);
                headerBorder.BorderThickness = new Thickness(0);
            }

            mainStack.Children.Add(headerBorder);
            mainStack.Children.Add(contentListBox);
            groupBorder.Child = mainStack;

            return groupBorder;
        }

        /// <summary>
        /// 创建分组视图中的记录卡片
        /// </summary>
        private Border CreateGroupedRecordCard(Record record)
        {
            // 使用更柔和的类型颜色
            var typeColor = record.Type switch
            {
                RecordType.Todo => "#F87171",
                RecordType.Plan => "#8B5CF6",
                RecordType.Note => "#0EA5E9",
                RecordType.Done => "#10B981",
                RecordType.Ignored => "#9CA3AF",
                _ => "#6B7280"
            };

            var contextDate = record.ContextDate ?? record.RecordDate.Date;
            var isRecurringPlan = record.Type == RecordType.Plan && record.Recurrence != null && record.Recurrence.Type != RecurrenceType.None;
            var isCompleted = isRecurringPlan ? record.IsDateCompleted(contextDate) : record.Type == RecordType.Done;
            var isOverdue = record.IsOverdue && !isCompleted && record.Type != RecordType.Done && record.Type != RecordType.Ignored;

            // 根据状态设置样式 - 更柔和的配色
            var borderColor = record.IsImportant ? "#FCD34D" : (isOverdue ? "#FCA5A5" : "#F3F4F6");
            var bgColor = record.IsImportant ? "#FEFCE8" : (isOverdue ? "#FEF2F2" : "#FAFAFA");

            var card = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgColor)),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(borderColor)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand
            };

            card.MouseLeftButtonUp += (s, e) =>
            {
                ShowEditPanel();
                LoadRecordToEditor(record);
            };

            var mainGrid = new Grid();
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // 勾选框（笔记不显示）
            if (record.Type != RecordType.Note)
            {
                var checkBox = new CheckBox
                {
                    IsChecked = isCompleted,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 2, 8, 0),
                    Tag = record
                };
                checkBox.LayoutTransform = new ScaleTransform(1.0, 1.0);
                checkBox.Click += RecordCheckBox_Click;
                Grid.SetColumn(checkBox, 0);
                mainGrid.Children.Add(checkBox);
            }

            // 颜色条
            var colorBar = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(typeColor)),
                CornerRadius = new CornerRadius(2),
                Width = 3,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(colorBar, 1);
            mainGrid.Children.Add(colorBar);

            // 内容区
            var contentStack = new StackPanel();
            Grid.SetColumn(contentStack, 2);

            // 标题行
            var titleStack = new StackPanel { Orientation = Orientation.Horizontal };
            
            // 重要标签 - 使用柔和样式
            if (record.IsImportant)
            {
                var importantBadge = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7")),
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B")),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(4, 1, 4, 1),
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                importantBadge.Child = new TextBlock
                {
                    Text = "重要",
                    FontSize = 9,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B45309")),
                    FontWeight = FontWeights.Medium
                };
                titleStack.Children.Add(importantBadge);
            }

            // 标题
            var titleColor = isOverdue ? "#DC2626" : (isCompleted ? "#9CA3AF" : "#374151");
            var titleText = new TextBlock
            {
                Text = record.Title,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(titleColor)),
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextDecorations = isCompleted ? TextDecorations.Strikethrough : null
            };
            titleStack.Children.Add(titleText);

            // 逾期标签 - 使用柔和样式
            if (isOverdue)
            {
                var overdueBadge = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2")),
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444")),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(4, 1, 4, 1),
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                overdueBadge.Child = new TextBlock
                {
                    Text = "逾期",
                    FontSize = 9,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626")),
                    FontWeight = FontWeights.Medium
                };
                titleStack.Children.Add(overdueBadge);
            }

            // 子任务进度
            if (record.SubTasks != null && record.SubTasks.Count > 0)
            {
                var progressText = new TextBlock
                {
                    Text = $"[{record.CompletedSubTaskCount}/{record.SubTasks.Count}]",
                    FontSize = 11,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888888")),
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                titleStack.Children.Add(progressText);
            }

            contentStack.Children.Add(titleStack);

            // 内容预览
            if (!string.IsNullOrEmpty(record.Content))
            {
                var contentText = new TextBlock
                {
                    Text = record.Content,
                    FontSize = 12,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isOverdue ? "#EF4444" : "#666666")),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxHeight = 32,
                    Margin = new Thickness(0, 3, 0, 0)
                };
                contentStack.Children.Add(contentText);
            }

            // 日期信息
            var dateStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            var dateText = new TextBlock
            {
                Text = $"{record.RecordDate:MM-dd} · {record.CreatedAt:HH:mm}",
                FontSize = 10,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#999999"))
            };
            dateStack.Children.Add(dateText);

            // 周期标记
            if (isRecurringPlan)
            {
                var recurringText = new TextBlock
                {
                    Text = " · 🔄 周期",
                    FontSize = 10,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A78BFA"))
                };
                dateStack.Children.Add(recurringText);
            }

            contentStack.Children.Add(dateStack);
            mainGrid.Children.Add(contentStack);

            // 右侧菜单按钮
            var menuButton = new Button
            {
                Content = "⋮",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Background = new SolidColorBrush(Colors.Transparent),
                BorderThickness = new Thickness(0),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888888")),
                Cursor = Cursors.Hand,
                Padding = new Thickness(8, 4, 8, 4),
                VerticalAlignment = VerticalAlignment.Top,
                Tag = record
            };
            menuButton.Click += RecordMenuButton_Click;
            
            var contextMenu = new ContextMenu { Style = (Style)FindResource("ModernContextMenu") };
            var markImportantItem = new MenuItem { Header = "⭐ 标记为重要", Style = (Style)FindResource("ModernMenuItem"), Tag = record };
            markImportantItem.Click += MarkImportant_Click;
            var unmarkImportantItem = new MenuItem { Header = "☆ 取消重要", Style = (Style)FindResource("ModernMenuItem"), Tag = record };
            unmarkImportantItem.Click += UnmarkImportant_Click;
            var separator = new Separator { Style = (Style)FindResource("ModernMenuSeparator") };
            var ignoreItem = new MenuItem { Header = "🚫 忽略此任务", Style = (Style)FindResource("ModernMenuItem"), Tag = record };
            ignoreItem.Click += MarkIgnoredFromMenu_Click;
            
            contextMenu.Items.Add(markImportantItem);
            contextMenu.Items.Add(unmarkImportantItem);
            contextMenu.Items.Add(separator);
            contextMenu.Items.Add(ignoreItem);
            menuButton.ContextMenu = contextMenu;

            Grid.SetColumn(menuButton, 3);
            mainGrid.Children.Add(menuButton);

            card.Child = mainGrid;
            return card;
        }

        #endregion

        #region UI事件处理

        /// <summary>
        /// 记录列表选择改变
        /// </summary>
        private void RecordsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RecordsList.SelectedItem is Record record)
            {
                ShowEditPanel();
                LoadRecordToEditor(record);
            }
        }

        /// <summary>
        /// 搜索框文本改变
        /// </summary>
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            SearchRecords(SearchBox.Text);
        }

        /// <summary>
        /// 新建记录按钮
        /// </summary>
        private void NewRecord_Click(object sender, RoutedEventArgs e)
        {
            ShowEditPanel();
            StartNewRecord();
        }

        /// <summary>
        /// 显示编辑面板
        /// </summary>
        private void ShowEditPanel()
        {
            EditPanelColumn.Width = new GridLength(350);
            EditPanelBorder.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// 隐藏编辑面板
        /// </summary>
        private void HideEditPanel()
        {
            EditPanelColumn.Width = new GridLength(0);
            EditPanelBorder.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// 类型选择改变事件
        /// </summary>
        private void TypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateTimeSettingPanelVisibility();
            UpdateRecurrencePanelVisibility();
            UpdateSubTasksPanelVisibility();
        }

        /// <summary>
        /// 更新时间设置面板可见性
        /// </summary>
        private void UpdateTimeSettingPanelVisibility()
        {
            if (TimeSettingPanel == null) return;
            
            // 待办事项（索引0）和计划（索引2）显示时间设置面板
            var selectedIndex = TypeComboBox.SelectedIndex;
            TimeSettingPanel.Visibility = (selectedIndex == 0 || selectedIndex == 2) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 更新周期设置面板可见性
        /// </summary>
        private void UpdateRecurrencePanelVisibility()
        {
            if (RecurrencePanel == null) return;
            
            // 只有计划（索引2）显示周期设置面板
            RecurrencePanel.Visibility = TypeComboBox.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 更新子任务面板可见性
        /// </summary>
        private void UpdateSubTasksPanelVisibility()
        {
            if (SubTasksPanel == null) return;
            
            // 待办事项（索引0）和计划（索引2）显示子任务面板
            var selectedIndex = TypeComboBox.SelectedIndex;
            SubTasksPanel.Visibility = (selectedIndex == 0 || selectedIndex == 2) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 更新子任务列表显示
        /// </summary>
        private void UpdateSubTasksDisplay()
        {
            SubTasksList.ItemsSource = null;
            SubTasksList.ItemsSource = _currentSubTasks;
            
            if (_currentSubTasks.Count > 0)
            {
                var completed = _currentSubTasks.Count(s => s.IsCompleted);
                SubTasksCountText.Text = $"{completed}/{_currentSubTasks.Count} 已完成";
            }
            else
            {
                SubTasksCountText.Text = "";
            }
        }

        /// <summary>
        /// 添加子任务按钮点击
        /// </summary>
        private void AddSubTask_Click(object sender, RoutedEventArgs e)
        {
            AddNewSubTask();
        }

        /// <summary>
        /// 子任务输入框回车键
        /// </summary>
        private void NewSubTaskBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                AddNewSubTask();
            }
        }

        /// <summary>
        /// 添加新子任务
        /// </summary>
        private void AddNewSubTask()
        {
            var title = NewSubTaskBox.Text.Trim();
            if (string.IsNullOrEmpty(title)) return;

            var newId = _currentSubTasks.Count > 0 ? _currentSubTasks.Max(s => s.Id) + 1 : 1;
            _currentSubTasks.Add(new SubTask
            {
                Id = newId,
                Title = title,
                IsCompleted = false,
                CreatedAt = DateTime.Now
            });

            NewSubTaskBox.Text = string.Empty;
            UpdateSubTasksDisplay();
        }

        /// <summary>
        /// 子任务勾选框点击（编辑面板中）
        /// </summary>
        private void SubTaskCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox && checkBox.Tag is SubTask subTask)
            {
                subTask.IsCompleted = checkBox.IsChecked == true;
                if (subTask.IsCompleted)
                {
                    subTask.CompletedAt = DateTime.Now;
                }
                else
                {
                    subTask.CompletedAt = null;
                }
                UpdateSubTasksDisplay();
            }
        }

        /// <summary>
        /// 列表中子步骤勾选框点击（直接保存到数据库）
        /// </summary>
        private void ListSubTaskCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox && checkBox.Tag is SubTask subTask)
            {
                // 找到父级 Record
                var parent = FindParent<Border>(checkBox);
                if (parent?.DataContext is Record record)
                {
                    var isCompleted = checkBox.IsChecked == true;
                    var isRecurringPlan = record.Type == RecordType.Plan && record.Recurrence != null && record.Recurrence.Type != RecurrenceType.None;
                    // 使用记录的上下文日期，而不是日历选中的日期
                    var contextDate = record.ContextDate ?? record.RecordDate.Date;
                    
                    bool shouldAutoComplete = false;

                    if (isRecurringPlan)
                    {
                        // 周期性任务：保存到每日独立状态
                        record.SetSubTaskCompletedForDate(contextDate, subTask.Id.ToString(), isCompleted);
                        
                        // 检查当日是否所有子任务都完成了
                        var allCompleted = record.SubTasks.All(s => record.IsSubTaskCompletedForDate(contextDate, s.Id.ToString()));
                        if (allCompleted && record.SubTasks.Count > 0 && !record.IsDateCompleted(contextDate))
                        {
                            record.MarkDateCompleted(contextDate);
                            shouldAutoComplete = true;
                        }
                    }
                    else
                    {
                        // 普通任务：找到原始子任务对象并更新状态
                        // subTask 可能是 SubTasksForContext 返回的副本，需要找原始对象
                        var originalSubTask = record.SubTasks.FirstOrDefault(s => s.Id == subTask.Id);
                        if (originalSubTask != null)
                        {
                            originalSubTask.IsCompleted = isCompleted;
                            if (originalSubTask.IsCompleted)
                            {
                                originalSubTask.CompletedAt = DateTime.Now;
                            }
                            else
                            {
                                originalSubTask.CompletedAt = null;
                            }
                        }

                        // 检查是否所有子任务都完成了
                        if (record.AllSubTasksCompleted && record.SubTasks.Count > 0 && record.Type != RecordType.Done)
                        {
                            record.Type = RecordType.Done;
                            shouldAutoComplete = true;
                        }
                    }

                    // 保存到数据库
                    _recordService.UpdateRecord(record);
                    
                    // 只有当状态变为完成时才刷新列表，否则只刷新日历
                    if (shouldAutoComplete)
                    {
                        RefreshCurrentList();
                    }
                    else
                    {
                        // 只刷新日历，不刷新列表（保持展开状态）
                        LoadCalendarDayInfo(EnhancedCalendarControl.CurrentMonth);
                    }
                }
            }
        }

        /// <summary>
        /// 查找父级控件
        /// </summary>
        private T? FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            var parent = System.Windows.Media.VisualTreeHelper.GetParent(child);
            while (parent != null)
            {
                if (parent is T found)
                    return found;
                parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
            }
            return null;
        }

        /// <summary>
        /// 删除子任务按钮点击
        /// </summary>
        private void DeleteSubTask_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is SubTask subTask)
            {
                _currentSubTasks.Remove(subTask);
                UpdateSubTasksDisplay();
            }
        }

        /// <summary>
        /// 设置时间按钮点击
        /// </summary>
        private void SetTime_Click(object sender, RoutedEventArgs e)
        {
            var timeWindow = new TimeSettingWindow(_currentStartTime, _currentEndTime, _currentTimePeriods);
            timeWindow.Owner = this;
            
            if (timeWindow.ShowDialog() == true && timeWindow.Confirmed)
            {
                _currentTimePeriods = timeWindow.TimePeriods;
                _currentStartTime = timeWindow.StartDateTime;
                _currentEndTime = timeWindow.EndDateTime;
                UpdateTimeSettingDisplay();
            }
        }

        /// <summary>
        /// 更新时间设置显示
        /// </summary>
        private void UpdateTimeSettingDisplay()
        {
            if (_currentTimePeriods.Count > 0)
            {
                if (_currentTimePeriods.Count == 1)
                {
                    // 单个时间段
                    TimeSettingText.Text = _currentTimePeriods[0].DisplayText;
                }
                else
                {
                    // 多个时间段
                    TimeSettingText.Text = $"已设置 {_currentTimePeriods.Count} 个时间段";
                }
                TimeSettingText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33));
            }
            else if (_currentStartTime.HasValue && _currentEndTime.HasValue)
            {
                // 兼容旧数据
                var startStr = _currentStartTime.Value.ToString("MM/dd HH:mm");
                var endStr = _currentEndTime.Value.ToString("MM/dd HH:mm");
                
                if (_currentStartTime.Value.Date == _currentEndTime.Value.Date)
                {
                    TimeSettingText.Text = $"{_currentStartTime.Value:MM/dd} {_currentStartTime.Value:HH:mm} - {_currentEndTime.Value:HH:mm}";
                }
                else
                {
                    TimeSettingText.Text = $"{startStr} 至 {endStr}";
                }
                TimeSettingText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33));
            }
            else
            {
                TimeSettingText.Text = "未设置";
                TimeSettingText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x88, 0x88, 0x88));
            }
        }

        /// <summary>
        /// 设置周期按钮点击
        /// </summary>
        private void SetRecurrence_Click(object sender, RoutedEventArgs e)
        {
            var recurrenceWindow = new RecurrenceSettingWindow(_currentRecurrence);
            recurrenceWindow.Owner = this;
            
            if (recurrenceWindow.ShowDialog() == true && recurrenceWindow.Confirmed)
            {
                _currentRecurrence = recurrenceWindow.Result;
                UpdateRecurrenceDisplay();
            }
        }

        /// <summary>
        /// 更新周期设置显示
        /// </summary>
        private void UpdateRecurrenceDisplay()
        {
            if (_currentRecurrence != null && _currentRecurrence.Type != RecurrenceType.None)
            {
                RecurrenceText.Text = _currentRecurrence.DisplayText;
                RecurrenceText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x33, 0x33, 0x33));
            }
            else
            {
                RecurrenceText.Text = "不重复";
                RecurrenceText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x88, 0x88, 0x88));
            }
        }

        /// <summary>
        /// 保存记录按钮
        /// </summary>
        private void SaveRecord_Click(object sender, RoutedEventArgs e)
        {
            SaveCurrentRecord();
        }

        /// <summary>
        /// 取消编辑按钮
        /// </summary>
        private void CancelEdit_Click(object sender, RoutedEventArgs e)
        {
            ClearEditor();
        }

        /// <summary>
        /// 记录勾选框点击事件
        /// </summary>
        /// <summary>
        /// 三点菜单按钮点击 - 显示上下文菜单
        /// </summary>
        private void RecordMenuButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                e.Handled = true;
                if (button.ContextMenu != null)
                {
                    // 设置菜单项的 Tag 为当前记录
                    var record = button.Tag as Record;
                    foreach (var item in button.ContextMenu.Items)
                    {
                        if (item is MenuItem menuItem)
                        {
                            menuItem.Tag = record;
                            var header = menuItem.Header?.ToString() ?? "";
                            
                            // 根据当前状态显示/隐藏菜单项
                            if (header.Contains("标记为重要"))
                            {
                                menuItem.Visibility = (record != null && !record.IsImportant) ? Visibility.Visible : Visibility.Collapsed;
                            }
                            else if (header.Contains("取消重要"))
                            {
                                menuItem.Visibility = (record != null && record.IsImportant) ? Visibility.Visible : Visibility.Collapsed;
                            }
                            else if (header.Contains("忽略此任务"))
                            {
                                // 只有待办和计划可以忽略
                                menuItem.Visibility = (record != null && (record.Type == RecordType.Todo || record.Type == RecordType.Plan)) 
                                    ? Visibility.Visible : Visibility.Collapsed;
                            }
                        }
                    }
                    button.ContextMenu.PlacementTarget = button;
                    button.ContextMenu.IsOpen = true;
                }
            }
        }

        /// <summary>
        /// 标记为重要
        /// </summary>
        private void MarkImportant_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Tag is Record record)
            {
                record.IsImportant = true;
                _recordService.UpdateRecord(record);
                RefreshCurrentList();
            }
        }

        /// <summary>
        /// 取消重要标记
        /// </summary>
        private void UnmarkImportant_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Tag is Record record)
            {
                record.IsImportant = false;
                _recordService.UpdateRecord(record);
                RefreshCurrentList();
            }
        }

        /// <summary>
        /// 从菜单标记为忽略
        /// </summary>
        private void MarkIgnoredFromMenu_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Tag is Record record)
            {
                if (record.Type == RecordType.Todo || record.Type == RecordType.Plan)
                {
                    // 非周期计划直接标记为忽略
                    if (record.Recurrence == null || record.Recurrence.Type == RecurrenceType.None)
                    {
                        record.Type = RecordType.Ignored;
                        _recordService.UpdateRecord(record);
                        RefreshCurrentList();
                    }
                    else
                    {
                        // 周期计划标记当前日期为完成（视为忽略该天）
                        var currentDate = EnhancedCalendarControl.SelectedDate;
                        record.MarkDateCompleted(currentDate);
                        _recordService.UpdateRecord(record);
                        RefreshCurrentList();
                    }
                }
            }
        }

        private void RecordCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox && checkBox.Tag is Record record)
            {
                // 阻止事件冒泡到ListBox
                e.Handled = true;

                bool wasCompleted = false;

                // 周期计划特殊处理
                if (record.Type == RecordType.Plan && record.Recurrence != null && record.Recurrence.Type != RecurrenceType.None)
                {
                    // 使用记录的上下文日期，而不是日历选中的日期
                    var contextDate = record.ContextDate ?? record.RecordDate.Date;
                    if (record.IsDateCompleted(contextDate))
                    {
                        // 取消该日期的完成状态
                        record.UnmarkDateCompleted(contextDate);
                        // 同时清除该日期的子任务完成状态
                        foreach (var subTask in record.SubTasks)
                        {
                            record.SetSubTaskCompletedForDate(contextDate, subTask.Id.ToString(), false);
                        }
                    }
                    else
                    {
                        // 标记该日期为完成，同时标记所有子任务为完成
                        record.MarkDateCompleted(contextDate);
                        foreach (var subTask in record.SubTasks)
                        {
                            record.SetSubTaskCompletedForDate(contextDate, subTask.Id.ToString(), true);
                        }
                        wasCompleted = true;
                    }
                    _recordService.UpdateRecord(record);
                }
                else if (record.Type == RecordType.Done)
                {
                    // 取消完成，同时重置所有子任务
                    foreach (var subTask in record.SubTasks)
                    {
                        subTask.IsCompleted = false;
                        subTask.CompletedAt = null;
                    }
                    _recordService.MarkAsUndone(record);
                }
                else if (record.Type == RecordType.Todo || record.Type == RecordType.Plan)
                {
                    // 标记完成
                    _recordService.MarkAsDone(record);
                    wasCompleted = true;
                }

                // 播放完成音效
                if (wasCompleted)
                {
                    PlayCompletionSound();
                }

                RefreshCurrentList();
            }
        }

        /// <summary>
        /// 删除记录按钮
        /// </summary>
        private void DeleteRecord_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRecord != null)
            {
                var result = MessageBox.Show(
                    $"确定要删除记录 \"{_currentRecord.Title}\" 吗？\n\n删除后可在回收站恢复。",
                    "确认删除",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    _recordService.DeleteRecord(_currentRecord.Id);
                    ClearEditor();
                    RefreshCurrentList();
                    MessageBox.Show("记录已删除", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        /// <summary>
        /// 标记完成按钮
        /// </summary>
        private void MarkDone_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRecord == null) return;

            // 周期计划特殊处理：只标记当前实例日期为完成
            if (_currentRecord.Type == RecordType.Plan && _currentRecord.Recurrence != null && _currentRecord.Recurrence.Type != RecurrenceType.None)
            {
                _currentRecord.MarkDateCompleted(_currentInstanceDate);
                // 同时标记所有子任务为完成
                foreach (var subTask in _currentRecord.SubTasks)
                {
                    _currentRecord.SetSubTaskCompletedForDate(_currentInstanceDate, subTask.Id.ToString(), true);
                }
                _recordService.UpdateRecord(_currentRecord);
                
                // 重新加载记录并保持上下文日期
                var reloaded = _recordService.GetRecord(_currentRecord.Id)!;
                reloaded.ContextDate = _currentInstanceDate;
                LoadRecordToEditor(reloaded);
                RefreshCurrentList();
                MessageBox.Show($"已标记 {_currentInstanceDate:MM月dd日} 为完成", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else if (_currentRecord.Type == RecordType.Todo || _currentRecord.Type == RecordType.Plan)
            {
                _recordService.MarkAsDone(_currentRecord);
                LoadRecordToEditor(_recordService.GetRecord(_currentRecord.Id)!);
                RefreshCurrentList();
                MessageBox.Show("已标记为完成", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        /// <summary>
        /// 取消完成按钮
        /// </summary>
        private void MarkUndone_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRecord == null) return;

            // 周期计划特殊处理：只取消当前实例日期的完成状态
            if (_currentRecord.Type == RecordType.Plan && _currentRecord.Recurrence != null && _currentRecord.Recurrence.Type != RecurrenceType.None)
            {
                _currentRecord.UnmarkDateCompleted(_currentInstanceDate);
                // 同时清除所有子任务的完成状态
                foreach (var subTask in _currentRecord.SubTasks)
                {
                    _currentRecord.SetSubTaskCompletedForDate(_currentInstanceDate, subTask.Id.ToString(), false);
                }
                _recordService.UpdateRecord(_currentRecord);
                
                // 重新加载记录并保持上下文日期
                var reloaded = _recordService.GetRecord(_currentRecord.Id)!;
                reloaded.ContextDate = _currentInstanceDate;
                LoadRecordToEditor(reloaded);
                RefreshCurrentList();
                MessageBox.Show($"已取消 {_currentInstanceDate:MM月dd日} 的完成状态", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else if (_currentRecord.Type == RecordType.Done || _currentRecord.Type == RecordType.Ignored)
            {
                // 重置所有子任务为未完成
                foreach (var subTask in _currentSubTasks)
                {
                    subTask.IsCompleted = false;
                    subTask.CompletedAt = null;
                }
                _currentRecord.SubTasks = _currentSubTasks;
                
                _recordService.MarkAsUndone(_currentRecord);
                LoadRecordToEditor(_recordService.GetRecord(_currentRecord.Id)!);
                RefreshCurrentList();
                MessageBox.Show("已恢复为待办事项，所有子步骤已重置", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        /// <summary>
        /// 标记为忽略按钮（未完成但不再处理）- 保留用于兼容
        /// </summary>
        private void MarkIgnored_Click(object sender, RoutedEventArgs e)
        {
            PerformIgnoreAction();
        }

        /// <summary>
        /// 执行忽略操作
        /// </summary>
        private void PerformIgnoreAction()
        {
            if (_currentRecord == null) return;

            if (_currentRecord.Type == RecordType.Todo || _currentRecord.Type == RecordType.Plan)
            {
                // 非周期计划直接标记为忽略
                if (_currentRecord.Recurrence == null || _currentRecord.Recurrence.Type == RecurrenceType.None)
                {
                    _currentRecord.Type = RecordType.Ignored;
                    _recordService.UpdateRecord(_currentRecord);
                    LoadRecordToEditor(_recordService.GetRecord(_currentRecord.Id)!);
                    RefreshCurrentList();
                    MessageBox.Show("已标记为忽略", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // 周期计划也可以标记当前实例日期为完成（视为忽略该天）
                    _currentRecord.MarkDateCompleted(_currentInstanceDate);
                    _recordService.UpdateRecord(_currentRecord);
                    
                    // 重新加载记录并保持上下文日期
                    var reloaded = _recordService.GetRecord(_currentRecord.Id)!;
                    reloaded.ContextDate = _currentInstanceDate;
                    LoadRecordToEditor(reloaded);
                    RefreshCurrentList();
                    MessageBox.Show($"已忽略 {_currentInstanceDate:MM月dd日} 的计划", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        /// <summary>
        /// 编辑周期任务模板按钮点击
        /// </summary>
        private void EditRecurrenceTemplate_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRecord == null) return;
            
            var result = MessageBox.Show(
                "切换到模板编辑模式后，您将编辑周期任务的原始设置（标题、内容、子任务模板等）。\n\n" +
                "在模板模式下：\n" +
                "• 修改标题、内容会影响所有实例\n" +
                "• 修改子任务列表会影响所有实例\n" +
                "• 备注不会被保存（每个实例有独立备注）\n\n" +
                "是否继续？",
                "编辑周期任务模板",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                // 隐藏实例提示
                RecurringInstanceHint.Visibility = Visibility.Collapsed;
                
                // 重新加载子任务（使用原始模板状态）
                _currentSubTasks = new List<SubTask>();
                foreach (var subTask in _currentRecord.SubTasks)
                {
                    _currentSubTasks.Add(new SubTask
                    {
                        Id = subTask.Id,
                        Title = subTask.Title,
                        IsCompleted = subTask.IsCompleted,  // 使用原始状态
                        CreatedAt = subTask.CreatedAt,
                        CompletedAt = subTask.CompletedAt
                    });
                }
                UpdateSubTasksDisplay();
                
                // 清空备注（模板模式下不显示特定日期的备注）
                NoteBox.Text = _currentRecord.Note ?? "";
                NoteDateHint.Text = "(模板模式：备注将应用于普通记录)";
                NoteDateHint.Visibility = Visibility.Visible;
                
                // 标记为模板编辑模式（重用 _currentInstanceDate 设为 DateTime.MinValue 表示模板模式）
                _currentInstanceDate = DateTime.MinValue;
                
                EditPanelTitle.Text = "编辑周期任务模板";
            }
        }

        /// <summary>
        /// 编辑面板三点菜单按钮点击
        /// </summary>
        private void EditPanelMenuButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && _currentRecord != null)
            {
                // 根据当前状态显示/隐藏菜单项
                EditMenuMarkImportant.Visibility = !_currentRecord.IsImportant ? Visibility.Visible : Visibility.Collapsed;
                EditMenuUnmarkImportant.Visibility = _currentRecord.IsImportant ? Visibility.Visible : Visibility.Collapsed;
                EditMenuIgnore.Visibility = (_currentRecord.Type == RecordType.Todo || _currentRecord.Type == RecordType.Plan) 
                    ? Visibility.Visible : Visibility.Collapsed;
                
                button.ContextMenu.PlacementTarget = button;
                button.ContextMenu.IsOpen = true;
            }
        }

        /// <summary>
        /// 编辑面板菜单 - 标记为重要
        /// </summary>
        private void EditPanelMarkImportant_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRecord != null)
            {
                _currentRecord.IsImportant = true;
                _recordService.UpdateRecord(_currentRecord);
                LoadRecordToEditor(_recordService.GetRecord(_currentRecord.Id)!);
                RefreshCurrentList();
            }
        }

        /// <summary>
        /// 编辑面板菜单 - 取消重要
        /// </summary>
        private void EditPanelUnmarkImportant_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRecord != null)
            {
                _currentRecord.IsImportant = false;
                _recordService.UpdateRecord(_currentRecord);
                LoadRecordToEditor(_recordService.GetRecord(_currentRecord.Id)!);
                RefreshCurrentList();
            }
        }

        /// <summary>
        /// 编辑面板菜单 - 忽略此任务
        /// </summary>
        private void EditPanelMarkIgnored_Click(object sender, RoutedEventArgs e)
        {
            PerformIgnoreAction();
        }

        /// <summary>
        /// 查看历史按钮
        /// </summary>
        private void ViewHistory_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRecord != null)
            {
                var versions = _recordService.GetRecordVersions(_currentRecord.Id);
                var historyWindow = new HistoryWindow(versions);
                historyWindow.Owner = this;
                historyWindow.ShowDialog();
            }
        }

        #endregion

        #region 筛选按钮

        private void TodayFilter_Click(object sender, RoutedEventArgs e) => LoadTodayRecords();
        private void WeekFilter_Click(object sender, RoutedEventArgs e) => LoadWeekRecords();
        private void MonthFilter_Click(object sender, RoutedEventArgs e) => LoadMonthRecords();
        private void AllFilter_Click(object sender, RoutedEventArgs e) => LoadAllRecords();
        private void TodoFilter_Click(object sender, RoutedEventArgs e) => LoadRecordsByType(RecordType.Todo);
        private void NoteFilter_Click(object sender, RoutedEventArgs e) => LoadRecordsByType(RecordType.Note);
        private void DoneFilter_Click(object sender, RoutedEventArgs e) => LoadRecordsByType(RecordType.Done);
        private void PlanFilter_Click(object sender, RoutedEventArgs e) => LoadRecordsByType(RecordType.Plan);

        #endregion

        #region 编辑器操作

        /// <summary>
        /// 开始新建记录
        /// </summary>
        private void StartNewRecord()
        {
            _isNewRecord = true;
            _currentRecord = null;
            _currentStartTime = null;
            _currentEndTime = null;
            _currentTimePeriods = new List<TimePeriod>();
            _currentSubTasks = new List<SubTask>();
            _currentAttachments = new List<Attachment>();
            _currentInstanceDate = DateTime.Today;

            EditPanelTitle.Text = "新建记录";
            TitleBox.Text = string.Empty;
            ClearRichTextContent();
            TypeComboBox.SelectedIndex = 1; // 默认笔记
            TypeComboBox.IsEnabled = true; // 启用类型选择
            RecordDatePicker.SelectedDate = _viewModel.SelectedDate;

            DeleteBtn.Visibility = Visibility.Collapsed;
            MarkDoneBtn.Visibility = Visibility.Collapsed;
            MarkUndoneBtn.Visibility = Visibility.Collapsed;
            VersionInfo.Visibility = Visibility.Collapsed;
            RecurringInstanceHint.Visibility = Visibility.Collapsed;

            // 更新时间设置面板和显示
            UpdateTimeSettingPanelVisibility();
            UpdateTimeSettingDisplay();
            
            // 更新子任务面板和显示
            UpdateSubTasksPanelVisibility();
            UpdateSubTasksDisplay();
            
            // 清空备注
            NoteBox.Text = string.Empty;
            NoteDateHint.Visibility = Visibility.Collapsed;
            
            // 更新附件显示
            UpdateAttachmentsDisplay();

            RecordsList.SelectedItem = null;
            TitleBox.Focus();
        }

        /// <summary>
        /// 加载记录到编辑器
        /// </summary>
        private void LoadRecordToEditor(Record record)
        {
            _isNewRecord = false;
            _currentRecord = record;
            _currentStartTime = record.StartTime;
            _currentEndTime = record.EndTime;
            _currentTimePeriods = new List<TimePeriod>(record.TimePeriods);
            _currentRecurrence = record.Recurrence;
            
            // 记录当前编辑的实例日期
            // 优先使用记录的上下文日期（从列表点击时设置），否则使用日历选中的日期
            _currentInstanceDate = record.ContextDate ?? EnhancedCalendarControl.SelectedDate;
            
            // 判断是否为周期性计划
            var isRecurringPlan = record.Type == RecordType.Plan && record.Recurrence != null && record.Recurrence.Type != RecurrenceType.None;
            
            // 复制子任务列表，对于周期性任务需要应用当日的完成状态
            _currentSubTasks = new List<SubTask>();
            foreach (var subTask in record.SubTasks)
            {
                var copy = new SubTask
                {
                    Id = subTask.Id,
                    Title = subTask.Title,
                    CreatedAt = subTask.CreatedAt,
                    CompletedAt = subTask.CompletedAt
                };
                
                if (isRecurringPlan)
                {
                    // 周期性任务：使用当日的独立完成状态
                    copy.IsCompleted = record.IsSubTaskCompletedForDate(_currentInstanceDate, subTask.Id.ToString());
                }
                else
                {
                    // 普通任务：使用原始状态
                    copy.IsCompleted = subTask.IsCompleted;
                }
                
                _currentSubTasks.Add(copy);
            }

            EditPanelTitle.Text = "记录详情";
            
            // 确保关闭按钮可见
            CollapseEditPanelBtnBorder.Visibility = Visibility.Visible;
            
            TitleBox.Text = record.Title;
            SetRichTextContent(record.Content);
            RecordDatePicker.SelectedDate = record.RecordDate;
            
            // 显示周期性任务实例提示
            if (isRecurringPlan)
            {
                RecurringInstanceHint.Visibility = Visibility.Visible;
                RecurringInstanceHintText.Text = $"正在编辑 {_currentInstanceDate:yyyy年MM月dd日} 的周期任务实例。\n子任务完成状态和备注仅对此日期生效。";
            }
            else
            {
                RecurringInstanceHint.Visibility = Visibility.Collapsed;
            }

            // RecordType映射到ComboBox索引: Todo->0, Note->1, Plan->2, Done->3, Ignored->3
            TypeComboBox.SelectedIndex = record.Type switch
            {
                RecordType.Todo => 0,
                RecordType.Note => 1,
                RecordType.Plan => 2,
                RecordType.Done => 3,
                RecordType.Ignored => 3,  // 已忽略显示为已完成
                _ => 1
            };
            // 已完成或已忽略的记录禁用类型选择
            TypeComboBox.IsEnabled = record.Type != RecordType.Done && record.Type != RecordType.Ignored;

            // 显示版本信息
            VersionText.Text = $"v{record.VersionNumber}";
            VersionInfo.Visibility = Visibility.Visible;

            // 显示/隐藏按钮
            DeleteBtn.Visibility = Visibility.Visible;
            
            // 显示三点菜单按钮（只对待办和计划显示）
            EditPanelMenuBtn.Visibility = (record.Type == RecordType.Todo || record.Type == RecordType.Plan || record.IsImportant) 
                ? Visibility.Visible : Visibility.Collapsed;
            
            // 判断周期计划在当前日期是否已完成
            var isDateCompleted = isRecurringPlan && record.IsDateCompleted(_currentInstanceDate);

            if (isRecurringPlan)
            {
                // 周期计划：根据当前日期的完成状态显示按钮
                MarkDoneBtn.Visibility = isDateCompleted ? Visibility.Collapsed : Visibility.Visible;
                MarkUndoneBtn.Visibility = isDateCompleted ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                // 普通记录
                MarkDoneBtn.Visibility = (record.Type == RecordType.Todo || record.Type == RecordType.Plan) ? Visibility.Visible : Visibility.Collapsed;
                MarkUndoneBtn.Visibility = (record.Type == RecordType.Done || record.Type == RecordType.Ignored) ? Visibility.Visible : Visibility.Collapsed;
            }

            // 更新时间设置面板和显示
            UpdateTimeSettingPanelVisibility();
            UpdateTimeSettingDisplay();
            
            // 更新周期设置面板和显示
            UpdateRecurrencePanelVisibility();
            UpdateRecurrenceDisplay();
            
            // 更新子任务面板和显示
            UpdateSubTasksPanelVisibility();
            UpdateSubTasksDisplay();
            
            // 加载备注内容
            if (isRecurringPlan)
            {
                // 周期计划：使用当前日期的独立备注
                NoteBox.Text = record.GetNoteForDate(_currentInstanceDate);
                NoteDateHint.Text = $"(备注和子任务状态仅对 {_currentInstanceDate:yyyy-MM-dd} 生效)";
                NoteDateHint.Visibility = Visibility.Visible;
            }
            else
            {
                // 其他记录类型：使用通用备注
                NoteBox.Text = record.Note ?? string.Empty;
                NoteDateHint.Visibility = Visibility.Collapsed;
            }
            
            // 加载附件
            _currentAttachments = new List<Attachment>(record.Attachments);
            UpdateAttachmentsDisplay();
        }

        /// <summary>
        /// 保存当前记录
        /// </summary>
        private void SaveCurrentRecord()
        {
            var title = TitleBox.Text.Trim();
            var content = GetRichTextContent();

            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show("请输入标题", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                TitleBox.Focus();
                return;
            }

            // ComboBox索引映射到RecordType: 0->Todo, 1->Note, 2->Plan
            var type = TypeComboBox.SelectedIndex switch
            {
                0 => RecordType.Todo,
                1 => RecordType.Note,
                2 => RecordType.Plan,
                _ => RecordType.Note
            };
            var recordDate = RecordDatePicker.SelectedDate ?? DateTime.Today;

            if (_isNewRecord)
            {
                // 创建新记录
                var record = _recordService.CreateRecord(title, content, type, recordDate, _currentStartTime, _currentEndTime, _currentSubTasks, _currentTimePeriods, _currentRecurrence);
                
                // 保存备注
                var noteText = NoteBox.Text.Trim();
                if (!string.IsNullOrEmpty(noteText))
                {
                    var isRecurringPlan = type == RecordType.Plan && _currentRecurrence != null && _currentRecurrence.Type != RecurrenceType.None;
                    if (isRecurringPlan)
                    {
                        record.SetNoteForDate(EnhancedCalendarControl.SelectedDate, noteText);
                    }
                    else
                    {
                        record.Note = noteText;
                    }
                }
                
                // 保存附件
                record.Attachments = _currentAttachments;
                _recordService.UpdateRecord(record);
                
                MessageBox.Show("记录创建成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadRecordToEditor(record);
            }
            else if (_currentRecord != null)
            {
                // 更新现有记录
                _currentRecord.Title = title;
                _currentRecord.Content = content;
                _currentRecord.Type = type;
                _currentRecord.RecordDate = recordDate;
                _currentRecord.StartTime = _currentStartTime;
                _currentRecord.EndTime = _currentEndTime;
                _currentRecord.TimePeriods = _currentTimePeriods;
                _currentRecord.Recurrence = _currentRecurrence;
                
                // 判断是否是周期性计划
                var isRecurringPlan = type == RecordType.Plan && _currentRecurrence != null && _currentRecurrence.Type != RecurrenceType.None;
                
                // 判断是否处于模板编辑模式（_currentInstanceDate == DateTime.MinValue）
                var isTemplateMode = _currentInstanceDate == DateTime.MinValue;
                
                if (isRecurringPlan && !isTemplateMode)
                {
                    // 周期性任务实例模式：保存当日的子任务完成状态到独立字典，不修改原始子任务列表
                    foreach (var subTask in _currentSubTasks)
                    {
                        _currentRecord.SetSubTaskCompletedForDate(_currentInstanceDate, subTask.Id.ToString(), subTask.IsCompleted);
                    }
                    // 保持原始子任务列表不变（模板）
                }
                else
                {
                    // 普通任务：直接更新子任务列表
                    _currentRecord.SubTasks = _currentSubTasks;
                }
                
                // 保存备注
                var noteText = NoteBox.Text.Trim();
                if (isRecurringPlan && !isTemplateMode)
                {
                    _currentRecord.SetNoteForDate(_currentInstanceDate, noteText);
                }
                else
                {
                    _currentRecord.Note = noteText;
                }

                // 检查是否所有子任务都完成
                bool allSubTasksCompleted = _currentSubTasks.Count > 0 && _currentSubTasks.TrueForAll(s => s.IsCompleted);
                
                if (isRecurringPlan && !isTemplateMode)
                {
                    // 周期性任务实例模式：当日所有子任务完成时，标记当日为已完成
                    if (allSubTasksCompleted && !_currentRecord.IsDateCompleted(_currentInstanceDate))
                    {
                        _currentRecord.MarkDateCompleted(_currentInstanceDate);
                    }
                }
                else if (allSubTasksCompleted && (_currentRecord.Type == RecordType.Todo || _currentRecord.Type == RecordType.Plan))
                {
                    // 普通任务或模板模式：标记主任务为完成
                    _currentRecord.Type = RecordType.Done;
                }
                
                // 保存附件
                _currentRecord.Attachments = _currentAttachments;

                _recordService.UpdateRecord(_currentRecord);
                MessageBox.Show("记录更新成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);

                // 刷新编辑器显示
                var updated = _recordService.GetRecord(_currentRecord.Id);
                if (updated != null)
                {
                    LoadRecordToEditor(updated);
                }
            }

            RefreshCurrentList();
        }

        /// <summary>
        /// 清空编辑器
        /// <summary>
        /// 清空编辑器
        /// </summary>
        private void ClearEditor()
        {
            _isNewRecord = false;
            _currentRecord = null;
            _currentStartTime = null;
            _currentEndTime = null;
            _currentTimePeriods = new List<TimePeriod>();
            _currentSubTasks = new List<SubTask>();
            _currentRecurrence = null;
            _currentAttachments = new List<Attachment>();
            _currentInstanceDate = DateTime.Today;

            EditPanelTitle.Text = "记录详情";
            TitleBox.Text = string.Empty;
            ClearRichTextContent();
            TypeComboBox.SelectedIndex = 1;
            RecordDatePicker.SelectedDate = DateTime.Today;

            DeleteBtn.Visibility = Visibility.Collapsed;
            MarkDoneBtn.Visibility = Visibility.Collapsed;
            MarkUndoneBtn.Visibility = Visibility.Collapsed;
            EditPanelMenuBtn.Visibility = Visibility.Collapsed;
            VersionInfo.Visibility = Visibility.Collapsed;
            RecurringInstanceHint.Visibility = Visibility.Collapsed;

            // 更新时间设置
            UpdateTimeSettingPanelVisibility();
            UpdateTimeSettingDisplay();
            
            // 更新周期设置
            UpdateRecurrencePanelVisibility();
            UpdateRecurrenceDisplay();
            
            // 更新子任务
            UpdateSubTasksPanelVisibility();
            UpdateSubTasksDisplay();
            
            // 清空备注
            NoteBox.Text = string.Empty;
            NoteDateHint.Visibility = Visibility.Collapsed;

            RecordsList.SelectedItem = null;
            
            // 隐藏编辑面板
            HideEditPanel();
        }

        /// <summary>
        /// 收起详情面板按钮点击
        /// </summary>
        private void CollapseEditPanel_Click(object sender, RoutedEventArgs e)
        {
            // 清空编辑器并隐藏面板
            ClearEditor();
        }

        /// <summary>
        /// 刷新当前列表
        /// </summary>
        private void RefreshCurrentList()
        {
            // 根据当前标题判断刷新哪个列表
            var header = DateHeader.Text;
            if (header == "今日记录")
                LoadTodayRecords();
            else if (header == "本周记录")
                LoadWeekRecords();
            else if (header == "本月记录")
                LoadMonthRecords();
            else if (header == "全部记录")
                LoadAllRecords();
            else if (header == "待办事项")
                LoadRecordsByType(RecordType.Todo);
            else if (header == "笔记")
                LoadRecordsByType(RecordType.Note);
            else if (header == "已完成")
                LoadRecordsByType(RecordType.Done);
            else if (header == "计划")
                LoadRecordsByType(RecordType.Plan);
            else
                // 使用存储的视图日期，而不是日历选中日期
                LoadRecordsByDate(_currentViewDate);

            // 刷新日历信息
            LoadCalendarDayInfo(EnhancedCalendarControl.CurrentMonth);
        }

        /// <summary>
        /// 播放任务完成音效
        /// </summary>
        private void PlayCompletionSound()
        {
            try
            {
                // 使用系统提示音
                SystemSounds.Asterisk.Play();
            }
            catch
            {
                // 忽略音效播放错误
            }
        }

        #endregion

        #region 富文本编辑

        /// <summary>
        /// 清空富文本内容
        /// </summary>
        private void ClearRichTextContent()
        {
            ContentRichBox.Document.Blocks.Clear();
            ContentRichBox.Document.Blocks.Add(new Paragraph());
        }

        /// <summary>
        /// 设置富文本内容（支持图文混排格式）
        /// </summary>
        private void SetRichTextContent(string content)
        {
            ContentRichBox.Document.Blocks.Clear();
            
            if (string.IsNullOrEmpty(content))
            {
                ContentRichBox.Document.Blocks.Add(new Paragraph());
                return;
            }

            // 检查是否是图文混排格式 (使用特殊标记 [IMG:attachmentId])
            if (content.Contains("[IMG:"))
            {
                ParseRichContent(content);
            }
            else
            {
                // 普通文本
                var paragraph = new Paragraph(new Run(content));
                ContentRichBox.Document.Blocks.Clear();
                ContentRichBox.Document.Blocks.Add(paragraph);
            }
        }

        /// <summary>
        /// 解析图文混排内容
        /// </summary>
        private void ParseRichContent(string content)
        {
            var paragraph = new Paragraph();
            int lastIndex = 0;
            
            // 查找所有 [IMG:id] 标记
            var regex = new System.Text.RegularExpressions.Regex(@"\[IMG:([^\]]+)\]");
            var matches = regex.Matches(content);
            
            foreach (System.Text.RegularExpressions.Match match in matches)
            {
                // 添加标记前的文本
                if (match.Index > lastIndex)
                {
                    var textBefore = content.Substring(lastIndex, match.Index - lastIndex);
                    paragraph.Inlines.Add(new Run(textBefore));
                }
                
                // 尝试找到对应的图片附件
                var attachmentId = match.Groups[1].Value;
                var attachment = _currentAttachments.FirstOrDefault(a => a.Id == attachmentId);
                
                if (attachment != null && attachment.Type == AttachmentType.Image)
                {
                    var fullPath = _attachmentService.GetAttachmentFullPath(attachment);
                    if (File.Exists(fullPath))
                    {
                        var inlineImage = CreateInlineImage(fullPath, attachment);
                        paragraph.Inlines.Add(inlineImage);
                    }
                    else
                    {
                        // 图片不存在，显示占位符
                        paragraph.Inlines.Add(new Run($"[图片: {attachment.FileName}]"));
                    }
                }
                else
                {
                    // 附件不存在，保留原始标记
                    paragraph.Inlines.Add(new Run(match.Value));
                }
                
                lastIndex = match.Index + match.Length;
            }
            
            // 添加剩余文本
            if (lastIndex < content.Length)
            {
                paragraph.Inlines.Add(new Run(content.Substring(lastIndex)));
            }
            
            ContentRichBox.Document.Blocks.Add(paragraph);
        }

        /// <summary>
        /// 创建内联图片元素
        /// </summary>
        private InlineUIContainer CreateInlineImage(string imagePath, Attachment attachment)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(imagePath);
            bitmap.DecodePixelWidth = 200; // 限制显示宽度
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            
            var image = new Image
            {
                Source = bitmap,
                MaxWidth = 200,
                MaxHeight = 150,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(4, 2, 4, 2),
                Cursor = Cursors.Hand,
                ToolTip = $"{attachment.FileName} (双击查看大图)",
                Tag = attachment
            };
            
            // 双击查看大图
            image.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2)
                {
                    ShowImagePreview(imagePath, attachment.FileName);
                    e.Handled = true;
                }
            };
            
            // 添加边框效果
            var border = new Border
            {
                Child = image,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Background = Brushes.White
            };
            
            return new InlineUIContainer(border);
        }

        /// <summary>
        /// 获取富文本内容（转换为带标记的字符串）
        /// </summary>
        private string GetRichTextContent()
        {
            var result = new System.Text.StringBuilder();
            
            foreach (var block in ContentRichBox.Document.Blocks)
            {
                if (block is Paragraph paragraph)
                {
                    foreach (var inline in paragraph.Inlines)
                    {
                        if (inline is Run run)
                        {
                            result.Append(run.Text);
                        }
                        else if (inline is InlineUIContainer container)
                        {
                            // 检查是否是图片
                            var border = container.Child as Border;
                            var image = border?.Child as Image ?? container.Child as Image;
                            
                            if (image?.Tag is Attachment attachment)
                            {
                                result.Append($"[IMG:{attachment.Id}]");
                            }
                        }
                    }
                    result.AppendLine();
                }
            }
            
            return result.ToString().TrimEnd();
        }

        /// <summary>
        /// 插入图片按钮点击
        /// </summary>
        private void InsertImage_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择要插入的图片",
                Filter = "图片文件|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.webp|所有文件|*.*",
                Multiselect = false
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    // 添加为附件
                    var attachment = _attachmentService.AddAttachment(dialog.FileName);
                    _currentAttachments.Add(attachment);
                    
                    // 在光标位置插入图片
                    InsertImageAtCaret(attachment);
                    
                    // 更新附件显示
                    UpdateAttachmentsDisplay();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"插入图片失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 在光标位置插入图片
        /// </summary>
        private void InsertImageAtCaret(Attachment attachment)
        {
            var fullPath = _attachmentService.GetAttachmentFullPath(attachment);
            if (!File.Exists(fullPath)) return;
            
            var inlineImage = CreateInlineImage(fullPath, attachment);
            
            // 获取当前光标位置
            var caretPosition = ContentRichBox.CaretPosition;
            
            // 在光标位置插入图片
            if (caretPosition.Paragraph != null)
            {
                caretPosition.Paragraph.Inlines.Add(inlineImage);
            }
            else
            {
                var paragraph = new Paragraph();
                paragraph.Inlines.Add(inlineImage);
                ContentRichBox.Document.Blocks.Add(paragraph);
            }
            
            ContentRichBox.Focus();
        }

        /// <summary>
        /// 从缩略图插入图片到内容
        /// </summary>
        private void InsertImageFromThumbnail_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is ImageThumbnailItem item)
            {
                InsertImageAtCaret(item.Attachment);
            }
        }

        /// <summary>
        /// 富文本框拖放处理
        /// </summary>
        private void ContentRichBox_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                foreach (var file in files)
                {
                    var ext = Path.GetExtension(file).ToLower();
                    if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || 
                        ext == ".gif" || ext == ".bmp" || ext == ".webp")
                    {
                        try
                        {
                            var attachment = _attachmentService.AddAttachment(file);
                            _currentAttachments.Add(attachment);
                            InsertImageAtCaret(attachment);
                            UpdateAttachmentsDisplay();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"添加图片失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                e.Handled = true;
            }
        }

        /// <summary>
        /// 显示图片预览
        /// </summary>
        private void ShowImagePreview(string imagePath, string title)
        {
            var previewWindow = new Window
            {
                Title = title,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                SizeToContent = SizeToContent.WidthAndHeight,
                MaxWidth = 900,
                MaxHeight = 700,
                Background = new SolidColorBrush(Colors.Black)
            };

            var image = new Image
            {
                Source = new BitmapImage(new Uri(imagePath)),
                Stretch = Stretch.Uniform,
                MaxWidth = 880,
                MaxHeight = 680
            };

            var scrollViewer = new ScrollViewer
            {
                Content = image,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            previewWindow.Content = scrollViewer;
            previewWindow.ShowDialog();
        }

        #endregion

        #region 附件管理

        /// <summary>
        /// 添加附件按钮点击
        /// </summary>
        private void AddAttachment_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择要添加的文件",
                Filter = _attachmentService.GetFileFilter(),
                Multiselect = true
            };

            if (dialog.ShowDialog() == true)
            {
                foreach (var filePath in dialog.FileNames)
                {
                    try
                    {
                        var attachment = _attachmentService.AddAttachment(filePath);
                        _currentAttachments.Add(attachment);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"添加文件失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                UpdateAttachmentsDisplay();
            }
        }

        /// <summary>
        /// 附件点击事件 - 打开文件
        /// </summary>
        private void Attachment_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is Attachment attachment)
            {
                try
                {
                    var fullPath = _attachmentService.GetAttachmentFullPath(attachment);
                    if (System.IO.File.Exists(fullPath))
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = fullPath,
                            UseShellExecute = true
                        });
                    }
                    else
                    {
                        MessageBox.Show("文件不存在", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"打开文件失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 预览附件按钮点击
        /// </summary>
        private void PreviewAttachment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Attachment attachment)
            {
                var fullPath = _attachmentService.GetAttachmentFullPath(attachment);
                if (!System.IO.File.Exists(fullPath))
                {
                    MessageBox.Show("文件不存在", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (attachment.Type == AttachmentType.Image)
                {
                    // 显示图片预览窗口
                    var previewWindow = new Window
                    {
                        Title = attachment.FileName,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        Owner = this,
                        SizeToContent = SizeToContent.WidthAndHeight,
                        MaxWidth = 900,
                        MaxHeight = 700,
                        Background = new SolidColorBrush(Colors.Black)
                    };

                    var image = new System.Windows.Controls.Image
                    {
                        Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(fullPath)),
                        Stretch = System.Windows.Media.Stretch.Uniform,
                        MaxWidth = 880,
                        MaxHeight = 680
                    };

                    var scrollViewer = new ScrollViewer
                    {
                        Content = image,
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                    };

                    previewWindow.Content = scrollViewer;
                    previewWindow.ShowDialog();
                }
                else if (attachment.Type == AttachmentType.Markdown)
                {
                    // 显示Markdown预览窗口
                    try
                    {
                        var content = _attachmentService.ReadMarkdownContent(attachment);
                        var previewWindow = new Window
                        {
                            Title = $"Markdown预览 - {attachment.FileName}",
                            WindowStartupLocation = WindowStartupLocation.CenterOwner,
                            Owner = this,
                            Width = 700,
                            Height = 500,
                            Background = new SolidColorBrush(Colors.White)
                        };

                        var textBox = new TextBox
                        {
                            Text = content,
                            IsReadOnly = true,
                            TextWrapping = TextWrapping.Wrap,
                            AcceptsReturn = true,
                            FontFamily = new System.Windows.Media.FontFamily("Consolas, Microsoft YaHei"),
                            FontSize = 14,
                            Padding = new Thickness(15),
                            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                            BorderThickness = new Thickness(0)
                        };

                        previewWindow.Content = textBox;
                        previewWindow.ShowDialog();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"读取文件失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        /// <summary>
        /// 删除附件按钮点击
        /// </summary>
        private void DeleteAttachment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Attachment attachment)
            {
                var result = MessageBox.Show($"确定要删除附件 \"{attachment.FileName}\" 吗？", "确认删除", 
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    _currentAttachments.Remove(attachment);
                    // 删除物理文件
                    _attachmentService.DeleteAttachmentFile(attachment);
                    UpdateAttachmentsDisplay();
                }
            }
        }

        /// <summary>
        /// 更新附件显示
        /// </summary>
        private void UpdateAttachmentsDisplay()
        {
            AttachmentsList.ItemsSource = null;
            AttachmentsList.ItemsSource = _currentAttachments;

            if (_currentAttachments.Count > 0)
            {
                AttachmentsCountText.Text = $"({_currentAttachments.Count}个文件)";
                NoAttachmentsHint.Visibility = Visibility.Collapsed;
            }
            else
            {
                AttachmentsCountText.Text = "";
                NoAttachmentsHint.Visibility = Visibility.Visible;
            }
            
            // 更新图片缩略图显示
            UpdateImageThumbnails();
        }

        /// <summary>
        /// 更新图片缩略图显示
        /// </summary>
        private void UpdateImageThumbnails()
        {
            var imageAttachments = _currentAttachments
                .Where(a => a.Type == AttachmentType.Image)
                .ToList();

            if (imageAttachments.Count > 0)
            {
                var thumbnailItems = new List<ImageThumbnailItem>();
                int index = 1;
                foreach (var attachment in imageAttachments)
                {
                    var fullPath = _attachmentService.GetAttachmentFullPath(attachment);
                    thumbnailItems.Add(new ImageThumbnailItem
                    {
                        Attachment = attachment,
                        ThumbnailPath = fullPath,
                        DisplayIndex = index++
                    });
                }
                
                ImageThumbnailList.ItemsSource = thumbnailItems;
                ImagePreviewPanel.Visibility = Visibility.Visible;
            }
            else
            {
                ImageThumbnailList.ItemsSource = null;
                ImagePreviewPanel.Visibility = Visibility.Collapsed;
            }
        }

        // 拖拽相关变量（图片缩略图）
        private Point _dragStartPoint;
        private ImageThumbnailItem? _draggedItem;

        // 拖拽相关变量（记录排序）
        private Point _recordDragStartPoint;
        private Record? _draggedRecord;
        private ListBox? _sourceRecordListBox;
        private Border? _draggedRecordCard;
        private Controls.DragDropWindow? _dragDropWindow;
        private bool _isRecordDragging = false;
        private Brush? _originalCardBackground;

        /// <summary>
        /// 图片缩略图 - 鼠标按下事件
        /// </summary>
        private void ImageThumbnail_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(null);
            
            // 获取点击的项
            if (e.OriginalSource is FrameworkElement element)
            {
                var item = FindAncestor<ListBoxItem>(element);
                if (item != null)
                {
                    _draggedItem = item.DataContext as ImageThumbnailItem;
                }
            }
        }

        /// <summary>
        /// 图片缩略图 - 鼠标移动事件（启动拖拽）
        /// </summary>
        private void ImageThumbnail_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _draggedItem != null)
            {
                Point currentPosition = e.GetPosition(null);
                Vector diff = _dragStartPoint - currentPosition;

                // 检测是否足够的移动距离来启动拖拽
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    // 启动拖拽操作
                    var data = new DataObject("ImageThumbnailItem", _draggedItem);
                    DragDrop.DoDragDrop(ImageThumbnailList, data, DragDropEffects.Move);
                    _draggedItem = null;
                }
            }
        }

        /// <summary>
        /// 图片缩略图列表 - 放置事件
        /// </summary>
        private void ImageThumbnailList_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent("ImageThumbnailItem"))
            {
                var droppedItem = e.Data.GetData("ImageThumbnailItem") as ImageThumbnailItem;
                if (droppedItem == null) return;

                // 获取放置位置的项
                var targetElement = e.OriginalSource as FrameworkElement;
                var targetItem = FindDataContext<ImageThumbnailItem>(targetElement);
                
                if (targetItem != null && targetItem != droppedItem)
                {
                    // 重新排序图片附件
                    var draggedAttachment = droppedItem.Attachment;
                    var targetAttachment = targetItem.Attachment;
                    
                    int draggedIndex = _currentAttachments.IndexOf(draggedAttachment);
                    int targetIndex = _currentAttachments.IndexOf(targetAttachment);
                    
                    if (draggedIndex >= 0 && targetIndex >= 0)
                    {
                        _currentAttachments.RemoveAt(draggedIndex);
                        _currentAttachments.Insert(targetIndex, draggedAttachment);
                        
                        // 更新显示
                        UpdateImageThumbnails();
                        AttachmentsList.ItemsSource = null;
                        AttachmentsList.ItemsSource = _currentAttachments;
                    }
                }
            }
        }

        /// <summary>
        /// 移除图片缩略图按钮点击
        /// </summary>
        private void RemoveImageThumbnail_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is ImageThumbnailItem item)
            {
                var result = MessageBox.Show($"确定要删除图片 \"{item.FileName}\" 吗？", "确认删除", 
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    _currentAttachments.Remove(item.Attachment);
                    _attachmentService.DeleteAttachmentFile(item.Attachment);
                    UpdateAttachmentsDisplay();
                }
            }
        }

        /// <summary>
        /// 图片缩略图点击 - 双击预览大图
        /// </summary>
        private void ImageThumbnail_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2 && sender is Border border && border.DataContext is ImageThumbnailItem item)
            {
                // 双击打开预览
                var fullPath = _attachmentService.GetAttachmentFullPath(item.Attachment);
                if (!System.IO.File.Exists(fullPath))
                {
                    MessageBox.Show("文件不存在", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var previewWindow = new Window
                {
                    Title = item.FileName,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    SizeToContent = SizeToContent.WidthAndHeight,
                    MaxWidth = 900,
                    MaxHeight = 700,
                    Background = new SolidColorBrush(Colors.Black)
                };

                var image = new System.Windows.Controls.Image
                {
                    Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(fullPath)),
                    Stretch = System.Windows.Media.Stretch.Uniform,
                    MaxWidth = 880,
                    MaxHeight = 680
                };

                var scrollViewer = new ScrollViewer
                {
                    Content = image,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                };

                previewWindow.Content = scrollViewer;
                previewWindow.ShowDialog();
                
                e.Handled = true;
            }
        }

        /// <summary>
        /// 查找指定类型的祖先元素
        /// </summary>
        private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T result)
                    return result;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        /// <summary>
        /// 从元素查找DataContext
        /// </summary>
        private static T? FindDataContext<T>(FrameworkElement? element) where T : class
        {
            while (element != null)
            {
                if (element.DataContext is T result)
                    return result;
                element = VisualTreeHelper.GetParent(element) as FrameworkElement;
            }
            return null;
        }

        #region 记录拖拽排序

        /// <summary>
        /// 记录列表 - 鼠标按下事件
        /// </summary>
        private void RecordListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _recordDragStartPoint = e.GetPosition(null);
            _sourceRecordListBox = sender as ListBox;
            _isRecordDragging = false;
            
            // 获取点击的记录卡片
            if (e.OriginalSource is FrameworkElement element)
            {
                var border = FindAncestor<Border>(element);
                if (border != null && border.Tag is Record record)
                {
                    _draggedRecord = record;
                    _draggedRecordCard = border;
                    
                    // 保存原始背景色并加深显示
                    _originalCardBackground = border.Background;
                    if (_originalCardBackground is SolidColorBrush originalBrush)
                    {
                        var color = originalBrush.Color;
                        // 加深颜色 (降低亮度)
                        var darkerColor = Color.FromArgb(
                            color.A,
                            (byte)Math.Max(0, color.R - 25),
                            (byte)Math.Max(0, color.G - 25),
                            (byte)Math.Max(0, color.B - 25));
                        border.Background = new SolidColorBrush(darkerColor);
                    }
                }
            }
        }

        /// <summary>
        /// 记录列表 - 鼠标移动事件（手动拖拽）
        /// </summary>
        private void RecordListBox_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _draggedRecord != null && _sourceRecordListBox != null && _draggedRecordCard != null)
            {
                Point currentPosition = e.GetPosition(null);
                Vector diff = _recordDragStartPoint - currentPosition;

                if (!_isRecordDragging && 
                    (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                     Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance))
                {
                    // 开始拖拽 - 显示虚影窗口
                    _isRecordDragging = true;
                    _dragDropWindow = new Controls.DragDropWindow(_draggedRecordCard, e.GetPosition(_draggedRecordCard));
                    _dragDropWindow.Show();
                    
                    // 捕获鼠标
                    _sourceRecordListBox.CaptureMouse();
                }
                
                if (_isRecordDragging && _dragDropWindow != null)
                {
                    // 更新虚影位置
                    _dragDropWindow.UpdatePosition();
                }
            }
        }

        /// <summary>
        /// 记录列表 - 鼠标释放事件（完成拖拽）
        /// </summary>
        private void RecordListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // 恢复原始背景色
            if (_draggedRecordCard != null && _originalCardBackground != null)
            {
                _draggedRecordCard.Background = _originalCardBackground;
            }
            
            if (_isRecordDragging && _draggedRecord != null && _sourceRecordListBox != null)
            {
                // 释放鼠标捕获
                _sourceRecordListBox.ReleaseMouseCapture();
                
                // 关闭虚影窗口
                _dragDropWindow?.Close();
                _dragDropWindow = null;
                
                // 计算放置位置并执行排序
                PerformRecordDrop(e.GetPosition(_sourceRecordListBox));
            }
            
            // 清理状态
            _isRecordDragging = false;
            _draggedRecord = null;
            _draggedRecordCard = null;
            _originalCardBackground = null;
            _sourceRecordListBox = null;
        }

        /// <summary>
        /// 执行记录放置排序
        /// </summary>
        private void PerformRecordDrop(Point dropPosition)
        {
            if (_draggedRecord == null || _sourceRecordListBox == null)
                return;

            // 获取当前类型的所有记录
            var records = new List<Record>();
            var itemPositions = new List<(int index, double top, double bottom)>();
            
            for (int i = 0; i < _sourceRecordListBox.Items.Count; i++)
            {
                var item = _sourceRecordListBox.Items[i];
                
                if (item is Border border && border.Tag is Record record)
                {
                    records.Add(record);
                    
                    // 获取 ListBoxItem 容器的位置
                    var container = _sourceRecordListBox.ItemContainerGenerator.ContainerFromIndex(i) as ListBoxItem;
                    if (container != null)
                    {
                        var transform = container.TransformToAncestor(_sourceRecordListBox);
                        var point = transform.Transform(new Point(0, 0));
                        itemPositions.Add((i, point.Y, point.Y + container.ActualHeight));
                    }
                }
            }

            if (records.Count == 0)
                return;

            // 计算目标索引
            int targetIndex = records.Count;
            for (int i = 0; i < itemPositions.Count; i++)
            {
                var pos = itemPositions[i];
                double middle = (pos.top + pos.bottom) / 2;
                
                if (dropPosition.Y <= middle)
                {
                    targetIndex = i;
                    break;
                }
            }

            // 找到源索引
            int sourceIndex = -1;
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].Id == _draggedRecord.Id)
                {
                    sourceIndex = i;
                    break;
                }
            }
            
            if (sourceIndex < 0)
                return;

            // 如果位置没变，直接返回
            if (sourceIndex == targetIndex || (targetIndex > sourceIndex && targetIndex <= sourceIndex + 1))
                return;

            // 移除并重新插入
            var recordToMove = records[sourceIndex];
            records.RemoveAt(sourceIndex);

            // 调整目标索引
            if (targetIndex > sourceIndex)
                targetIndex--;

            if (targetIndex < 0)
                targetIndex = 0;
            if (targetIndex > records.Count)
                targetIndex = records.Count;

            records.Insert(targetIndex, recordToMove);

            // 更新所有记录的排序值并保存
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].SortOrder != i)
                {
                    records[i].SortOrder = i;
                    _recordService.UpdateRecord(records[i], "拖拽排序");
                }
            }

            // 刷新当前视图
            LoadTodayRecords();
        }

        #endregion

        #endregion
    }
}