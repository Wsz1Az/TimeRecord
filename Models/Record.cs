using System;
using System.Collections.Generic;
using System.Linq;

namespace To_Do.Models
{
    /// <summary>
    /// 记录实体类 - 代表用户创建的一条记录
    /// </summary>
    public class Record
    {
        /// <summary>
        /// 记录唯一标识符
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// 记录标题
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// 记录类型：Todo（待办）、Note（笔记）、Done（已完成）、Plan（计划）
        /// </summary>
        public RecordType Type { get; set; } = RecordType.Note;

        /// <summary>
        /// 记录创建时间（不可修改）
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 记录最后更新时间
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// 记录关联的日期（用户指定的日期，用于日历视图）
        /// </summary>
        public DateTime RecordDate { get; set; }

        /// <summary>
        /// 是否已删除（软删除标记）
        /// </summary>
        public bool IsDeleted { get; set; } = false;

        /// <summary>
        /// 删除时间
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// 当前内容（最新版本的内容）
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// 版本号（每次修改递增）
        /// </summary>
        public int VersionNumber { get; set; } = 1;

        /// <summary>
        /// 开始时间（用于待办事项的时间段设置，保留兼容性）
        /// </summary>
        public DateTime? StartTime { get; set; }

        /// <summary>
        /// 结束时间（用于待办事项的时间段设置，保留兼容性）
        /// </summary>
        public DateTime? EndTime { get; set; }

        /// <summary>
        /// 多时间段列表
        /// </summary>
        public List<TimePeriod> TimePeriods { get; set; } = new List<TimePeriod>();

        /// <summary>
        /// 时间段JSON字符串（用于数据库存储）
        /// </summary>
        public string TimePeriodsJson { get; set; } = "[]";

        /// <summary>
        /// 子任务列表（JSON序列化存储）
        /// </summary>
        public List<SubTask> SubTasks { get; set; } = new List<SubTask>();

        /// <summary>
        /// 子任务JSON字符串（用于数据库存储）
        /// </summary>
        public string SubTasksJson { get; set; } = "[]";

        /// <summary>
        /// 周期规则（用于计划类型）
        /// </summary>
        public RecurrenceRule? Recurrence { get; set; }

        /// <summary>
        /// 周期规则JSON字符串（用于数据库存储）
        /// </summary>
        public string RecurrenceJson { get; set; } = "";

        /// <summary>
        /// 周期计划中已完成的日期列表
        /// </summary>
        public List<DateTime> CompletedDates { get; set; } = new List<DateTime>();

        /// <summary>
        /// 已完成日期JSON字符串（用于数据库存储）
        /// </summary>
        public string CompletedDatesJson { get; set; } = "[]";

        /// <summary>
        /// 备注（普通记录使用）
        /// </summary>
        public string Note { get; set; } = "";

