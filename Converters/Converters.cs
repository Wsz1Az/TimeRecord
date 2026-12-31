using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using To_Do.Models;

namespace To_Do.Converters
{
    /// <summary>
    /// 记录类型转换为显示文字
    /// </summary>
    public class RecordTypeToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is RecordType type)
            {
                return type switch
                {
                    RecordType.Todo => "待办",
                    RecordType.Note => "笔记",
                    RecordType.Done => "已完成",
                    RecordType.Plan => "计划",
                    RecordType.Ignored => "已忽略",
                    _ => "未知"
                };
            }
            return "未知";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 记录类型转换为颜色
    /// </summary>
    public class RecordTypeToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is RecordType type)
            {
                return type switch
                {
                    RecordType.Todo => "#FF6B6B",      // 红色
                    RecordType.Note => "#4ECDC4",      // 青色
                    RecordType.Done => "#95E1A3",      // 绿色
                    RecordType.Plan => "#DDA0DD",      // 紫色
                    RecordType.Ignored => "#A0A0A0",   // 灰色
                    _ => "#808080"
                };
            }
            return "#808080";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 日期格式化转换器
    /// </summary>
    public class DateFormatConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DateTime date)
            {
                var format = parameter as string ?? "yyyy-MM-dd";
                return date.ToString(format);
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str && DateTime.TryParse(str, out var date))
            {
                return date;
            }
            return DateTime.Now;
        }
    }

    /// <summary>
    /// 布尔值取反转换器
    /// </summary>
    public class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b)
            {
                return !b;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b)
            {
                return !b;
            }
            return false;
        }
    }

    /// <summary>
    /// 字符串转可见性转换器（非空字符串显示）
    /// </summary>
    public class StringToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str && !string.IsNullOrEmpty(str))
            {
                return Visibility.Visible;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 布尔值转可见性转换器
    /// </summary>
    public class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b)
            {
                // 支持反转参数
                if (parameter != null && parameter.ToString() == "Inverse")
                {
                    return b ? Visibility.Collapsed : Visibility.Visible;
                }
                return b ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility vis)
            {
                return vis == Visibility.Visible;
            }
            return false;
        }
    }

    /// <summary>
    /// 数量转可见性转换器（大于0显示）
    /// </summary>
    public class CountToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                return count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 记录类型转勾选框可见性（笔记类型不显示勾选框）
    /// </summary>
    public class RecordTypeToCheckboxVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is RecordType type)
            {
                // 笔记类型不显示勾选框
                return type == RecordType.Note ? Visibility.Collapsed : Visibility.Visible;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 记录类型转完成状态（Done或Ignored类型为已勾选）
    /// </summary>
    public class RecordTypeToDoneConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is RecordType type)
            {
                return type == RecordType.Done || type == RecordType.Ignored;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 逾期状态转换为字体颜色（逾期显示红色）
    /// </summary>
    public class OverdueToForegroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isOverdue && isOverdue)
            {
                return "#E53935"; // 红色
            }
            return parameter?.ToString() ?? "#333333"; // 默认颜色
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 逾期状态转换为标签可见性
    /// </summary>
    public class OverdueToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isOverdue && isOverdue)
            {
                return Visibility.Visible;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 重要标记转换为前景色（重要为红色）
    /// </summary>
    public class ImportantToForegroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isImportant && isImportant)
            {
                return "#DC2626"; // 红色
            }
            return parameter?.ToString() ?? "#333333"; // 默认颜色
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 重要标记转换为可见性
    /// </summary>
    public class ImportantToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isImportant && isImportant)
            {
                return Visibility.Visible;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 重要标记转换为边框颜色
    /// </summary>
    public class ImportantToBorderConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isImportant && isImportant)
            {
                return "#FEE2E2"; // 浅红色背景
            }
            return "White"; // 默认背景
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
