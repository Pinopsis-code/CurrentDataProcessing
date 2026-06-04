using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CurrentDataProcessing.ViewModels;

namespace CurrentDataProcessing
{
    /// <summary>
    /// Interaction logic for MainCurrentDataProcessing.xaml
    /// </summary>
    public partial class MainCurrentDataProcessing : Window
    {
        public MainCurrentDataProcessing()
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
            // 检查每个字符是否是数字
            if (e.Text.All(char.IsDigit)) return;
            e.Handled = true;  // 阻止输入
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
