using System;
using System.IO;
using System.Threading.Tasks;
using To_Do.Models;

namespace To_Do.Services
{
    /// <summary>
    /// 附件服务 - 处理文件的存储和管理
    /// </summary>
    public class AttachmentService
    {
        private readonly string _attachmentsFolder;

        public AttachmentService()
        {
            // 在应用数据目录下创建附件文件夹
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ToDo", "Attachments");
            
            if (!Directory.Exists(appDataPath))
            {
                Directory.CreateDirectory(appDataPath);
            }
            
            _attachmentsFolder = appDataPath;
        }

        /// <summary>
        /// 获取附件存储目录
        /// </summary>
        public string AttachmentsFolder => _attachmentsFolder;

        /// <summary>
        /// 添加附件（复制文件到存储目录）
        /// </summary>
        public Attachment AddAttachment(string sourceFilePath)
        {
            if (!File.Exists(sourceFilePath))
            {
                throw new FileNotFoundException("源文件不存在", sourceFilePath);
            }

            var fileInfo = new FileInfo(sourceFilePath);
            var fileName = fileInfo.Name;
            var extension = fileInfo.Extension.ToLower();
            
            // 生成唯一的存储文件名
            var storedFileName = $"{Guid.NewGuid()}{extension}";
            var storedPath = Path.Combine(_attachmentsFolder, storedFileName);
            
            // 复制文件
            File.Copy(sourceFilePath, storedPath, true);
            
            // 创建附件对象
            var attachment = new Attachment
            {
                Id = Guid.NewGuid().ToString(),
                FileName = fileName,
                StoredPath = storedFileName,
                Type = Attachment.GetTypeFromExtension(extension),
                FileSize = fileInfo.Length,
                AddedAt = DateTime.Now
            };

            return attachment;
        }

        /// <summary>
        /// 获取附件的完整路径
        /// </summary>
        public string GetAttachmentFullPath(Attachment attachment)
        {
            return Path.Combine(_attachmentsFolder, attachment.StoredPath);
        }

        /// <summary>
        /// 获取附件的完整路径
        /// </summary>
        public string GetAttachmentFullPath(string storedPath)
        {
            return Path.Combine(_attachmentsFolder, storedPath);
        }

        /// <summary>
        /// 删除附件文件
        /// </summary>
        public void DeleteAttachmentFile(Attachment attachment)
        {
            var fullPath = GetAttachmentFullPath(attachment);
            if (File.Exists(fullPath))
            {
                try
                {
                    File.Delete(fullPath);
                }
                catch
                {
                    // 忽略删除错误
                }
            }
        }

        /// <summary>
        /// 读取Markdown文件内容
        /// </summary>
        public string ReadMarkdownContent(Attachment attachment)
        {
            if (attachment.Type != AttachmentType.Markdown)
            {
                return string.Empty;
            }

            var fullPath = GetAttachmentFullPath(attachment);
            if (File.Exists(fullPath))
            {
                return File.ReadAllText(fullPath);
            }
            
            return string.Empty;
        }

        /// <summary>
        /// 检查文件是否为支持的类型
        /// </summary>
        public bool IsSupportedFile(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLower();
            var supportedExtensions = new[]
            {
                // 图片
                ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp",
                // Markdown
                ".md", ".markdown",
                // 文档
                ".txt", ".pdf"
            };
            
            return Array.Exists(supportedExtensions, ext => ext == extension);
        }

        /// <summary>
        /// 获取文件过滤器（用于打开文件对话框）
        /// </summary>
        public string GetFileFilter()
        {
            return "支持的文件|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.webp;*.md;*.markdown;*.txt;*.pdf|" +
                   "图片文件|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.webp|" +
                   "Markdown文件|*.md;*.markdown|" +
                   "文本文件|*.txt|" +
                   "所有文件|*.*";
        }
    }
}
