using System.Windows;
using CurrentDataProcessing.ViewModels;

namespace CurrentDataProcessing.Views
{
    public partial class StartupWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;

        public StartupWindow()
        {
            InitializeComponent();
            _viewModel = new MainWindowViewModel();
        }

        private async void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            var dataInfo = _viewModel.HomeTab.DataInfo;
            var filePath = dataInfo.SelectFilePath();
            if (string.IsNullOrEmpty(filePath)) return;

            OpenMainWindow();
            await dataInfo.LoadFileAsync(filePath);
        }

        private void Skip_Click(object sender, RoutedEventArgs e)
        {
            OpenMainWindow();
        }

        private void OpenMainWindow()
        {
            var mainWindow = new MainCurrentDataProcessing(_viewModel);
            mainWindow.Show();
            Close();
        }
    }
}
