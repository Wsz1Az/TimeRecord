using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using To_Do.Models;

using MessageBox = System.Windows.MessageBox;
using Button = System.Windows.Controls.Button;

namespace To_Do
{
    /// <summary>
    /// TimeSettingWindow.xaml 的交互逻辑
    /// </summary>
    public partial class TimeSettingWindow : Window
    {
        /// <summary>
        /// 时间段列表
        /// </summary>
        public List<TimePeriod> TimePeriods { get; private set; } = new List<TimePeriod>();

        /// <summary>
        /// 是否设置了时间（兼容旧接口）
        /// </summary>
        public bool HasTimeSet => TimePeriods.Count > 0;

        /// <summary>
        /// 开始日期时间（兼容旧接口，返回第一个时间段的开始时间）
        /// </summary>
        public DateTime? StartDateTime => TimePeriods.Count > 0 ? TimePeriods[0].StartTime : null;

        /// <summary>
        /// 结束日期时间（兼容旧接口，返回最后一个时间段的结束时间）
        /// </summary>
        public DateTime? EndDateTime => TimePeriods.Count > 0 ? TimePeriods[^1].EndTime : null;

        /// <summary>
        /// 对话框结果
        /// </summary>
        public bool Confirmed { get; private set; }

        private ObservableCollection<TimePeriod> _displayTimePeriods = new ObservableCollection<TimePeriod>();

        public TimeSettingWindow(DateTime? startDateTime = null, DateTime? endDateTime = null, List<TimePeriod>? existingPeriods = null)
        {
            InitializeComponent();

            // 初始化时间选择器
            InitializeTimeComboBoxes();

            // 设置默认日期
            StartDatePicker.SelectedDate = DateTime.Today;
            EndDatePicker.SelectedDate = DateTime.Today;

            // 如果传入了现有时间段，加载它们
            if (existingPeriods != null && existingPeriods.Count > 0)
            {
                foreach (var period in existingPeriods)
                {
                    _displayTimePeriods.Add(period);
                }
            }
            // 兼容旧接口：如果只传入了开始/结束时间
            else if (startDateTime.HasValue && endDateTime.HasValue)
            {
                _displayTimePeriods.Add(new TimePeriod
                {
                    StartTime = startDateTime.Value,
                    EndTime = endDateTime.Value
                });
            }

            TimePeriodsList.ItemsSource = _displayTimePeriods;
            UpdateEmptyHint();
        }

        /// <summary>
        /// 初始化时间选择下拉框（精确到分钟）
        /// </summary>
        private void InitializeTimeComboBoxes()
        {
            // 小时选择：0-23
            for (int hour = 0; hour < 24; hour++)
            {
                var hourStr = $"{hour:D2}时";
                StartHourComboBox.Items.Add(hourStr);
                EndHourComboBox.Items.Add(hourStr);
            }

            // 分钟选择：0, 5, 10, 15, ... 55（每5分钟）
            for (int minute = 0; minute < 60; minute += 5)
            {
                var minuteStr = $"{minute:D2}分";
                StartMinuteComboBox.Items.Add(minuteStr);
                EndMinuteComboBox.Items.Add(minuteStr);
            }

            // 默认选择 09:00 和 18:00
            StartHourComboBox.SelectedIndex = 9;  // 09时
            StartMinuteComboBox.SelectedIndex = 0; // 00分
            EndHourComboBox.SelectedIndex = 18;   // 18时
            EndMinuteComboBox.SelectedIndex = 0;  // 00分
        }

        /// <summary>
        /// 更新空状态提示
        /// </summary>
        private void UpdateEmptyHint()
        {
            EmptyHint.Visibility = _displayTimePeriods.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 添加时间段
        /// </summary>
        private void AddTimePeriod_Click(object sender, RoutedEventArgs e)
        {
            // 验证输入
            if (!StartDatePicker.SelectedDate.HasValue || !EndDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("请选择日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (StartHourComboBox.SelectedIndex < 0 || StartMinuteComboBox.SelectedIndex < 0 ||
                EndHourComboBox.SelectedIndex < 0 || EndMinuteComboBox.SelectedIndex < 0)
            {
                MessageBox.Show("请选择时间", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 解析时间
            int startHour = StartHourComboBox.SelectedIndex;
            int startMinute = StartMinuteComboBox.SelectedIndex * 5;
            int endHour = EndHourComboBox.SelectedIndex;
            int endMinute = EndMinuteComboBox.SelectedIndex * 5;

            var startDateTime = StartDatePicker.SelectedDate.Value.Date.AddHours(startHour).AddMinutes(startMinute);
            var endDateTime = EndDatePicker.SelectedDate.Value.Date.AddHours(endHour).AddMinutes(endMinute);

            // 验证结束时间是否晚于开始时间
            if (endDateTime <= startDateTime)
            {
                MessageBox.Show("结束时间必须晚于开始时间", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 添加时间段
            var period = new TimePeriod
            {
                StartTime = startDateTime,
                EndTime = endDateTime
            };

            _displayTimePeriods.Add(period);
            UpdateEmptyHint();

            // 自动设置下一个时间段的开始时间为当前结束时间
            StartDatePicker.SelectedDate = endDateTime.Date;
            StartHourComboBox.SelectedIndex = endDateTime.Hour;
            StartMinuteComboBox.SelectedIndex = endDateTime.Minute / 5;
        }

        /// <summary>
        /// 删除时间段
        /// </summary>
        private void DeleteTimePeriod_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TimePeriod period)
            {
                _displayTimePeriods.Remove(period);
                UpdateEmptyHint();
            }
        }

        /// <summary>
        /// 清除全部时间段
        /// </summary>
        private void ClearBtn_Click(object sender, RoutedEventArgs e)
        {
            _displayTimePeriods.Clear();
            UpdateEmptyHint();

            // 重置输入
            StartDatePicker.SelectedDate = DateTime.Today;
            EndDatePicker.SelectedDate = DateTime.Today;
            StartHourComboBox.SelectedIndex = 9;
            StartMinuteComboBox.SelectedIndex = 0;
            EndHourComboBox.SelectedIndex = 18;
            EndMinuteComboBox.SelectedIndex = 0;
        }

        /// <summary>
        /// 取消按钮
        /// </summary>
        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = false;
            DialogResult = false;
        }

        /// <summary>
        /// 确定按钮
        /// </summary>
        private void OkBtn_Click(object sender, RoutedEventArgs e)
        {
            // 复制时间段列表
            TimePeriods = new List<TimePeriod>(_displayTimePeriods);

            // 按开始时间排序
            TimePeriods.Sort((a, b) => a.StartTime.CompareTo(b.StartTime));

            Confirmed = true;
            DialogResult = true;
        }
    }
}
