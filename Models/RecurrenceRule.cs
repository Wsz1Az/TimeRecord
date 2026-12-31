using System;
using System.Collections.Generic;
using System.Linq;

namespace To_Do.Models
{
    /// <summary>
    /// 周期类型枚举
    /// </summary>
    public enum RecurrenceType
    {
        /// <summary>
        /// 不重复（单次）
        /// </summary>
        None = 0,

        /// <summary>
        /// 每天
        /// </summary>
        Daily = 1,

        /// <summary>
        /// 每工作日（周一到周五）
        /// </summary>
        Weekdays = 2,

        /// <summary>
        /// 每周（指定周几）
        /// </summary>
        Weekly = 3,

        /// <summary>
        /// 每月（指定日期）
        /// </summary>
        Monthly = 4,

        /// <summary>
        /// 每年（指定月日）
        /// </summary>
        Yearly = 5,

        /// <summary>
        /// 自定义
        /// </summary>
        Custom = 6
    }

    /// <summary>
    /// 周期规则实体类
    /// </summary>
    public class RecurrenceRule
    {
        /// <summary>
        /// 周期类型
        /// </summary>
        public RecurrenceType Type { get; set; } = RecurrenceType.None;

        /// <summary>
        /// 开始日期
        /// </summary>
        public DateTime StartDate { get; set; } = DateTime.Today;

        /// <summary>
        /// 结束日期（null表示永不结束）
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// 间隔数量（如每2天、每3周）
        /// </summary>
        public int Interval { get; set; } = 1;

        /// <summary>
        /// 选中的周几（0=周日, 1=周一, ..., 6=周六）
        /// 用于Weekly和Custom类型
        /// </summary>
        public List<int> DaysOfWeek { get; set; } = new List<int>();

        /// <summary>
        /// 选中的日期（1-31）
        /// 用于Monthly类型
        /// </summary>
        public List<int> DaysOfMonth { get; set; } = new List<int>();

        /// <summary>
        /// 选中的月份（1-12）
        /// 用于Yearly类型
        /// </summary>
        public List<int> MonthsOfYear { get; set; } = new List<int>();

        /// <summary>
        /// 获取规则的显示文本
        /// </summary>
        public string DisplayText
        {
            get
            {
                var endText = EndDate.HasValue ? $"至 {EndDate.Value:yyyy/MM/dd}" : "永不结束";
                
                return Type switch
                {
                    RecurrenceType.None => "不重复",
                    RecurrenceType.Daily => Interval == 1 ? $"每天 ({endText})" : $"每{Interval}天 ({endText})",
                    RecurrenceType.Weekdays => $"每个工作日 ({endText})",
                    RecurrenceType.Weekly => GetWeeklyText(endText),
                    RecurrenceType.Monthly => GetMonthlyText(endText),
                    RecurrenceType.Yearly => GetYearlyText(endText),
                    RecurrenceType.Custom => $"自定义 ({endText})",
                    _ => "未知"
                };
            }
        }

        private string GetWeeklyText(string endText)
        {
            if (DaysOfWeek.Count == 0) return $"每周 ({endText})";
            
            var dayNames = new[] { "日", "一", "二", "三", "四", "五", "六" };
            var days = DaysOfWeek.OrderBy(d => d).Select(d => $"周{dayNames[d]}").ToList();
            var intervalText = Interval == 1 ? "每周" : $"每{Interval}周";
            return $"{intervalText} {string.Join("、", days)} ({endText})";
        }

        private string GetMonthlyText(string endText)
        {
            if (DaysOfMonth.Count == 0) return $"每月 ({endText})";
            
            var days = DaysOfMonth.OrderBy(d => d).Select(d => $"{d}日").ToList();
            var intervalText = Interval == 1 ? "每月" : $"每{Interval}月";
            return $"{intervalText} {string.Join("、", days)} ({endText})";
        }

