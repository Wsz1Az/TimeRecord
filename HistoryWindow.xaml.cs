using System.Collections.Generic;
using System.Windows;
using To_Do.Models;

namespace To_Do
{
    /// <summary>
    /// HistoryWindow.xaml 的交互逻辑
    /// </summary>
    public partial class HistoryWindow : Window
    {
        public HistoryWindow(List<RecordVersion> versions)
        {
            InitializeComponent();
            VersionsList.ItemsSource = versions;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
