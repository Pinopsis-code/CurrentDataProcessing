using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using CurrentDataProcessing.ViewModels;

namespace CurrentDataProcessing
{
    /// <summary>
    /// MainCurrentDataProcessing.xaml 的交互逻辑
    /// </summary>
    public partial class MainCurrentDataProcessing : Window
    {
        private const int WmEnterSizeMove = 0x0231;
        private const int WmExitSizeMove = 0x0232;
        private HwndSource _windowSource;
        private bool _resizeSnapshotActive;
        private Visibility _mainTabControlVisibility;

        public MainCurrentDataProcessing()
            : this(new MainWindowViewModel())
        {
        }

        public MainCurrentDataProcessing(MainWindowViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            SourceInitialized += OnSourceInitialized;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _windowSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            if (_windowSource == null)
                throw new InvalidOperationException("Unable to attach the window resize hook.");
            _windowSource.AddHook(OnWindowMessage);
        }

        private void MainTabControl_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (!ReferenceEquals(e.Source, MainTabControl) || MainTabControl.SelectedIndex != 1)
                return;

            var viewModel = DataContext as MainWindowViewModel;
            viewModel?.AnalysisTab.RefreshSelectedDataset();
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_windowSource != null)
                _windowSource.RemoveHook(OnWindowMessage);
            base.OnClosed(e);
        }

        private System.IntPtr OnWindowMessage(
            System.IntPtr hwnd,
            int message,
            System.IntPtr wParam,
            System.IntPtr lParam,
            ref bool handled)
        {
            if (message == WmEnterSizeMove)
                SetResizeSnapshot(true);
            else if (message == WmExitSizeMove)
                SetResizeSnapshot(false);

            return System.IntPtr.Zero;
        }

        private void SetResizeSnapshot(bool active)
        {
            if (active)
            {
                if (_resizeSnapshotActive || WindowContentHost.ActualWidth <= 0 ||
                    WindowContentHost.ActualHeight <= 0)
                    return;

                var snapshot = CaptureSnapshot(WindowContentHost);
                if (snapshot == null) return;

                _resizeSnapshotActive = true;
                _mainTabControlVisibility = MainTabControl.Visibility;
                WindowSnapshot.Source = snapshot;
                WindowSnapshot.Width = WindowContentHost.ActualWidth;
                WindowSnapshot.Height = WindowContentHost.ActualHeight;
                WindowSnapshot.Visibility = Visibility.Visible;
                MainTabControl.Visibility = Visibility.Collapsed;
                return;
            }

            if (!_resizeSnapshotActive) return;

            MainTabControl.Visibility = _mainTabControlVisibility;
            WindowSnapshot.Visibility = Visibility.Collapsed;
            WindowSnapshot.Source = null;
            WindowSnapshot.ClearValue(FrameworkElement.WidthProperty);
            WindowSnapshot.ClearValue(FrameworkElement.HeightProperty);
            _resizeSnapshotActive = false;
        }

        private static BitmapSource CaptureSnapshot(FrameworkElement element)
        {
            if (element.ActualWidth <= 0 || element.ActualHeight <= 0)
                return null;

            var transform = PresentationSource.FromVisual(element)?.CompositionTarget?.TransformToDevice;
            var dpiX = 96 * (transform?.M11 ?? 1);
            var dpiY = 96 * (transform?.M22 ?? 1);
            var pixelWidth = Math.Max(1, (int)Math.Ceiling(element.ActualWidth * dpiX / 96));
            var pixelHeight = Math.Max(1, (int)Math.Ceiling(element.ActualHeight * dpiY / 96));
            var bitmap = new RenderTargetBitmap(
                pixelWidth, pixelHeight, dpiX, dpiY, System.Windows.Media.PixelFormats.Pbgra32);
            bitmap.Render(element);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
