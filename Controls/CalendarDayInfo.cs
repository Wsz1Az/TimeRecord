using System;
using System.Collections.Generic;
using To_Do.Models;

namespace To_Do.Controls
{
    /// <summary>
    /// 日历日期信息 - 存储每天的待办事项和计划摘要
    /// </summary>
    public class CalendarDayInfo
    {
        /// <summary>
        /// 日期
        /// </summary>
        public DateTime Date { get; set; }

        /// <summary>
        /// 待办事项数量
        /// </summary>
        public int TodoCount { get; set; }

        /// <summary>
        /// 计划数量
        /// </summary>
        public int PlanCount { get; set; }

        /// <summary>
        /// 笔记数量
        /// </summary>
        public int NoteCount { get; set; }

        /// <summary>
        /// 已完成数量
        /// </summary>
        public int DoneCount { get; set; }

        /// <summary>
        /// 总记录数
        /// </summary>
        public int TotalCount => TodoCount + PlanCount + NoteCount + DoneCount;

        /// <summary>
        /// 是否有待办事项
        /// </summary>
        public bool HasTodo => TodoCount > 0;

        /// <summary>
        /// 是否有计划
        /// </summary>
        public bool HasPlan => PlanCount > 0;

        /// <summary>
        /// 是否有笔记
        /// </summary>
        public bool HasNote => NoteCount > 0;

        /// <summary>
        /// 是否有已完成
        /// </summary>
        public bool HasDone => DoneCount > 0;

        /// <summary>
        /// 是否有任何记录
        /// </summary>
        public bool HasRecords => TotalCount > 0;

        /// <summary>
        /// 待办事项标题列表（最多3个）
        /// </summary>
        public List<string> TodoTitles { get; set; } = new();

        /// <summary>
        /// 计划标题列表（最多3个）
        /// </summary>
        public List<string> PlanTitles { get; set; } = new();

        /// <summary>
        /// 获取摘要文本
        /// </summary>
        public string Summary
        {
            get
            {
                var parts = new List<string>();
                if (TodoCount > 0) parts.Add($"📋{TodoCount}");
                if (PlanCount > 0) parts.Add($"🎯{PlanCount}");
                if (NoteCount > 0) parts.Add($"📝{NoteCount}");
                if (DoneCount > 0) parts.Add($"✅{DoneCount}");
                return string.Join(" ", parts);
            }
        }
    }
}
