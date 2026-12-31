using System;

namespace To_Do.Models
{
    /// <summary>
    /// 记录版本实体类 - 保存记录的历史版本
    /// </summary>
    public class RecordVersion
    {
        /// <summary>
        /// 版本唯一标识符
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// 所属记录ID
        /// </summary>
        public long RecordId { get; set; }

        /// <summary>
        /// 版本号
        /// </summary>
        public int VersionNumber { get; set; }

        /// <summary>
        /// 该版本的标题
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// 该版本的内容
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// 该版本的记录类型
        /// </summary>
        public RecordType Type { get; set; }

        /// <summary>
        /// 版本创建时间（即修改时间）
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 修改说明（可选）
        /// </summary>
        public string? ChangeNote { get; set; }
    }
}
