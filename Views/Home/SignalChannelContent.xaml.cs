using System.Windows;
using System.Windows.Controls;
using CurrentDataProcessing.Utils;
using CurrentDataProcessing.ViewModels.Home;

namespace CurrentDataProcessing.Views.Home
{
    public partial class SignalChannelContent : UserControl
    {
        public SignalChannelContent()
        {
            InitializeComponent();
            Navigator.ViewRangeChanged += OnNavigatorRangeChanged;
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
                OpenContextMenu(btn);
        }

        private void SamplingButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
                OpenContextMenu(btn);
        }

        private static void OpenContextMenu(Button button)
        {
            if (button.ContextMenu == null) return;

            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.DataContext = button.DataContext;
            button.ContextMenu.IsOpen = true;
        }

        private void SamplingModeMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem &&
                menuItem.Tag is MultiLevelSamplingMode mode &&
                DataContext is SignalChannelViewModel vm)
            {
                vm.SetSamplingMode(mode);
            }
        }

        private void ExportPngTransparent_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is SignalChannelViewModel vm)
                vm.ExportPlotCommand.Execute("PNG");
        }

        private void ExportPngWhite_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is SignalChannelViewModel vm)
                vm.ExportPlotCommand.Execute("PNG-White");
        }

        private void ExportSvgTransparent_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is SignalChannelViewModel vm)
                vm.ExportPlotCommand.Execute("SVG");
        }

        private void ExportSvgWhite_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is SignalChannelViewModel vm)
                vm.ExportPlotCommand.Execute("SVG-White");
        }

        private void OnNavigatorRangeChanged(double minFraction, double maxFraction)
        {
            if (DataContext is SignalChannelViewModel vm)
            {
                vm.SetNavigatorViewRange(minFraction, maxFraction);
            }
        }
    }
}
