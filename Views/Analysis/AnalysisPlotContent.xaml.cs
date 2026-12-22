using System.Windows;
using System.Windows.Controls;
using CurrentDataProcessing.ViewModels.Analysis;

namespace CurrentDataProcessing.Views.Analysis
{
    public partial class AnalysisPlotContent : UserControl
    {
        public AnalysisPlotContent()
        {
            InitializeComponent();
            Navigator.ViewRangeChanged += OnNavigatorRangeChanged;
        }

        private void OnNavigatorRangeChanged(double minFraction, double maxFraction)
        {
            if (DataContext is DatasetAnalysisViewModel viewModel)
                viewModel.SetNavigatorViewRange(minFraction, maxFraction);
        }

        private void MainPlotView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (DataContext is DatasetAnalysisViewModel viewModel)
            {
                viewModel.PlotViewWidth = MainPlotView.ActualWidth;
                viewModel.PlotViewHeight = MainPlotView.ActualHeight;
            }
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.ContextMenu != null)
            {
                button.ContextMenu.PlacementTarget = button;
                button.ContextMenu.DataContext = button.DataContext;
                button.ContextMenu.IsOpen = true;
            }
        }
    }
}
