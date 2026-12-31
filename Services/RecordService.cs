using System;
using System.Collections.Generic;
using System.Linq;
using To_Do.Data;
using To_Do.Models;

namespace To_Do.Services
{
    /// <summary>
    /// 记录服务 - 提供记录相关的业务逻辑
    /// </summary>
    public class RecordService
    {
        private readonly RecordRepository _repository;

        public RecordService()
        {
            _repository = new RecordRepository();
        }

        /// <summary>
        /// 创建新记录
        /// </summary>
        public Record CreateRecord(string title, string content, RecordType type, DateTime? recordDate = null, DateTime? startTime = null, DateTime? endTime = null, List<SubTask>? subTasks = null, List<TimePeriod>? timePeriods = null, RecurrenceRule? recurrence = null)
        {
            var now = DateTime.Now;
            var record = new Record
            {
                Title = title,
                Content = content,
                Type = type,
                CreatedAt = now,
                UpdatedAt = now,
                RecordDate = recordDate ?? now.Date,
                VersionNumber = 1,
                StartTime = startTime,
                EndTime = endTime,
                SubTasks = subTasks ?? new List<SubTask>(),
                TimePeriods = timePeriods ?? new List<TimePeriod>(),
                Recurrence = recurrence
            };

            _repository.Create(record);
            return record;
        }

        /// <summary>
        /// 更新记录内容
        /// </summary>
        public void UpdateRecord(Record record, string? changeNote = null)
        {
            _repository.Update(record, changeNote);
        }

        /// <summary>
        /// 删除记录（软删除）
        /// </summary>
        public void DeleteRecord(long id)
        {
            _repository.Delete(id);
        }

        /// <summary>
        /// 永久删除记录
        /// </summary>
        public void PermanentDeleteRecord(long id)
        {
            _repository.PermanentDelete(id);
        }

        /// <summary>
        /// 恢复已删除的记录
        /// </summary>
        public void RestoreRecord(long id)
        {
            _repository.Restore(id);
        }

        /// <summary>
        /// 根据ID获取记录
        /// </summary>
        public Record? GetRecord(long id)
        {
            return _repository.GetById(id);
        }

        /// <summary>
        /// 获取指定日期的记录（包括匹配该日期的周期计划）
        /// </summary>
        public List<Record> GetRecordsByDate(DateTime date)
        {
            var records = _repository.GetByDate(date);
            
            // 添加匹配该日期的周期计划（如果原始日期不是这一天）
            var recurringPlans = _repository.GetRecurringPlans();
            foreach (var plan in recurringPlans)
            {
                // 跳过已经在结果中的记录（原始日期就是这一天）
                if (records.Any(r => r.Id == plan.Id))
                    continue;
                
                // 检查是否匹配周期
                if (plan.IsDateInRecurrence(date))
                {
                    records.Add(plan);
                }
            }
            
            return records;
        }

        /// <summary>
        /// 获取日期范围内的记录
        /// </summary>
        public List<Record> GetRecordsByDateRange(DateTime startDate, DateTime endDate)
        {
            return _repository.GetByDateRange(startDate, endDate);
        }

        /// <summary>
        /// 获取指定类型的记录
        /// </summary>
        public List<Record> GetRecordsByType(RecordType type)
        {
            return _repository.GetByType(type);
        }

        /// <summary>
        /// 获取所有带周期设置的计划记录
        /// </summary>
        public List<Record> GetRecurringPlans()
        {
            return _repository.GetRecurringPlans();
        }

        /// <summary>
        /// 搜索记录
        /// </summary>
        public List<Record> SearchRecords(string keyword)
        {
            return _repository.Search(keyword);
        }

        /// <summary>
        /// 获取所有记录
        /// </summary>
        public List<Record> GetAllRecords(bool includeDeleted = false)
        {
            return _repository.GetAll(includeDeleted);
        }

        /// <summary>
        /// 获取记录的历史版本
        /// </summary>
        public List<RecordVersion> GetRecordVersions(long recordId)
        {
            return _repository.GetVersions(recordId);
        }

        /// <summary>
        /// 获取有记录的日期列表（用于日历视图）
        /// </summary>
        public List<DateTime> GetRecordDates(DateTime startDate, DateTime endDate)
        {
            return _repository.GetRecordDates(startDate, endDate);
        }

        /// <summary>
        /// 将待办事项或计划标记为已完成
        /// </summary>
        public void MarkAsDone(Record record)
        {
            if (record.Type == RecordType.Todo || record.Type == RecordType.Plan)
            {
                record.Type = RecordType.Done;
                _repository.Update(record, "标记为已完成");
            }
        }

        /// <summary>
        /// 将已完成的记录恢复为待办事项
        /// </summary>
        public void MarkAsUndone(Record record)
        {
            if (record.Type == RecordType.Done)
            {
                record.Type = RecordType.Todo;
                _repository.Update(record, "恢复为待办事项");
            }
        }

        /// <summary>
        /// 获取今日记录
        /// </summary>
        public List<Record> GetTodayRecords()
        {
            return GetRecordsByDate(DateTime.Today);
        }

        /// <summary>
        /// 获取本周记录
        /// </summary>
        public List<Record> GetThisWeekRecords()
        {
            var today = DateTime.Today;
            var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
            var endOfWeek = startOfWeek.AddDays(6);
            return GetRecordsByDateRange(startOfWeek, endOfWeek);
        }

        /// <summary>
        /// 获取本月记录
        /// </summary>
        public List<Record> GetThisMonthRecords()
        {
            var today = DateTime.Today;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);
            var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);
            return GetRecordsByDateRange(startOfMonth, endOfMonth);
        }
    }
}