        private string GetYearlyText(string endText)
        {
            if (MonthsOfYear.Count == 0 || DaysOfMonth.Count == 0) return $"每年 ({endText})";
            
            var months = MonthsOfYear.OrderBy(m => m).Select(m => $"{m}月").ToList();
            var days = DaysOfMonth.OrderBy(d => d).Select(d => $"{d}日").ToList();
            return $"每年 {string.Join("、", months)} {string.Join("、", days)} ({endText})";
        }

        /// <summary>
        /// 检查指定日期是否在周期内
        /// </summary>
        public bool IsDateInRecurrence(DateTime date)
        {
            var checkDate = date.Date;
            var startDate = StartDate.Date;

            // 日期在开始日期之前
            if (checkDate < startDate) return false;

            // 日期在结束日期之后
            if (EndDate.HasValue && checkDate > EndDate.Value.Date) return false;

            return Type switch
            {
                RecurrenceType.None => checkDate == startDate,
                RecurrenceType.Daily => IsDailyMatch(checkDate, startDate),
                RecurrenceType.Weekdays => IsWeekday(checkDate) && IsDailyMatch(checkDate, startDate),
                RecurrenceType.Weekly => IsWeeklyMatch(checkDate, startDate),
                RecurrenceType.Monthly => IsMonthlyMatch(checkDate, startDate),
                RecurrenceType.Yearly => IsYearlyMatch(checkDate),
                RecurrenceType.Custom => IsCustomMatch(checkDate, startDate),
                _ => false
            };
        }

        private bool IsDailyMatch(DateTime checkDate, DateTime startDate)
        {
            var daysDiff = (checkDate - startDate).Days;
            return daysDiff >= 0 && daysDiff % Interval == 0;
        }

        private bool IsWeekday(DateTime date)
        {
            return date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday;
        }

        private bool IsWeeklyMatch(DateTime checkDate, DateTime startDate)
        {
            // 检查是否是选中的周几
            var dayOfWeek = (int)checkDate.DayOfWeek;
            if (!DaysOfWeek.Contains(dayOfWeek)) return false;

            // 检查周数间隔
            if (Interval <= 1) return true;

            // 计算周数差
            var startOfWeek = startDate.AddDays(-(int)startDate.DayOfWeek);
            var checkOfWeek = checkDate.AddDays(-(int)checkDate.DayOfWeek);
            var weeksDiff = (checkOfWeek - startOfWeek).Days / 7;
            return weeksDiff >= 0 && weeksDiff % Interval == 0;
        }

        private bool IsMonthlyMatch(DateTime checkDate, DateTime startDate)
        {
            // 检查是否是选中的日期
            if (!DaysOfMonth.Contains(checkDate.Day)) return false;

            // 检查月份间隔
            if (Interval <= 1) return true;

            var monthsDiff = (checkDate.Year - startDate.Year) * 12 + checkDate.Month - startDate.Month;
            return monthsDiff >= 0 && monthsDiff % Interval == 0;
        }

        private bool IsYearlyMatch(DateTime checkDate)
        {
            // 检查月份和日期
            return MonthsOfYear.Contains(checkDate.Month) && DaysOfMonth.Contains(checkDate.Day);
        }

        private bool IsCustomMatch(DateTime checkDate, DateTime startDate)
        {
            // 自定义模式：结合周几判断
            if (DaysOfWeek.Count > 0)
            {
                var dayOfWeek = (int)checkDate.DayOfWeek;
                return DaysOfWeek.Contains(dayOfWeek);
            }
            return false;
        }

        /// <summary>
        /// 获取指定日期范围内的所有匹配日期
        /// </summary>
        public List<DateTime> GetOccurrences(DateTime rangeStart, DateTime rangeEnd)
        {
            var occurrences = new List<DateTime>();
            var current = rangeStart.Date;

            while (current <= rangeEnd.Date)
            {
                if (IsDateInRecurrence(current))
                {
                    occurrences.Add(current);
                }
                current = current.AddDays(1);
            }

            return occurrences;
        }
    }
}
