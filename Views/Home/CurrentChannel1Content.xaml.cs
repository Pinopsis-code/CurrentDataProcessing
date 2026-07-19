using System.Windows;
using System.Windows.Controls;
using CurrentDataProcessing.ViewModels.Home;

namespace CurrentDataProcessing.Views.Home
{
    public partial class CurrentChannel1Content : UserControl
    {
        public CurrentChannel1Content()
        {
            InitializeComponent();
            Navigator.ViewRangeChanged += OnNavigatorRangeChanged;
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.ContextMenu != null)
            {
                btn.ContextMenu.IsOpen = true;
            }
        }

        private void ExportPngTransparent_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is CurrentChannel1ViewModel vm)
                vm.ExportPlotCommand.Execute("PNG");
        }

        private void ExportPngWhite_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is CurrentChannel1ViewModel vm)
                vm.ExportPlotCommand.Execute("PNG-White");
        }

        private void ExportSvgTransparent_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is CurrentChannel1ViewModel vm)
                vm.ExportPlotCommand.Execute("SVG");
        }

        private void ExportSvgWhite_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is CurrentChannel1ViewModel vm)
                vm.ExportPlotCommand.Execute("SVG-White");
        }

        private void OnNavigatorRangeChanged(double minFraction, double maxFraction)
        {
            if (DataContext is CurrentChannel1ViewModel vm)
            {
                vm.SetNavigatorViewRange(minFraction, maxFraction);
            }
        }
    }
}
