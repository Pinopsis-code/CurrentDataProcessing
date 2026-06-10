using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CurrentDataProcessing.ViewModels;

namespace CurrentDataProcessing.Views.Test
{
    /// <summary>
    /// UnsortedContentView.xaml 的交互逻辑
    /// </summary>
    public partial class UnsortedContentView : UserControl
    {
        public UnsortedContentView()
        {
            InitializeComponent();
            DecimateFactor.PreviewTextInput += NumCheck;
            AnalysisFrequencyText.PreviewTextInput += NumCheck;
            PlotView.SizeChanged += (obj, args) =>
            {
                if (DataContext is CurrentDataProcessingViewModel vm)
                {
                    vm.PlotViewWidth = PlotView.ActualWidth;
                    vm.PlotViewHeight = PlotView.ActualHeight;
                }
            };
        }

        private static void NumCheck(object sender, TextCompositionEventArgs e)
        {
            if (e.Text.All(char.IsDigit)) return;
            e.Handled = true;
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.ContextMenu != null)
            {
                btn.ContextMenu.PlacementTarget = btn;
                btn.ContextMenu.IsOpen = true;
            }
        }
    }
}
