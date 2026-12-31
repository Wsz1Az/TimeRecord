using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using To_Do.Models;

using MessageBox = System.Windows.MessageBox;

namespace To_Do
{
    /// <summary>
    /// RecurrenceSettingWindow.xaml 的交互逻辑
    /// </summary>
    public partial class RecurrenceSettingWindow : Window
    {
        /// <summary>
        /// 周期规则结果
        /// </summary>
        public RecurrenceRule? Result { get; private set; }

        /// <summary>
        /// 对话框结果
        /// </summary>
        public bool Confirmed { get; private set; }

        private List<ToggleButton> _weekDayButtons = new List<ToggleButton>();
        private List<ToggleButton> _monthDayButtons = new List<ToggleButton>();
        private List<ToggleButton> _yearMonthButtons = new List<ToggleButton>();
        private List<ToggleButton> _yearDayButtons = new List<ToggleButton>();

        public RecurrenceSettingWindow(RecurrenceRule? existingRule = null)
        {
            InitializeComponent();

            InitializeControls();
            
            if (existingRule != null)
            {
                LoadExistingRule(existingRule);
            }
            else
            {
                StartDatePicker.SelectedDate = DateTime.Today;
                EndDatePicker.SelectedDate = DateTime.Today.AddYears(1);
                RecurrenceTypeComboBox.SelectedIndex = 0;
            }

            UpdatePreview();
        }

        /// <summary>
        /// 初始化控件
        /// </summary>
        private void InitializeControls()
        {
            // 初始化间隔选择
            for (int i = 1; i <= 30; i++)
            {
                IntervalComboBox.Items.Add(i);
            }
            IntervalComboBox.SelectedIndex = 0;
            IntervalComboBox.SelectionChanged += (s, e) => UpdatePreview();

            // 收集周几按钮
            _weekDayButtons = new List<ToggleButton> { DaySun, DayMon, DayTue, DayWed, DayThu, DayFri, DaySat };
            foreach (var btn in _weekDayButtons)
            {
                btn.Checked += (s, e) => UpdatePreview();
                btn.Unchecked += (s, e) => UpdatePreview();
            }

            // 创建月份日期按钮（1-31）
            for (int i = 1; i <= 31; i++)
            {
                var btn = new ToggleButton
                {
                    Content = i.ToString(),
                    Tag = i,
                    Style = (Style)FindResource("DayToggleButton"),
                    Width = 36,
                    Height = 28
                };
                btn.Checked += (s, e) => UpdatePreview();
                btn.Unchecked += (s, e) => UpdatePreview();
                _monthDayButtons.Add(btn);
                MonthDaysPanel.Children.Add(btn);
            }

            // 创建年份月份按钮（1-12月）
            var monthNames = new[] { "1月", "2月", "3月", "4月", "5月", "6月", "7月", "8月", "9月", "10月", "11月", "12月" };
            for (int i = 1; i <= 12; i++)
            {
                var btn = new ToggleButton
                {
                    Content = monthNames[i - 1],
                    Tag = i,
                    Style = (Style)FindResource("DayToggleButton"),
                    Width = 48,
                    Height = 28
                };
                btn.Checked += (s, e) => UpdatePreview();
                btn.Unchecked += (s, e) => UpdatePreview();
                _yearMonthButtons.Add(btn);
                YearMonthsPanel.Children.Add(btn);
            }

            // 创建年份日期按钮（1-31）
            for (int i = 1; i <= 31; i++)
            {
                var btn = new ToggleButton
                {
                    Content = i.ToString(),
                    Tag = i,
                    Style = (Style)FindResource("DayToggleButton"),
                    Width = 36,
                    Height = 28
                };
                btn.Checked += (s, e) => UpdatePreview();
                btn.Unchecked += (s, e) => UpdatePreview();
                _yearDayButtons.Add(btn);
                YearDaysPanel.Children.Add(btn);
            }

            // 日期选择器变化事件
            StartDatePicker.SelectedDateChanged += (s, e) => UpdatePreview();
            EndDatePicker.SelectedDateChanged += (s, e) => UpdatePreview();
        }

