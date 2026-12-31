using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using To_Do.Models;

namespace To_Do.Data
{
    /// <summary>
    /// 记录数据访问仓库
    /// </summary>
    public class RecordRepository
    {
        /// <summary>
        /// 创建新记�?
        /// </summary>
        public long Create(Record record)
        {
            using var connection = DatabaseManager.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                // 插入记录
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = @"
                    INSERT INTO Records (Title, Content, Type, CreatedAt, UpdatedAt, RecordDate, VersionNumber, StartTime, EndTime, SubTasksJson, TimePeriodsJson, RecurrenceJson, CompletedDatesJson, Note, DailyNotesJson, DailySubTaskStatesJson, IsImportant, AttachmentsJson, SortOrder)
                    VALUES (@Title, @Content, @Type, @CreatedAt, @UpdatedAt, @RecordDate, @VersionNumber, @StartTime, @EndTime, @SubTasksJson, @TimePeriodsJson, @RecurrenceJson, @CompletedDatesJson, @Note, @DailyNotesJson, @DailySubTaskStatesJson, @IsImportant, @AttachmentsJson, @SortOrder);
                    SELECT last_insert_rowid();
                ";

                command.Parameters.AddWithValue("@Title", record.Title);
                command.Parameters.AddWithValue("@Content", record.Content);
                command.Parameters.AddWithValue("@Type", (int)record.Type);
                command.Parameters.AddWithValue("@CreatedAt", record.CreatedAt.ToString("O"));
                command.Parameters.AddWithValue("@UpdatedAt", record.UpdatedAt.ToString("O"));
                command.Parameters.AddWithValue("@RecordDate", record.RecordDate.Date.ToString("yyyy-MM-dd"));
                command.Parameters.AddWithValue("@VersionNumber", record.VersionNumber);
                command.Parameters.AddWithValue("@StartTime", record.StartTime.HasValue ? record.StartTime.Value.ToString("O") : (object)DBNull.Value);
                command.Parameters.AddWithValue("@EndTime", record.EndTime.HasValue ? record.EndTime.Value.ToString("O") : (object)DBNull.Value);
                command.Parameters.AddWithValue("@SubTasksJson", JsonSerializer.Serialize(record.SubTasks));
                command.Parameters.AddWithValue("@TimePeriodsJson", JsonSerializer.Serialize(record.TimePeriods));
                command.Parameters.AddWithValue("@RecurrenceJson", record.Recurrence != null ? JsonSerializer.Serialize(record.Recurrence) : "");
                command.Parameters.AddWithValue("@CompletedDatesJson", JsonSerializer.Serialize(record.CompletedDates));
                command.Parameters.AddWithValue("@Note", record.Note ?? "");
                command.Parameters.AddWithValue("@DailyNotesJson", JsonSerializer.Serialize(record.DailyNotes));
                command.Parameters.AddWithValue("@DailySubTaskStatesJson", JsonSerializer.Serialize(record.DailySubTaskStates));
                command.Parameters.AddWithValue("@IsImportant", record.IsImportant ? 1 : 0);
                command.Parameters.AddWithValue("@AttachmentsJson", JsonSerializer.Serialize(record.Attachments));
                command.Parameters.AddWithValue("@SortOrder", record.SortOrder);

                var id = (long)command.ExecuteScalar()!;
                record.Id = id;

                // 创建初始版本
                CreateVersion(connection, transaction, new RecordVersion
                {
                    RecordId = id,
                    VersionNumber = 1,
                    Title = record.Title,
                    Content = record.Content,
                    Type = record.Type,
                    CreatedAt = record.CreatedAt,
                    ChangeNote = "初始创建"
                });

                transaction.Commit();
                return id;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>
        /// 更新记录（自动创建新版本�?
        /// </summary>
        public void Update(Record record, string? changeNote = null)
        {
            using var connection = DatabaseManager.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                var now = DateTime.Now;
                record.UpdatedAt = now;
                record.VersionNumber++;

                // 更新记录
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = @"
                    UPDATE Records 
                    SET Title = @Title, 
                        Content = @Content, 
                        Type = @Type, 
                        UpdatedAt = @UpdatedAt,
                        RecordDate = @RecordDate,
                        VersionNumber = @VersionNumber,
                        StartTime = @StartTime,
                        EndTime = @EndTime,
                        SubTasksJson = @SubTasksJson,
                        TimePeriodsJson = @TimePeriodsJson,
                        RecurrenceJson = @RecurrenceJson,
                        CompletedDatesJson = @CompletedDatesJson,
                        Note = @Note,
                        DailyNotesJson = @DailyNotesJson,
                        DailySubTaskStatesJson = @DailySubTaskStatesJson,
                        IsImportant = @IsImportant,
                        AttachmentsJson = @AttachmentsJson,
                        SortOrder = @SortOrder
                    WHERE Id = @Id AND IsDeleted = 0;
                ";

                command.Parameters.AddWithValue("@Id", record.Id);
                command.Parameters.AddWithValue("@Title", record.Title);
                command.Parameters.AddWithValue("@Content", record.Content);
                command.Parameters.AddWithValue("@Type", (int)record.Type);
                command.Parameters.AddWithValue("@UpdatedAt", now.ToString("O"));
                command.Parameters.AddWithValue("@RecordDate", record.RecordDate.Date.ToString("yyyy-MM-dd"));
                command.Parameters.AddWithValue("@VersionNumber", record.VersionNumber);
                command.Parameters.AddWithValue("@StartTime", record.StartTime.HasValue ? record.StartTime.Value.ToString("O") : (object)DBNull.Value);
                command.Parameters.AddWithValue("@EndTime", record.EndTime.HasValue ? record.EndTime.Value.ToString("O") : (object)DBNull.Value);
                command.Parameters.AddWithValue("@SubTasksJson", JsonSerializer.Serialize(record.SubTasks));
                command.Parameters.AddWithValue("@TimePeriodsJson", JsonSerializer.Serialize(record.TimePeriods));
                command.Parameters.AddWithValue("@RecurrenceJson", record.Recurrence != null ? JsonSerializer.Serialize(record.Recurrence) : "");
                command.Parameters.AddWithValue("@CompletedDatesJson", JsonSerializer.Serialize(record.CompletedDates));
                command.Parameters.AddWithValue("@Note", record.Note ?? "");
                command.Parameters.AddWithValue("@DailyNotesJson", JsonSerializer.Serialize(record.DailyNotes));
                command.Parameters.AddWithValue("@DailySubTaskStatesJson", JsonSerializer.Serialize(record.DailySubTaskStates));
                command.Parameters.AddWithValue("@IsImportant", record.IsImportant ? 1 : 0);
                command.Parameters.AddWithValue("@AttachmentsJson", JsonSerializer.Serialize(record.Attachments));
                command.Parameters.AddWithValue("@SortOrder", record.SortOrder);

                command.ExecuteNonQuery();

                // 创建新版�?
                CreateVersion(connection, transaction, new RecordVersion
                {
                    RecordId = record.Id,
                    VersionNumber = record.VersionNumber,
                    Title = record.Title,
                    Content = record.Content,
                    Type = record.Type,
                    CreatedAt = now,
                    ChangeNote = changeNote ?? "内容更新"
                });

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>
        /// 软删除记�?
        /// </summary>
        public void Delete(long id)
        {
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                UPDATE Records 
                SET IsDeleted = 1, DeletedAt = @DeletedAt
                WHERE Id = @Id;
            ";

            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@DeletedAt", DateTime.Now.ToString("O"));
            command.ExecuteNonQuery();
        }

        /// <summary>
        /// 永久删除记录
        /// </summary>
        public void PermanentDelete(long id)
        {
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            // 先删除版本历�?
            command.CommandText = "DELETE FROM RecordVersions WHERE RecordId = @Id;";
            command.Parameters.AddWithValue("@Id", id);
            command.ExecuteNonQuery();

            // 再删除记�?
            command.CommandText = "DELETE FROM Records WHERE Id = @Id;";
            command.ExecuteNonQuery();
        }

        /// <summary>
        /// 恢复已删除的记录
        /// </summary>
        public void Restore(long id)
        {
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                UPDATE Records 
                SET IsDeleted = 0, DeletedAt = NULL
                WHERE Id = @Id;
            ";

            command.Parameters.AddWithValue("@Id", id);
            command.ExecuteNonQuery();
        }

        /// <summary>
        /// 根据ID获取记录
        /// </summary>
        public Record? GetById(long id)
        {
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT Id, Title, Content, Type, CreatedAt, UpdatedAt, RecordDate, IsDeleted, DeletedAt, VersionNumber, StartTime, EndTime, SubTasksJson, TimePeriodsJson, RecurrenceJson, CompletedDatesJson, Note, DailyNotesJson, DailySubTaskStatesJson, IsImportant, AttachmentsJson, SortOrder
                FROM Records WHERE Id = @Id;
            ";
            command.Parameters.AddWithValue("@Id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapRecord(reader);
            }
            return null;
        }

        /// <summary>
        /// 获取指定日期的所有记录（包括时间段覆盖该日期的记录）
        /// </summary>
        public List<Record> GetByDate(DateTime date)
        {
            var records = new List<Record>();
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            // 查询条件�?
            // 1. RecordDate = date（普通记录）
            // 2. 或�?StartTime <= date的结束时�?AND EndTime >= date的开始时间（时间段覆盖该日期的记录）
            command.CommandText = @"
                SELECT Id, Title, Content, Type, CreatedAt, UpdatedAt, RecordDate, IsDeleted, DeletedAt, VersionNumber, StartTime, EndTime, SubTasksJson, TimePeriodsJson, RecurrenceJson, CompletedDatesJson, Note, DailyNotesJson, DailySubTaskStatesJson, IsImportant, AttachmentsJson, SortOrder
                FROM Records 
                WHERE IsDeleted = 0 AND (
                    date(RecordDate) = date(@Date)
                    OR (
                        StartTime IS NOT NULL AND EndTime IS NOT NULL
                        AND date(StartTime) <= date(@Date)
                        AND date(EndTime) >= date(@Date)
                    )
                )
                ORDER BY CreatedAt DESC;
            ";
            command.Parameters.AddWithValue("@Date", date.ToString("yyyy-MM-dd"));

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                records.Add(MapRecord(reader));
            }
            return records;
        }

        /// <summary>
        /// 获取日期范围内的所有记录（包括时间段覆盖范围内日期的记录）
        /// </summary>
        public List<Record> GetByDateRange(DateTime startDate, DateTime endDate, bool includeDeleted = false)
        {
            var records = new List<Record>();
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            var deletedCondition = includeDeleted ? "" : "AND IsDeleted = 0";
            // 查询条件�?
            // 1. RecordDate在范围内（普通记录）
            // 2. 或者时间段与查询范围有交集
            command.CommandText = $@"
                SELECT Id, Title, Content, Type, CreatedAt, UpdatedAt, RecordDate, IsDeleted, DeletedAt, VersionNumber, StartTime, EndTime, SubTasksJson, TimePeriodsJson, RecurrenceJson, CompletedDatesJson, Note, DailyNotesJson, DailySubTaskStatesJson, IsImportant, AttachmentsJson, SortOrder
                FROM Records 
                WHERE (
                    (date(RecordDate) >= date(@StartDate) AND date(RecordDate) <= date(@EndDate))
                    OR (
                        StartTime IS NOT NULL AND EndTime IS NOT NULL
                        AND date(StartTime) <= date(@EndDate)
                        AND date(EndTime) >= date(@StartDate)
                    )
                )
                {deletedCondition}
                ORDER BY RecordDate DESC, CreatedAt DESC;
            ";
            command.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
            command.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                records.Add(MapRecord(reader));
            }
            return records;
        }

