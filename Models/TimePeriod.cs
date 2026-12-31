using System;

namespace To_Do.Models
{
    /// <summary>
    /// 时间段实体类 - 代表一个时间段
    /// </summary>
    public class TimePeriod
    {
        /// <summary>
        /// 时间段唯一标识符
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTime EndTime { get; set; }

        /// <summary>
        /// 备注（可选）
        /// </summary>
        public string? Note { get; set; }

        /// <summary>
        /// 格式化显示
        /// </summary>
        public string DisplayText
        {
            get
            {
                if (StartTime.Date == EndTime.Date)
                {
                    // 同一天
                    return $"{StartTime:MM/dd} {StartTime:HH:mm} - {EndTime:HH:mm}";
                }
                else
                {
                    // 跨天
                    return $"{StartTime:MM/dd HH:mm} - {EndTime:MM/dd HH:mm}";
                }
            }
        }
    }
}
