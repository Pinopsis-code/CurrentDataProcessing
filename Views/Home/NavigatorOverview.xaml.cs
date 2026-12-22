using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using OxyPlot;
using OxyPlot.Wpf;

namespace CurrentDataProcessing.Views.Home
{
    /// <summary>
    /// 底部导航缩略条：显示全量数据波形，高亮当前主图可视范围，
    /// 支持拖拽平移、拖拽边缘调整范围、滚轮缩放。
    /// </summary>
    public partial class NavigatorOverview : UserControl
    {
        // ---- 依赖属性（ViewModel → Navigator，单向） ----

        public static readonly DependencyProperty NavigatorPlotModelProperty =
            DependencyProperty.Register(
                nameof(NavigatorPlotModel),
                typeof(PlotModel),
                typeof(NavigatorOverview),
                new PropertyMetadata(null, (d, e) => ((NavigatorOverview)d).UpdateOverlay()));

        public static readonly DependencyProperty ViewMinFractionProperty =
            DependencyProperty.Register(
                nameof(ViewMinFraction),
                typeof(double),
                typeof(NavigatorOverview),
                new PropertyMetadata(0.0, (d, e) => ((NavigatorOverview)d).UpdateOverlay()));

        public static readonly DependencyProperty ViewMaxFractionProperty =
            DependencyProperty.Register(
                nameof(ViewMaxFraction),
                typeof(double),
                typeof(NavigatorOverview),
                new PropertyMetadata(1.0, (d, e) => ((NavigatorOverview)d).UpdateOverlay()));

        public PlotModel NavigatorPlotModel
        {
            get => (PlotModel)GetValue(NavigatorPlotModelProperty);
            set => SetValue(NavigatorPlotModelProperty, value);
        }

        public double ViewMinFraction
        {
            get => (double)GetValue(ViewMinFractionProperty);
            set => SetValue(ViewMinFractionProperty, value);
        }

        public double ViewMaxFraction
        {
            get => (double)GetValue(ViewMaxFractionProperty);
            set => SetValue(ViewMaxFractionProperty, value);
        }

        /// <summary>
        /// 当用户在导航条上拖拽或缩放改变可视范围时触发。
        /// 参数为新的 (minFraction, maxFraction)。
        /// </summary>
        public event Action<double, double> ViewRangeChanged;

        // ---- 内部状态 ----

        private enum DragMode { None, Pan, ResizeLeft, ResizeRight }
        private DragMode _dragMode = DragMode.None;
        private Point _lastMousePos;
        private double _dragMinFraction;
        private double _dragMaxFraction;

        private const double EdgeHitPx = 6.0;
        private const double MinSelectionFraction = 0.002; // 0.2%

        private static readonly SolidColorBrush OverlayBrush = new SolidColorBrush(
            Color.FromArgb(130, 255, 255, 255));
        private static readonly SolidColorBrush SelectionBorderBrush = new SolidColorBrush(
            Color.FromArgb(180, 100, 100, 100));

        public NavigatorOverview()
        {
            InitializeComponent();
            DataPlotView.SetBinding(PlotView.ModelProperty,
                new System.Windows.Data.Binding(nameof(NavigatorPlotModel))
                {
                    Source = this,
                    Mode = System.Windows.Data.BindingMode.OneWay
                });
            SizeChanged += (s, e) => UpdateOverlay();
            Loaded += (s, e) => UpdateOverlay();
        }

        // ==================== 遮罩绘制 ====================

        private void UpdateOverlay()
        {
            OverlayCanvas.Children.Clear();
            var w = OverlayCanvas.ActualWidth;
            var h = OverlayCanvas.ActualHeight;
            if (w <= 0 || h <= 0) return;

            // 拖拽中使用本地状态，否则使用 DP 绑定的值
            var leftFrac = ClampFraction(_dragMode != DragMode.None ? _dragMinFraction : ViewMinFraction);
            var rightFrac = Math.Max(leftFrac,
                ClampFraction(_dragMode != DragMode.None ? _dragMaxFraction : ViewMaxFraction));

            var left = leftFrac * w;
            var right = rightFrac * w;

            // 左侧遮罩
            if (left > 0)
                OverlayCanvas.Children.Add(new Rectangle
                {
                    Width = left, Height = h, Fill = OverlayBrush
                });

            // 右侧遮罩
            if (right < w)
            {
                var rr = new Rectangle
                {
                    Width = w - right, Height = h, Fill = OverlayBrush
                };
                Canvas.SetLeft(rr, right);
                OverlayCanvas.Children.Add(rr);
            }

            // 选中区域边框
            var selW = right - left;
            if (selW > 0)
            {
                var br = new Rectangle
                {
                    Width = selW, Height = h,
                    Stroke = SelectionBorderBrush, StrokeThickness = 1,
                    Fill = Brushes.Transparent
                };
                Canvas.SetLeft(br, left);
                OverlayCanvas.Children.Add(br);
            }
        }

        private static double ClampFraction(double fraction)
        {
            if (double.IsNaN(fraction)) return 0;
            return Math.Max(0, Math.Min(1, fraction));
        }

