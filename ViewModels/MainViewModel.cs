using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using To_Do.Models;

namespace To_Do.ViewModels
{
    /// <summary>
    /// 主窗口视图模型
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private ObservableCollection<Record> _records = new();
        private Record? _selectedRecord;
        private DateTime _selectedDate = DateTime.Today;
        private string _searchKeyword = string.Empty;
        private bool _isEditing;
        private string _editTitle = string.Empty;
        private string _editContent = string.Empty;
        private RecordType _editType = RecordType.Note;
        private DateTime _editRecordDate = DateTime.Today;

        /// <summary>
        /// 记录列表
        /// </summary>
        public ObservableCollection<Record> Records
        {
            get => _records;
            set { _records = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 当前选中的记录
        /// </summary>
        public Record? SelectedRecord
        {
            get => _selectedRecord;
            set
            {
                _selectedRecord = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasSelectedRecord));
                if (value != null)
                {
                    EditTitle = value.Title;
                    EditContent = value.Content;
                    EditType = value.Type;
                    EditRecordDate = value.RecordDate;
                }
            }
        }

        /// <summary>
        /// 是否有选中的记录
        /// </summary>
        public bool HasSelectedRecord => SelectedRecord != null;

        /// <summary>
        /// 当前选中的日期
        /// </summary>
        public DateTime SelectedDate
        {
            get => _selectedDate;
            set { _selectedDate = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 搜索关键词
        /// </summary>
        public string SearchKeyword
        {
            get => _searchKeyword;
            set { _searchKeyword = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 是否处于编辑模式
        /// </summary>
        public bool IsEditing
        {
            get => _isEditing;
            set { _isEditing = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 编辑中的标题
        /// </summary>
        public string EditTitle
        {
            get => _editTitle;
            set { _editTitle = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 编辑中的内容
        /// </summary>
        public string EditContent
        {
            get => _editContent;
            set { _editContent = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 编辑中的类型
        /// </summary>
        public RecordType EditType
        {
            get => _editType;
            set { _editType = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 编辑中的日期
        /// </summary>
        public DateTime EditRecordDate
        {
            get => _editRecordDate;
            set { _editRecordDate = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 记录类型选项
        /// </summary>
        public RecordType[] RecordTypes => Enum.GetValues<RecordType>();

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// 清空编辑区
        /// </summary>
        public void ClearEdit()
        {
            EditTitle = string.Empty;
            EditContent = string.Empty;
            EditType = RecordType.Note;
            EditRecordDate = DateTime.Today;
            SelectedRecord = null;
            IsEditing = false;
        }

        /// <summary>
        /// 开始新建记录
        /// </summary>
        public void StartNewRecord()
        {
            ClearEdit();
            EditRecordDate = SelectedDate;
            IsEditing = true;
        }
    }
}
