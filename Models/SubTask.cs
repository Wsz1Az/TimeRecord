using System;

namespace To_Do.Models
{
    /// <summary>
    /// 子任务/子步骤模型
    /// </summary>
    public class SubTask
    {
        /// <summary>
        /// 子任务ID（在父任务内唯一）
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 子任务标题
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// 是否已完成
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// 完成时间
        /// </summary>
        public DateTime? CompletedAt { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
