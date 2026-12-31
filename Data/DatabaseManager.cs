using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace To_Do.Data
{
    /// <summary>
    /// 数据库初始化与管理类
    /// </summary>
    public static class DatabaseManager
    {
        private static string? _connectionString;
        private static string? _databasePath;

        /// <summary>
        /// 数据库连接字符串
        /// </summary>
        public static string ConnectionString => _connectionString ?? throw new InvalidOperationException("数据库未初始化");

        /// <summary>
        /// 数据库文件路径
        /// </summary>
        public static string DatabasePath => _databasePath ?? throw new InvalidOperationException("数据库未初始化");

        /// <summary>
        /// 初始化数据库
        /// </summary>
        public static void Initialize()
        {
            // 获取应用数据目录
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var appFolder = Path.Combine(appDataPath, "TimeRecord");

            // 确保目录存在
            if (!Directory.Exists(appFolder))
            {
                Directory.CreateDirectory(appFolder);
            }

            // 设置数据库文件路径
            _databasePath = Path.Combine(appFolder, "timerecord.db");
            _connectionString = $"Data Source={_databasePath}";

            // 创建数据库表
            CreateTables();
        }

        /// <summary>
        /// 创建数据库表
        /// </summary>
        private static void CreateTables()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            // 创建记录表
            var createRecordsTable = @"
                CREATE TABLE IF NOT EXISTS Records (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title TEXT NOT NULL,
                    Content TEXT NOT NULL,
                    Type INTEGER NOT NULL DEFAULT 1,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL,
                    RecordDate TEXT NOT NULL,
                    IsDeleted INTEGER NOT NULL DEFAULT 0,
                    DeletedAt TEXT,
                    VersionNumber INTEGER NOT NULL DEFAULT 1
                );
            ";

            // 创建记录版本表
            var createVersionsTable = @"
                CREATE TABLE IF NOT EXISTS RecordVersions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    RecordId INTEGER NOT NULL,
                    VersionNumber INTEGER NOT NULL,
                    Title TEXT NOT NULL,
                    Content TEXT NOT NULL,
                    Type INTEGER NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    ChangeNote TEXT,
                    FOREIGN KEY (RecordId) REFERENCES Records(Id) ON DELETE CASCADE
                );
            ";

            // 创建索引
            var createIndexes = @"
                CREATE INDEX IF NOT EXISTS idx_records_date ON Records(RecordDate);
                CREATE INDEX IF NOT EXISTS idx_records_created ON Records(CreatedAt);
                CREATE INDEX IF NOT EXISTS idx_records_type ON Records(Type);
                CREATE INDEX IF NOT EXISTS idx_versions_recordid ON RecordVersions(RecordId);
            ";

            using var command = connection.CreateCommand();
            command.CommandText = createRecordsTable;
            command.ExecuteNonQuery();

            command.CommandText = createVersionsTable;
            command.ExecuteNonQuery();

            command.CommandText = createIndexes;
            command.ExecuteNonQuery();

            // 检查并添加新字段（用于升级已有数据库）
            AddColumnIfNotExists(connection, "Records", "StartTime", "TEXT");
            AddColumnIfNotExists(connection, "Records", "EndTime", "TEXT");
            AddColumnIfNotExists(connection, "Records", "SubTasksJson", "TEXT DEFAULT '[]'");
            AddColumnIfNotExists(connection, "Records", "TimePeriodsJson", "TEXT DEFAULT '[]'");
            AddColumnIfNotExists(connection, "Records", "RecurrenceJson", "TEXT DEFAULT ''");
            AddColumnIfNotExists(connection, "Records", "CompletedDatesJson", "TEXT DEFAULT '[]'");
            AddColumnIfNotExists(connection, "Records", "Note", "TEXT DEFAULT ''");
            AddColumnIfNotExists(connection, "Records", "DailyNotesJson", "TEXT DEFAULT '{}'");
            AddColumnIfNotExists(connection, "Records", "DailySubTaskStatesJson", "TEXT DEFAULT '{}'");
            AddColumnIfNotExists(connection, "Records", "IsImportant", "INTEGER DEFAULT 0");
            AddColumnIfNotExists(connection, "Records", "AttachmentsJson", "TEXT DEFAULT '[]'");
            AddColumnIfNotExists(connection, "Records", "SortOrder", "INTEGER DEFAULT 0");
        }

        /// <summary>
        /// 如果列不存在则添加
        /// </summary>
        private static void AddColumnIfNotExists(SqliteConnection connection, string tableName, string columnName, string columnType)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info({tableName})";
            
            bool columnExists = false;
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (reader.GetString(1).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        columnExists = true;
                        break;
                    }
                }
            }

            if (!columnExists)
            {
                using var alterCommand = connection.CreateCommand();
                alterCommand.CommandText = $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnType}";
                alterCommand.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 获取新的数据库连接
        /// </summary>
        public static SqliteConnection GetConnection()
        {
            var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            return connection;
        }
    }
}
