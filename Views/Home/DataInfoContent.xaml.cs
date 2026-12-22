using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using CurrentDataProcessing.Models;
using CurrentDataProcessing.ViewModels.Home;

namespace CurrentDataProcessing.Views.Home
{
    public partial class DataInfoContent : UserControl
    {
        public DataInfoContent()
        {
            InitializeComponent();
        }

        private void OpenRecentFileButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.ContextMenu == null) return;

            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.Placement = PlacementMode.Bottom;
            button.ContextMenu.IsOpen = true;
        }

        private void RecentFileMenuItem_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var menuItem = sender as MenuItem;
            var recentFile = menuItem?.DataContext as RecentFileEntry;
            var viewModel = DataContext as DataInfoViewModel;
            if (recentFile == null || viewModel == null) return;
            viewModel.OpenRecentFileCommand.Execute(recentFile.FullPath);
        }

        private void CorrectionProfileComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (!e.AddedItems.Contains("配置..."))
                return;

            var viewModel = DataContext as DataInfoViewModel;
            if (viewModel == null) return;

            viewModel.OpenCorrectionProfileManagerCommand.Execute(null);
            Dispatcher.BeginInvoke(
                DispatcherPriority.ContextIdle,
                new System.Action(() =>
                {
                    viewModel.RefreshSelectedCorrectionOption();
                    CorrectionProfileComboBox
                        .GetBindingExpression(Selector.SelectedItemProperty)
                        ?.UpdateTarget();
                    CorrectionProfileComboBox.SelectedIndex =
                        viewModel.CorrectionOptions.IndexOf(viewModel.SelectedCorrectionOption);
                }));
        }
    }
}
