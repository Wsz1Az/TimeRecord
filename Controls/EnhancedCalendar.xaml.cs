using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using To_Do.Models;

using UserControl = System.Windows.Controls.UserControl;
using Button = System.Windows.Controls.Button;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace To_Do.Controls
{
    /// <summary>
    /// EnhancedCalendar.xaml 的交互逻辑
    /// </summary>
    public partial class EnhancedCalendar : UserControl
    {
        private DateTime _currentMonth;
        private DateTime _selectedDate;
        private Dictionary<DateTime, CalendarDayInfo> _dayInfoCache = new();

        /// <summary>
        /// 日期选择改变事件
        /// </summary>
        public event EventHandler<DateTime>? DateSelected;

        /// <summary>
        /// 月份改变事件（用于加载数据）
        /// </summary>
        public event EventHandler<DateTime>? MonthChanged;

        /// <summary>
        /// 当前选中的日期
        /// </summary>
        public DateTime SelectedDate
        {
            get => _selectedDate;
            set
            {
                _selectedDate = value;
                if (_currentMonth.Year != value.Year || _currentMonth.Month != value.Month)
                {
                    _currentMonth = new DateTime(value.Year, value.Month, 1);
                }
                RefreshCalendar();
            }
        }

        /// <summary>
        /// 当前显示的月份
        /// </summary>
        public DateTime CurrentMonth
        {
            get => _currentMonth;
            set
            {
                _currentMonth = new DateTime(value.Year, value.Month, 1);
                RefreshCalendar();
                MonthChanged?.Invoke(this, _currentMonth);
            }
        }

        public EnhancedCalendar()
        {
            InitializeComponent();
            _currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _selectedDate = DateTime.Today;
            RefreshCalendar();
        }

        /// <summary>
        /// 更新某天的信息
        /// </summary>
        public void UpdateDayInfo(DateTime date, CalendarDayInfo info)
        {
            _dayInfoCache[date.Date] = info;
            RefreshCalendar();
        }

        /// <summary>
        /// 批量更新日期信息
        /// </summary>
        public void UpdateDayInfoBatch(Dictionary<DateTime, CalendarDayInfo> infos)
        {
            foreach (var kvp in infos)
            {
                _dayInfoCache[kvp.Key.Date] = kvp.Value;
            }
            RefreshCalendar();
        }

        /// <summary>
        /// 清除缓存
        /// </summary>
        public void ClearCache()
        {
            _dayInfoCache.Clear();
        }

        /// <summary>
        /// 刷新日历
        /// </summary>
        private void RefreshCalendar()
        {
            CalendarGrid.Children.Clear();
            MonthYearText.Text = _currentMonth.ToString("yyyy年MM月");

            // 计算月初是星期几 (Sunday = 0, Monday = 1, ... Saturday = 6)
            var firstDayOfMonth = new DateTime(_currentMonth.Year, _currentMonth.Month, 1);
            var startDayOfWeek = (int)firstDayOfMonth.DayOfWeek;
            var daysInMonth = DateTime.DaysInMonth(_currentMonth.Year, _currentMonth.Month);

            // 上个月的天数
            var prevMonth = _currentMonth.AddMonths(-1);
            var daysInPrevMonth = DateTime.DaysInMonth(prevMonth.Year, prevMonth.Month);

            // 填充上个月的日期（从月初所在周的周日开始）
            for (int i = 0; i < startDayOfWeek; i++)
            {
                var day = daysInPrevMonth - startDayOfWeek + 1 + i;
                var date = new DateTime(prevMonth.Year, prevMonth.Month, day);
                AddDayCell(date, isCurrentMonth: false);
            }

            // 填充本月日期
            for (int day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(_currentMonth.Year, _currentMonth.Month, day);
                AddDayCell(date, isCurrentMonth: true);
            }

            // 填充下个月的日期
            var cellsToFill = 42 - CalendarGrid.Children.Count; // 6行 x 7列 = 42
            var nextMonth = _currentMonth.AddMonths(1);
            for (int day = 1; day <= cellsToFill; day++)
            {
                var date = new DateTime(nextMonth.Year, nextMonth.Month, day);
                AddDayCell(date, isCurrentMonth: false);
            }
        }

        /// <summary>
        /// 添加日期单元格
        /// </summary>
        private void AddDayCell(DateTime date, bool isCurrentMonth)
        {
            var dayInfo = _dayInfoCache.TryGetValue(date.Date, out var info) ? info : null;
            var isToday = date.Date == DateTime.Today;
            var isSelected = date.Date == _selectedDate.Date;

            var button = new Button
            {
                Tag = date,
                Cursor = System.Windows.Input.Cursors.Hand,
                Margin = new Thickness(1),
                MinHeight = 55
            };

            // 根据状态设置背景色
            if (isSelected)
            {
                button.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4A90D9"));
            }
            else if (isToday)
            {
                button.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E3F2FD"));
            }
            else if (!isCurrentMonth)
            {
                button.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8F8F8"));
            }
            else
            {
                button.Background = Brushes.White;
            }

            // 创建内容
            var contentGrid = new Grid();
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // 日期数字
            var dayText = new TextBlock
            {
                Text = date.Day.ToString(),
                FontSize = 13,
                FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal,
                Foreground = isSelected ? Brushes.White : 
                             (isCurrentMonth ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333")) : 
                                               new SolidColorBrush((Color)ColorConverter.ConvertFromString("#AAAAAA"))),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 2)
            };
            Grid.SetRow(dayText, 0);
            contentGrid.Children.Add(dayText);

            // 如果有记录，显示指示器
            if (dayInfo != null && dayInfo.HasRecords)
            {
                var indicatorPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 0, 0, 2)
                };

                // 待办事项指示器（红色）
                if (dayInfo.HasTodo)
                {
                    indicatorPanel.Children.Add(CreateIndicator("#FF6B6B", dayInfo.TodoCount));
                }

                // 计划指示器（紫色）
                if (dayInfo.HasPlan)
                {
                    indicatorPanel.Children.Add(CreateIndicator("#DDA0DD", dayInfo.PlanCount));
                }

                // 笔记指示器（青色）
                if (dayInfo.HasNote)
                {
                    indicatorPanel.Children.Add(CreateIndicator("#4ECDC4", dayInfo.NoteCount));
                }

                // 已完成指示器（绿色）
                if (dayInfo.HasDone)
                {
                    indicatorPanel.Children.Add(CreateIndicator("#95E1A3", dayInfo.DoneCount));
                }

                Grid.SetRow(indicatorPanel, 1);
                contentGrid.Children.Add(indicatorPanel);
            }

            button.Content = contentGrid;
            button.Click += DayButton_Click;

            // 设置按钮模板
            button.Template = CreateButtonTemplate(isSelected);

            CalendarGrid.Children.Add(button);
        }

        /// <summary>
        /// 创建指示器圆点
        /// </summary>
        private Border CreateIndicator(string color, int count)
        {
            var border = new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
                Margin = new Thickness(1, 0, 1, 0),
                ToolTip = $"{count} 项"
            };
            return border;
        }

        /// <summary>
        /// 创建按钮模板
        /// </summary>
        private ControlTemplate CreateButtonTemplate(bool isSelected)
        {
            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")));
            borderFactory.SetValue(Border.BorderThicknessProperty, new Thickness(0.5));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            borderFactory.Name = "DayBorder";

            var contentPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            contentPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            contentPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Stretch);

            borderFactory.AppendChild(contentPresenter);
            template.VisualTree = borderFactory;

            // 添加鼠标悬停触发器
            var trigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            if (!isSelected)
            {
                trigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F7FF")), "DayBorder"));
            }
            template.Triggers.Add(trigger);

            return template;
        }

        /// <summary>
        /// 日期按钮点击事件
        /// </summary>
        private void DayButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DateTime date)
            {
                _selectedDate = date;
                if (date.Month != _currentMonth.Month)
                {
                    _currentMonth = new DateTime(date.Year, date.Month, 1);
                    MonthChanged?.Invoke(this, _currentMonth);
                }
                RefreshCalendar();
                DateSelected?.Invoke(this, date);
            }
        }

        /// <summary>
        /// 上一月按钮
        /// </summary>
        private void PrevMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentMonth = _currentMonth.AddMonths(-1);
            RefreshCalendar();
            MonthChanged?.Invoke(this, _currentMonth);
        }

        /// <summary>
        /// 下一月按钮
        /// </summary>
        private void NextMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentMonth = _currentMonth.AddMonths(1);
            RefreshCalendar();
            MonthChanged?.Invoke(this, _currentMonth);
        }
    }
}