        /// <summary>
        /// 加载已有规则
        /// </summary>
        private void LoadExistingRule(RecurrenceRule rule)
        {
            // 设置类型
            RecurrenceTypeComboBox.SelectedIndex = (int)rule.Type;

            // 设置日期
            StartDatePicker.SelectedDate = rule.StartDate;
            if (rule.EndDate.HasValue)
            {
                EndByDateRadio.IsChecked = true;
                EndDatePicker.SelectedDate = rule.EndDate;
            }
            else
            {
                NeverEndRadio.IsChecked = true;
            }

            // 设置间隔
            if (rule.Interval > 0 && rule.Interval <= 30)
            {
                IntervalComboBox.SelectedIndex = rule.Interval - 1;
            }

            // 设置周几
            foreach (var day in rule.DaysOfWeek)
            {
                if (day >= 0 && day < _weekDayButtons.Count)
                {
                    _weekDayButtons[day].IsChecked = true;
                }
            }

            // 设置月份日期
            foreach (var day in rule.DaysOfMonth)
            {
                if (day >= 1 && day <= 31)
                {
                    _monthDayButtons[day - 1].IsChecked = true;
                }
            }

            // 设置年份月份
            foreach (var month in rule.MonthsOfYear)
            {
                if (month >= 1 && month <= 12)
                {
                    _yearMonthButtons[month - 1].IsChecked = true;
                }
            }

            // 设置年份日期
            foreach (var day in rule.DaysOfMonth)
            {
                if (day >= 1 && day <= 31)
                {
                    _yearDayButtons[day - 1].IsChecked = true;
                }
            }
        }

        /// <summary>
        /// 周期类型改变
        /// </summary>
        private void RecurrenceTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WeeklyPanel == null || MonthlyPanel == null || YearlyPanel == null || 
                IntervalPanel == null || EndSettingPanel == null)
                return;
                