        /// <summary>
        /// 按日期存储的备注（周期计划使用，每天备注独立）
        /// </summary>
        public Dictionary<string, string> DailyNotes { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// 按日期备注JSON字符串（用于数据库存储）
        /// </summary>
        public string DailyNotesJson { get; set; } = "{}";

        /// <summary>
        /// 按日期存储的子任务完成状态（周期计划使用，key为日期字符串，value为已完成的子任务ID列表）
        /// </summary>
        public Dictionary<string, List<string>> DailySubTaskStates { get; set; } = new Dictionary<string, List<string>>();

        /// <summary>
        /// 按日期子任务状态JSON字符串（用于数据库存储）
        /// </summary>
        public string DailySubTaskStatesJson { get; set; } = "{}";

        /// <summary>
        /// 是否为重要任务（重要任务显示在列表最上方，红色标记）
        /// </summary>
        public bool IsImportant { get; set; } = false;

        /// <summary>
        /// 排序顺序（用于手动排序，数值越小越靠前）
        /// </summary>
        public int SortOrder { get; set; } = 0;

        /// <summary>
        /// 附件列表
        /// </summary>
        public List<Attachment> Attachments { get; set; } = new List<Attachment>();

        /// <summary>
        /// 附件JSON字符串（用于数据库存储）
        /// </summary>
        public string AttachmentsJson { get; set; } = "[]";

        /// <summary>
        /// 获取指定日期的备注（用于周期计划）
        /// </summary>
        public string GetNoteForDate(DateTime date)
        {
            var key = date.ToString("yyyy-MM-dd");
            return DailyNotes.TryGetValue(key, out var note) ? note : "";
        }

        /// <summary>
        /// 设置指定日期的备注（用于周期计划）
        /// </summary>
        public void SetNoteForDate(DateTime date, string note)
        {
            var key = date.ToString("yyyy-MM-dd");
            if (string.IsNullOrWhiteSpace(note))
            {
                DailyNotes.Remove(key);
            }
            else
            {
                DailyNotes[key] = note;
            }
        }

        /// <summary>
        /// 获取指定日期的子任务完成状态（用于周期计划）
        /// </summary>
        public List<string> GetCompletedSubTaskIdsForDate(DateTime date)
        {
            var key = date.ToString("yyyy-MM-dd");
            return DailySubTaskStates.TryGetValue(key, out var ids) ? ids : new List<string>();
        }

        /// <summary>
        /// 设置指定日期的子任务完成状态（用于周期计划）
        /// </summary>
        public void SetSubTaskCompletedForDate(DateTime date, string subTaskId, bool completed)
        {
            var key = date.ToString("yyyy-MM-dd");
            if (!DailySubTaskStates.ContainsKey(key))
            {
                DailySubTaskStates[key] = new List<string>();
            }

            if (completed)
            {
                if (!DailySubTaskStates[key].Contains(subTaskId))
                {
                    DailySubTaskStates[key].Add(subTaskId);
                }
            }
            else
            {
                DailySubTaskStates[key].Remove(subTaskId);
            }

            // 清理空列表
            if (DailySubTaskStates[key].Count == 0)
            {
                DailySubTaskStates.Remove(key);
            }
        }

        /// <summary>
        /// 检查指定日期的子任务是否完成（用于周期计划）
        /// </summary>
        public bool IsSubTaskCompletedForDate(DateTime date, string subTaskId)
        {
            var key = date.ToString("yyyy-MM-dd");
            return DailySubTaskStates.TryGetValue(key, out var ids) && ids.Contains(subTaskId);
        }

        /// <summary>
        /// 是否所有子任务都已完成
        /// </summary>
        public bool AllSubTasksCompleted => SubTasks.Count == 0 || SubTasks.TrueForAll(s => s.IsCompleted);

        /// <summary>
        /// 已完成子任务数量（考虑周期计划的每日独立状态）
        /// </summary>
        public int CompletedSubTaskCount
        {
            get
            {
                // 周期计划且有上下文日期时，使用每日独立状态
                if (Type == RecordType.Plan && Recurrence != null && Recurrence.Type != RecurrenceType.None && ContextDate.HasValue)
                {
                    return SubTasks.Count(s => IsSubTaskCompletedForDate(ContextDate.Value, s.Id.ToString()));
                }
                // 其他情况使用原始子任务状态
                return SubTasks.FindAll(s => s.IsCompleted).Count;
            }
        }

        /// <summary>
        /// 获取当前上下文日期的子任务视图（周期计划使用）
        /// </summary>
        public List<SubTask> SubTasksForContext
        {
            get
            {
                // 周期计划且有上下文日期时，返回带有当日完成状态的副本
                if (Type == RecordType.Plan && Recurrence != null && Recurrence.Type != RecurrenceType.None && ContextDate.HasValue)
                {
                    return SubTasks.Select(s => new SubTask
                    {
                        Id = s.Id,
                        Title = s.Title,
                        CreatedAt = s.CreatedAt,
                        CompletedAt = s.CompletedAt,
                        IsCompleted = IsSubTaskCompletedForDate(ContextDate.Value, s.Id.ToString())
                    }).ToList();
                }
                // 其他情况返回原始列表
                return SubTasks;
            }
        }

        /// <summary>
        /// 检查指定日期是否已完成（用于周期计划）
        /// </summary>
        public bool IsDateCompleted(DateTime date)
        {
            return CompletedDates.Exists(d => d.Date == date.Date);
        }

        /// <summary>
        /// 标记指定日期为已完成
        /// </summary>
        public void MarkDateCompleted(DateTime date)
        {
            if (!IsDateCompleted(date))
            {
                CompletedDates.Add(date.Date);
            }
        }

        /// <summary>
        /// 取消指定日期的完成状态
        /// </summary>
        public void UnmarkDateCompleted(DateTime date)
        {
            CompletedDates.RemoveAll(d => d.Date == date.Date);
        }

        /// <summary>
        /// UI上下文日期（用于列表显示时判断周期计划的完成状态）
        /// 此属性不会存储到数据库
        /// </summary>
        public DateTime? ContextDate { get; set; }

        /// <summary>
        /// 当前上下文是否已完成（用于UI绑定）
        /// 对于周期计划，检查ContextDate是否在已完成日期列表中
        /// 对于其他类型，检查Type是否为Done
        /// </summary>
        public bool IsCompletedInContext
        {
            get
            {
                // 周期计划特殊处理
                if (Type == RecordType.Plan && Recurrence != null && Recurrence.Type != RecurrenceType.None)
                {
                    if (ContextDate.HasValue)
                    {
                        return IsDateCompleted(ContextDate.Value);
                    }
                    return false;
                }
                // 其他类型根据Type判断
                return Type == RecordType.Done || Type == RecordType.Ignored;
            }
        }

        /// <summary>
        /// 判断是否逾期（用于UI显示）
        /// 对于待办事项和计划，如果记录日期早于今天且未完成，则为逾期
        /// </summary>
        public bool IsOverdue
        {
            get
            {
                // 已完成、已忽略或笔记类型不算逾期
                if (Type == RecordType.Done || Type == RecordType.Ignored || Type == RecordType.Note)
                {
                    return false;
                }

                // 周期计划特殊处理：检查当前上下文日期
                if (Type == RecordType.Plan && Recurrence != null && Recurrence.Type != RecurrenceType.None)
                {
                    if (ContextDate.HasValue)
                    {
                        // 如果上下文日期已完成，不算逾期
                        if (IsDateCompleted(ContextDate.Value))
                        {
                            return false;
                        }
                        // 如果上下文日期早于今天，算逾期
                        return ContextDate.Value.Date < DateTime.Today;
                    }
                    return false;
                }

                // 普通待办和计划：记录日期早于今天且未完成
                return RecordDate.Date < DateTime.Today;
            }
        }

        /// <summary>
        /// 检查指定日期是否在此记录的周期内
        /// </summary>
        public bool IsDateInRecurrence(DateTime date)
        {
            if (Recurrence == null || Recurrence.Type == RecurrenceType.None)
            {
                return RecordDate.Date == date.Date;
            }
            return Recurrence.IsDateInRecurrence(date);
        }
    }

    /// <summary>
    /// 记录类型枚举
    /// </summary>
    public enum RecordType
    {
        /// <summary>
        /// 待办事项
        /// </summary>
        Todo = 0,

        /// <summary>
        /// 笔记/想法
        /// </summary>
        Note = 1,

        /// <summary>
        /// 已完成事项
        /// </summary>
        Done = 2,

        /// <summary>
        /// 未来计划
        /// </summary>
        Plan = 3,

        /// <summary>
        /// 已忽略（未完成但不再处理）
        /// </summary>
        Ignored = 4
    }
}