        // ==================== 鼠标交互 ====================

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton != MouseButton.Left || ActualWidth <= 0) return;

            CaptureMouse();
            _lastMousePos = e.GetPosition(this);
            var xFrac = _lastMousePos.X / ActualWidth;
            var edgeFrac = EdgeHitPx / ActualWidth;

            _dragMinFraction = ViewMinFraction;
            _dragMaxFraction = ViewMaxFraction;

            var leftEdge = ViewMinFraction;
            var rightEdge = ViewMaxFraction;
            var selectionRange = rightEdge - leftEdge;

            // 边缘命中容差随选中范围缩小而缩小，避免窄范围时边缘区域重叠导致无法点击跳转
            var actualEdgeFrac = Math.Min(edgeFrac, selectionRange * 0.3);

            if (Math.Abs(xFrac - leftEdge) <= actualEdgeFrac)
                _dragMode = DragMode.ResizeLeft;
            else if (Math.Abs(xFrac - rightEdge) <= actualEdgeFrac)
                _dragMode = DragMode.ResizeRight;
            else if (xFrac > leftEdge + actualEdgeFrac && xFrac < rightEdge - actualEdgeFrac)
                _dragMode = DragMode.Pan;
            else
            {
                // 点击在选中范围之外：将选中范围以点击位置为中心跳转，之后可继续拖拽平移
                _dragMode = DragMode.Pan;
                var range = _dragMaxFraction - _dragMinFraction;
                var newCenter = xFrac;
                var newMin = newCenter - range / 2.0;
                var newMax = newCenter + range / 2.0;

                // 边界钳制
                if (newMin < 0) { newMax += -newMin; newMin = 0; }
                if (newMax > 1.0) { newMin -= newMax - 1.0; newMax = 1.0; }
                if (newMin < 0) newMin = 0;
                if (newMax > 1.0) newMax = 1.0;

                _dragMinFraction = newMin;
                _dragMaxFraction = newMax;
                UpdateOverlay();
                ViewRangeChanged?.Invoke(newMin, newMax);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragMode == DragMode.None || ActualWidth <= 0) return;

            var pos = e.GetPosition(this);
            var delta = (pos.X - _lastMousePos.X) / ActualWidth;
            if (Math.Abs(delta) < 0.0001) return;

            var newMin = _dragMinFraction;
            var newMax = _dragMaxFraction;

            switch (_dragMode)
            {
                case DragMode.Pan:
                    if (newMin + delta < 0) delta = -newMin;
                    if (newMax + delta > 1.0) delta = 1.0 - newMax;
                    newMin += delta;
                    newMax += delta;
                    break;
                case DragMode.ResizeLeft:
                    newMin += delta;
                    if (newMin < 0) newMin = 0;
                    if (newMax - newMin < MinSelectionFraction) newMin = newMax - MinSelectionFraction;
                    break;
                case DragMode.ResizeRight:
                    newMax += delta;
                    if (newMax > 1.0) newMax = 1.0;
                    if (newMax - newMin < MinSelectionFraction) newMax = newMin + MinSelectionFraction;
                    break;
            }

            _dragMinFraction = newMin;
            _dragMaxFraction = newMax;
            _lastMousePos = pos;

            UpdateOverlay();
            ViewRangeChanged?.Invoke(newMin, newMax);
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.ChangedButton != MouseButton.Left) return;

            ReleaseMouseCapture();

            if (_dragMode != DragMode.None)
            {
                ViewRangeChanged?.Invoke(_dragMinFraction, _dragMaxFraction);
            }

            _dragMode = DragMode.None;
            UpdateOverlay(); // 恢复到 DP 绑定的值
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (ActualWidth <= 0) return;

            var mouseXFrac = e.GetPosition(this).X / ActualWidth;
            var range = ViewMaxFraction - ViewMinFraction;
            if (range <= 0) return;

            // 以鼠标在缩略图上的位置为缩放中心（整个缩略图任意位置均生效）
            var zoomCenter = mouseXFrac;

            var factor = e.Delta > 0 ? 0.85 : 1.0 / 0.85;
            var newRange = range * factor;
            newRange = Math.Max(newRange, MinSelectionFraction);
            newRange = Math.Min(newRange, 1.0);

            var ratio = (zoomCenter - ViewMinFraction) / range;
            var newMin = zoomCenter - newRange * ratio;
            var newMax = zoomCenter + newRange * (1 - ratio);

            if (newMin < 0) { newMax += -newMin; newMin = 0; }
            if (newMax > 1.0) { newMin -= newMax - 1.0; newMax = 1.0; }
            if (newMin < 0) newMin = 0;
            if (newMax > 1.0) newMax = 1.0;

            if (newMax - newMin < MinSelectionFraction)
            {
                var mid = (newMin + newMax) / 2;
                newMin = mid - MinSelectionFraction / 2;
                newMax = mid + MinSelectionFraction / 2;
                if (newMin < 0) { newMin = 0; newMax = MinSelectionFraction; }
                if (newMax > 1.0) { newMax = 1.0; newMin = 1.0 - MinSelectionFraction; }
            }

            ViewRangeChanged?.Invoke(newMin, newMax);
            e.Handled = true;
        }
    }
}