        /// <summary>
        /// 获取指定类型的所有记�?
        /// </summary>
        public List<Record> GetByType(RecordType type)
        {
            var records = new List<Record>();
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT Id, Title, Content, Type, CreatedAt, UpdatedAt, RecordDate, IsDeleted, DeletedAt, VersionNumber, StartTime, EndTime, SubTasksJson, TimePeriodsJson, RecurrenceJson, CompletedDatesJson, Note, DailyNotesJson, DailySubTaskStatesJson, IsImportant, AttachmentsJson, SortOrder
                FROM Records 
                WHERE Type = @Type AND IsDeleted = 0
                ORDER BY RecordDate DESC, CreatedAt DESC;
            ";
            command.Parameters.AddWithValue("@Type", (int)type);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                records.Add(MapRecord(reader));
            }
            return records;
        }

        /// <summary>
        /// 获取所有带周期设置的计划记�?
        /// </summary>
        public List<Record> GetRecurringPlans()
        {
            var records = new List<Record>();
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT Id, Title, Content, Type, CreatedAt, UpdatedAt, RecordDate, IsDeleted, DeletedAt, VersionNumber, StartTime, EndTime, SubTasksJson, TimePeriodsJson, RecurrenceJson, CompletedDatesJson, Note, DailyNotesJson, DailySubTaskStatesJson, IsImportant, AttachmentsJson, SortOrder
                FROM Records 
                WHERE Type = @Type AND IsDeleted = 0 AND RecurrenceJson IS NOT NULL AND RecurrenceJson != ''
                ORDER BY RecordDate DESC, CreatedAt DESC;
            ";
            command.Parameters.AddWithValue("@Type", (int)RecordType.Plan);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                records.Add(MapRecord(reader));
            }
            return records;
        }

        /// <summary>
        /// 搜索记录
        /// </summary>
        public List<Record> Search(string keyword)
        {
            var records = new List<Record>();
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT Id, Title, Content, Type, CreatedAt, UpdatedAt, RecordDate, IsDeleted, DeletedAt, VersionNumber, StartTime, EndTime, SubTasksJson, TimePeriodsJson, RecurrenceJson, CompletedDatesJson, Note, DailyNotesJson, DailySubTaskStatesJson, IsImportant, AttachmentsJson, SortOrder
                FROM Records 
                WHERE (Title LIKE @Keyword OR Content LIKE @Keyword) AND IsDeleted = 0
                ORDER BY RecordDate DESC, CreatedAt DESC;
            ";
            command.Parameters.AddWithValue("@Keyword", $"%{keyword}%");

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                records.Add(MapRecord(reader));
            }
            return records;
        }

        /// <summary>
        /// 获取所有记�?
        /// </summary>
        public List<Record> GetAll(bool includeDeleted = false)
        {
            var records = new List<Record>();
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            var deletedCondition = includeDeleted ? "" : "WHERE IsDeleted = 0";
            command.CommandText = $@"
                SELECT Id, Title, Content, Type, CreatedAt, UpdatedAt, RecordDate, IsDeleted, DeletedAt, VersionNumber, StartTime, EndTime, SubTasksJson, TimePeriodsJson, RecurrenceJson, CompletedDatesJson, Note, DailyNotesJson, DailySubTaskStatesJson, IsImportant, AttachmentsJson, SortOrder
                FROM Records {deletedCondition}
                ORDER BY RecordDate DESC, CreatedAt DESC;
            ";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                records.Add(MapRecord(reader));
            }
            return records;
        }

        /// <summary>
        /// 获取记录的所有历史版�?
        /// </summary>
        public List<RecordVersion> GetVersions(long recordId)
        {
            var versions = new List<RecordVersion>();
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT Id, RecordId, VersionNumber, Title, Content, Type, CreatedAt, ChangeNote
                FROM RecordVersions 
                WHERE RecordId = @RecordId
                ORDER BY VersionNumber DESC;
            ";
            command.Parameters.AddWithValue("@RecordId", recordId);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                versions.Add(MapVersion(reader));
            }
            return versions;
        }

        /// <summary>
        /// 获取有记录的日期列表
        /// </summary>
        public List<DateTime> GetRecordDates(DateTime startDate, DateTime endDate)
        {
            var dates = new List<DateTime>();
            using var connection = DatabaseManager.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT DISTINCT date(RecordDate) as RecordDate
                FROM Records 
                WHERE date(RecordDate) >= date(@StartDate) 
                  AND date(RecordDate) <= date(@EndDate) 
                  AND IsDeleted = 0
                ORDER BY RecordDate;
            ";
            command.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
            command.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                dates.Add(DateTime.Parse(reader.GetString(0)));
            }
            return dates;
        }

        /// <summary>
        /// 创建版本记录
        /// </summary>
        private void CreateVersion(SqliteConnection connection, SqliteTransaction transaction, RecordVersion version)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                INSERT INTO RecordVersions (RecordId, VersionNumber, Title, Content, Type, CreatedAt, ChangeNote)
                VALUES (@RecordId, @VersionNumber, @Title, @Content, @Type, @CreatedAt, @ChangeNote);
            ";

            command.Parameters.AddWithValue("@RecordId", version.RecordId);
            command.Parameters.AddWithValue("@VersionNumber", version.VersionNumber);
            command.Parameters.AddWithValue("@Title", version.Title);
            command.Parameters.AddWithValue("@Content", version.Content);
            command.Parameters.AddWithValue("@Type", (int)version.Type);
            command.Parameters.AddWithValue("@CreatedAt", version.CreatedAt.ToString("O"));
            command.Parameters.AddWithValue("@ChangeNote", version.ChangeNote ?? (object)DBNull.Value);

            command.ExecuteNonQuery();
        }

        /// <summary>
        /// 映射数据读取器到Record对象
        /// </summary>
        private Record MapRecord(SqliteDataReader reader)
        {
            var subTasksJson = reader.IsDBNull(12) ? "[]" : reader.GetString(12);
            var subTasks = new List<SubTask>();
            try
            {
                subTasks = JsonSerializer.Deserialize<List<SubTask>>(subTasksJson) ?? new List<SubTask>();
            }
            catch { }

            var timePeriodsJson = reader.IsDBNull(13) ? "[]" : reader.GetString(13);
            var timePeriods = new List<TimePeriod>();
            try
            {
                timePeriods = JsonSerializer.Deserialize<List<TimePeriod>>(timePeriodsJson) ?? new List<TimePeriod>();
            }
            catch { }

            var recurrenceJson = reader.IsDBNull(14) ? "" : reader.GetString(14);
            RecurrenceRule? recurrence = null;
            try
            {
                if (!string.IsNullOrEmpty(recurrenceJson))
                {
                    recurrence = JsonSerializer.Deserialize<RecurrenceRule>(recurrenceJson);
                }
            }
            catch { }

            var completedDatesJson = reader.IsDBNull(15) ? "[]" : reader.GetString(15);
            var completedDates = new List<DateTime>();
            try
            {
                completedDates = JsonSerializer.Deserialize<List<DateTime>>(completedDatesJson) ?? new List<DateTime>();
            }
            catch { }

            var note = reader.IsDBNull(16) ? "" : reader.GetString(16);
            
            var dailyNotesJson = reader.IsDBNull(17) ? "{}" : reader.GetString(17);
            var dailyNotes = new Dictionary<string, string>();
            try
            {
                dailyNotes = JsonSerializer.Deserialize<Dictionary<string, string>>(dailyNotesJson) ?? new Dictionary<string, string>();
            }
            catch { }

            var dailySubTaskStatesJson = reader.IsDBNull(18) ? "{}" : reader.GetString(18);
            var dailySubTaskStates = new Dictionary<string, List<string>>();
            try
            {
                dailySubTaskStates = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(dailySubTaskStatesJson) ?? new Dictionary<string, List<string>>();
            }
            catch { }

            var isImportant = !reader.IsDBNull(19) && reader.GetInt32(19) == 1;

            var attachmentsJson = reader.IsDBNull(20) ? "[]" : reader.GetString(20);
            var attachments = new List<Attachment>();
            try
            {
                attachments = JsonSerializer.Deserialize<List<Attachment>>(attachmentsJson) ?? new List<Attachment>();
            }
            catch { }

            var sortOrder = reader.IsDBNull(21) ? 0 : reader.GetInt32(21);

            return new Record
            {
                Id = reader.GetInt64(0),
                Title = reader.GetString(1),
                Content = reader.GetString(2),
                Type = (RecordType)reader.GetInt32(3),
                CreatedAt = DateTime.Parse(reader.GetString(4)),
                UpdatedAt = DateTime.Parse(reader.GetString(5)),
                RecordDate = DateTime.Parse(reader.GetString(6)),
                IsDeleted = reader.GetInt32(7) == 1,
                DeletedAt = reader.IsDBNull(8) ? null : DateTime.Parse(reader.GetString(8)),
                VersionNumber = reader.GetInt32(9),
                StartTime = reader.IsDBNull(10) ? null : DateTime.Parse(reader.GetString(10)),
                EndTime = reader.IsDBNull(11) ? null : DateTime.Parse(reader.GetString(11)),
                SubTasksJson = subTasksJson,
                SubTasks = subTasks,
                TimePeriodsJson = timePeriodsJson,
                TimePeriods = timePeriods,
                RecurrenceJson = recurrenceJson,
                Recurrence = recurrence,
                CompletedDatesJson = completedDatesJson,
                CompletedDates = completedDates,
                Note = note,
                DailyNotesJson = dailyNotesJson,
                DailyNotes = dailyNotes,
                DailySubTaskStatesJson = dailySubTaskStatesJson,
                DailySubTaskStates = dailySubTaskStates,
                IsImportant = isImportant,
                AttachmentsJson = attachmentsJson,
                Attachments = attachments,
                SortOrder = sortOrder
            };
        }

        /// <summary>
        /// 映射数据读取器到RecordVersion对象
        /// </summary>
        private RecordVersion MapVersion(SqliteDataReader reader)
        {
            return new RecordVersion
            {
                Id = reader.GetInt64(0),
                RecordId = reader.GetInt64(1),
                VersionNumber = reader.GetInt32(2),
                Title = reader.GetString(3),
                Content = reader.GetString(4),
                Type = (RecordType)reader.GetInt32(5),
                CreatedAt = DateTime.Parse(reader.GetString(6)),
                ChangeNote = reader.IsDBNull(7) ? null : reader.GetString(7)
            };
        }
    }
}



