using System;

namespace To_Do.Models
{
    /// <summary>
    /// 附件类型
    /// </summary>
    public enum AttachmentType
    {
        Image = 0,      // 图片
        Markdown = 1,   // Markdown文件
        Document = 2,   // 其他文档
        Other = 3       // 其他文件
    }

    /// <summary>
    /// 附件实体类
    /// </summary>
    public class Attachment
    {
        /// <summary>
        /// 附件唯一标识符
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// 原始文件名
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// 存储的文件路径（相对于附件目录）
        /// </summary>
        public string StoredPath { get; set; } = string.Empty;

        /// <summary>
        /// 附件类型
        /// </summary>
        public AttachmentType Type { get; set; } = AttachmentType.Other;

        /// <summary>
        /// 文件大小（字节）
        /// </summary>
        public long FileSize { get; set; }

        /// <summary>
        /// 添加时间
        /// </summary>
        public DateTime AddedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// 文件扩展名
        /// </summary>
        public string Extension => System.IO.Path.GetExtension(FileName).ToLower();

        /// <summary>
        /// 根据文件扩展名判断附件类型
        /// </summary>
        public static AttachmentType GetTypeFromExtension(string extension)
        {
            extension = extension.ToLower();
            
            if (extension == ".jpg" || extension == ".jpeg" || extension == ".png" || 
                extension == ".gif" || extension == ".bmp" || extension == ".webp")
            {
                return AttachmentType.Image;
            }
            
            if (extension == ".md" || extension == ".markdown")
            {
                return AttachmentType.Markdown;
            }
            
            if (extension == ".txt" || extension == ".pdf" || extension == ".doc" || 
                extension == ".docx" || extension == ".xls" || extension == ".xlsx")
            {
                return AttachmentType.Document;
            }
            
            return AttachmentType.Other;
        }

        /// <summary>
        /// 获取友好的文件大小显示
        /// </summary>
        public string FileSizeDisplay
        {
            get
            {
                if (FileSize < 1024)
                    return $"{FileSize} B";
                if (FileSize < 1024 * 1024)
                    return $"{FileSize / 1024.0:F1} KB";
                return $"{FileSize / (1024.0 * 1024.0):F1} MB";
            }
        }
    }

    /// <summary>
    /// 图片缩略图显示模型（用于UI绑定）
    /// </summary>
    public class ImageThumbnailItem
    {
        /// <summary>
        /// 关联的附件对象
        /// </summary>
        public Attachment Attachment { get; set; } = null!;

        /// <summary>
        /// 缩略图完整路径
        /// </summary>
        public string ThumbnailPath { get; set; } = string.Empty;

        /// <summary>
        /// 文件名
        /// </summary>
        public string FileName => Attachment?.FileName ?? string.Empty;

        /// <summary>
        /// 显示序号（从1开始）
        /// </summary>
        public int DisplayIndex { get; set; }
    }
}