            if (RecurrenceTypeComboBox.SelectedItem is ComboBoxItem item)
            {
                var type = item.Tag?.ToString();
                
                // 隐藏所有面板
                WeeklyPanel.Visibility = Visibility.Collapsed;
                MonthlyPanel.Visibility = Visibility.Collapsed;
                YearlyPanel.Visibility = Visibility.Collapsed;
                IntervalPanel.Visibility = Visibility.Collapsed;
                EndSettingPanel.Visibility = Visibility.Collapsed;

                switch (type)
                {
                    case "None":
                        // 不重复，不显示任何设置
                        break;
                    case "Daily":
                        IntervalPanel.Visibility = Visibility.Visible;
                        IntervalUnitText.Text = "天";
                        EndSettingPanel.Visibility = Visibility.Visible;
                        break;
                    case "Weekdays":
                        EndSettingPanel.Visibility = Visibility.Visible;
                        break;
                    case "Weekly":
                        WeeklyPanel.Visibility = Visibility.Visible;
                        IntervalPanel.Visibility = Visibility.Visible;
                        IntervalUnitText.Text = "周";
                        EndSettingPanel.Visibility = Visibility.Visible;
                        break;
                    case "Monthly":
                        MonthlyPanel.Visibility = Visibility.Visible;
                        IntervalPanel.Visibility = Visibility.Visible;
                        IntervalUnitText.Text = "月";
                        EndSettingPanel.Visibility = Visibility.Visible;
                        break;
                    case "Yearly":
                        YearlyPanel.Visibility = Visibility.Visible;
                        EndSettingPanel.Visibility = Visibility.Visible;
                        break;
                }

                UpdatePreview();
            }
        }

        /// <summary>
        /// 结束选项改变
        /// </summary>
        private void EndOption_Changed(object sender, RoutedEventArgs e)
        {
            if (EndDatePicker != null && EndByDateRadio != null)
            {
                EndDatePicker.IsEnabled = EndByDateRadio.IsChecked == true;
            }
            UpdatePreview();
        }

        /// <summary>
        /// 更新预览
        /// </summary>
        private void UpdatePreview()
        {
            if (PreviewText == null || RecurrenceTypeComboBox == null)
                return;
                
            var rule = BuildRule();
            if (rule != null)
            {
                PreviewText.Text = rule.DisplayText;
            }
            else
            {
                PreviewText.Text = "不重复";
            }
        }

        /// <summary>
        /// 构建规则
        /// </summary>
        private RecurrenceRule? BuildRule()
        {
            if (RecurrenceTypeComboBox.SelectedItem is not ComboBoxItem item)
                return null;

            var typeStr = item.Tag?.ToString();
            if (typeStr == "None" || string.IsNullOrEmpty(typeStr))
                return null;

            var rule = new RecurrenceRule
            {
                StartDate = StartDatePicker.SelectedDate ?? DateTime.Today,
                EndDate = EndByDateRadio.IsChecked == true ? EndDatePicker.SelectedDate : null,
                Interval = (int)(IntervalComboBox.SelectedItem ?? 1)
            };

            rule.Type = typeStr switch
            {
                "Daily" => RecurrenceType.Daily,
                "Weekdays" => RecurrenceType.Weekdays,
                "Weekly" => RecurrenceType.Weekly,
                "Monthly" => RecurrenceType.Monthly,
                "Yearly" => RecurrenceType.Yearly,
                _ => RecurrenceType.None
            };

            // 收集选中的周几
            rule.DaysOfWeek = _weekDayButtons
                .Where(b => b.IsChecked == true)
                .Select(b => int.Parse(b.Tag?.ToString() ?? "0"))
                .ToList();

            // 收集选中的月份日期
            if (rule.Type == RecurrenceType.Yearly)
            {
                rule.DaysOfMonth = _yearDayButtons
                    .Where(b => b.IsChecked == true)
                    .Select(b => int.Parse(b.Tag?.ToString() ?? "1"))
                    .ToList();
            }
            else
            {
                rule.DaysOfMonth = _monthDayButtons
                    .Where(b => b.IsChecked == true)
                    .Select(b => int.Parse(b.Tag?.ToString() ?? "1"))
                    .ToList();
            }

            // 收集选中的月份
            rule.MonthsOfYear = _yearMonthButtons
                .Where(b => b.IsChecked == true)
                .Select(b => int.Parse(b.Tag?.ToString() ?? "1"))
                .ToList();

            return rule;
        }

        /// <summary>
        /// 清除设置
        /// </summary>
        private void ClearBtn_Click(object sender, RoutedEventArgs e)
        {
            Result = null;
            Confirmed = true;
            DialogResult = true;
        }

        /// <summary>
        /// 取消
        /// </summary>
        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = false;
            DialogResult = false;
        }

        /// <summary>
        /// 确定
        /// </summary>
        private void OkBtn_Click(object sender, RoutedEventArgs e)
        {
            var rule = BuildRule();

            // 验证
            if (rule != null)
            {
                if (rule.Type == RecurrenceType.Weekly && rule.DaysOfWeek.Count == 0)
                {
                    MessageBox.Show("请至少选择一天", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (rule.Type == RecurrenceType.Monthly && rule.DaysOfMonth.Count == 0)
                {
                    MessageBox.Show("请至少选择一个日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (rule.Type == RecurrenceType.Yearly && (rule.MonthsOfYear.Count == 0 || rule.DaysOfMonth.Count == 0))
                {
                    MessageBox.Show("请选择月份和日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (rule.EndDate.HasValue && rule.EndDate.Value < rule.StartDate)
                {
                    MessageBox.Show("结束日期不能早于开始日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            Result = rule;
            Confirmed = true;
            DialogResult = true;
        }
    }
}
