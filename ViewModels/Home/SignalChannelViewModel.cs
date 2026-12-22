using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using System;
using System.Windows.Input;
using CurrentDataProcessing.Commands;
using CurrentDataProcessing.Models;
using CurrentDataProcessing.Utils;

namespace CurrentDataProcessing.ViewModels.Home
{
    public abstract class SignalChannelViewModel : ViewModelBase
    {
        private readonly CurrentChannelType _channelType;
        private readonly string _valueAxisTitle;
        private readonly string _valueUnit;
        public string DisplayName { get; }

        private PlotModel _thumbnailPlotModel;
        public override PlotModel ThumbnailPlotModel => _thumbnailPlotModel;
        public override bool HasThumbnail => true;
        
        private CurrentDataset CurrentDataset { get; }
        
        private double _defaultMinX;
        private double _defaultMaxX = 10;
        private double _defaultMinY;
        private double _defaultMaxY = 10;


        private double _currentMinX;
        private double _currentMaxX;
        private double _currentMinY;
        private double _currentMaxY;

        private MultiLevelSamplingBuffer _samplingBuffer;
        private MultiLevelSamplingMode _samplingMode = MultiLevelSamplingMode.MinMax;
        private bool _datasetNeedsRefresh = true;
        public MultiLevelSamplingMode SamplingMode
        {
            get => _samplingMode;
            set => SetSamplingMode(value);
        }

        // ---------- 底部导航缩略条 ----------

        private PlotModel _navigatorPlotModel;
        /// <summary>
        /// 底部导航条的 PlotModel：全量数据，无交互。
        /// </summary>
        public PlotModel NavigatorPlotModel
        {
            get => _navigatorPlotModel;
            set => SetField(ref _navigatorPlotModel, value);
        }

        private double _navigatorViewMinFraction;
        /// <summary>
        /// 当前主图可见范围左边界在完整数据中的比例（0.0 ~ 1.0）。
        /// </summary>
        public double NavigatorViewMinFraction
        {
            get => _navigatorViewMinFraction;
            set => SetField(ref _navigatorViewMinFraction, value);
        }

        private double _navigatorViewMaxFraction = 1.0;
        /// <summary>
        /// 当前主图可见范围右边界在完整数据中的比例（0.0 ~ 1.0）。
        /// </summary>
        public double NavigatorViewMaxFraction
        {
            get => _navigatorViewMaxFraction;
            set => SetField(ref _navigatorViewMaxFraction, value);
        }

        /// <summary>
        /// 由导航条调用：设置新的可见范围（比例为 0.0~1.0），并请求刷新主图。
        /// </summary>
        public void SetNavigatorViewRange(double minFraction, double maxFraction)
        {
            var range = _defaultMaxX - _defaultMinX;
            if (range <= 0) return;

            var newMinX = _defaultMinX + minFraction * range;
            var newMaxX = _defaultMinX + maxFraction * range;

            // 确保范围合理
            if (newMaxX <= newMinX) return;

            // 最小范围检查仅对"缩小范围"的缩放操作生效，平移/跳转（范围不变或变大）不受限制
            var currentFractionRange = _navigatorViewMaxFraction - _navigatorViewMinFraction;
            var newFractionRange = maxFraction - minFraction;
            if (newFractionRange < currentFractionRange * 0.95 && newFractionRange < 0.001) return;

            _currentMinX = newMinX;
            _currentMaxX = newMaxX;
            UpdateNavigatorFractions();
            UpdatePlot(newMinX, newMaxX, _currentMinY, _currentMaxY);
        }

        /// <summary>
        /// 根据当前 _currentMinX/_currentMaxX 同步 NavigatorViewMinFraction / NavigatorViewMaxFraction。
        /// </summary>
        private void UpdateNavigatorFractions()
        {
            var range = _defaultMaxX - _defaultMinX;
            if (range <= 0) return;
            NavigatorViewMinFraction = ClampFraction((_currentMinX - _defaultMinX) / range);
            NavigatorViewMaxFraction = ClampFraction((_currentMaxX - _defaultMinX) / range);
        }

        private static double ClampFraction(double fraction)
        {
            if (double.IsNaN(fraction)) return 0;
            return Math.Max(0, Math.Min(1, fraction));
        }

        protected SignalChannelViewModel(
            CurrentDataset dataset,
            CurrentChannelType channelType,
            string displayName,
            string valueAxisTitle,
            string valueUnit)
        {
            CurrentDataset = dataset ?? throw new ArgumentNullException(nameof(dataset));
            _channelType = channelType;
            DisplayName = displayName;
            _valueAxisTitle = valueAxisTitle;
            _valueUnit = valueUnit;
            CurrentDataset.DataChanged += OnDatasetChanged;

            PlotModel = CreatePlotModel(_defaultMinX, _defaultMaxX, _defaultMinY, _defaultMaxY);
            _thumbnailPlotModel = CreateThumbnailPlotModel();
            NavigatorPlotModel = CreateNavigatorPlotModel();

            _photoExporter = new PhotoExportModel();
            ResetToDefaultCommand = new DelegateCommand(ResetToDefault);
            ExportPlotCommand = new DelegateCommand<string>(ExportPlot);
        }

        // ---------- 导出 & 恢复 ----------

        private readonly PhotoExportModel _photoExporter;

        public ICommand ResetToDefaultCommand { get; private set; }
        public ICommand ExportPlotCommand { get; private set; }

        private double _plotViewWidth = 800;
        public double PlotViewWidth
        {
            get => _plotViewWidth;
            set => SetField(ref _plotViewWidth, value);
        }

        private double _plotViewHeight = 500;
        public double PlotViewHeight
        {
            get => _plotViewHeight;
            set => SetField(ref _plotViewHeight, value);
        }

        private void ResetToDefault()
        {
            UpdatePlot(_defaultMinX, _defaultMaxX, _defaultMinY, _defaultMaxY);
        }

        private void ExportPlot(string option)
        {
            // option 格式: "PNG" | "SVG"（透明底）或 "PNG-White" | "SVG-White"（白底）
            var parts = option.Split('-');
            var format = parts[0];
            var whiteBg = parts.Length > 1 && parts[1] == "White";

            var originalBg = PlotModel.Background;
            if (whiteBg)
                PlotModel.Background = OxyColors.White;

            try
            {
                _photoExporter.Export(PlotModel, PlotViewWidth, PlotViewHeight, format);
            }
            finally
            {
                if (whiteBg)
                    PlotModel.Background = originalBg;
            }
        }

        // ---------- OxyPlot 绑定 ----------

        private PlotModel _plotModel;
        public PlotModel PlotModel
        {
            get => _plotModel;
            set => SetField(ref _plotModel, value);
        }

        private PlotModel CreatePlotModel(double minX, double maxX, double minY, double maxY)
        {
            var plotModel = new PlotModel
            {
                Title = DisplayName,
                TitleFontSize = 14
            };

            var timeAxisMin = ConvertLongTimeToOaDate(minX);
            var timeAxisMax = ConvertLongTimeToOaDate(maxX);
            var defaultAxisMin = ConvertLongTimeToOaDate(_defaultMinX);
            var defaultAxisMax = ConvertLongTimeToOaDate(_defaultMaxX);
            var timeRangeSize = defaultAxisMax - defaultAxisMin;
            if (timeRangeSize <= 0)
                timeRangeSize = TimeSpan.FromSeconds(1).TotalDays;

            EnsureNonZeroRange(
                ref timeAxisMin,
                ref timeAxisMax,
                TimeSpan.FromSeconds(0.5).TotalDays);

            var timeAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                Title = "时间",
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.None,
                MajorGridlineColor = OxyColor.FromArgb(30, 0, 0, 0),
                Minimum = timeAxisMin,
                Maximum = timeAxisMax,
                AbsoluteMinimum = defaultAxisMin - timeRangeSize,
                AbsoluteMaximum = defaultAxisMax + timeRangeSize
            };
            timeAxis.AxisChanged += OnAxisChanged;

            var yRange = _defaultMaxY - _defaultMinY;
            if (yRange <= 0)
                yRange = Math.Max(Math.Abs(_defaultMinY) * 0.05, 1e-6);

            EnsureNonZeroRange(ref minY, ref maxY, 1e-6);

            var valueAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = _valueAxisTitle,
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.None,
                MajorGridlineColor = OxyColor.FromArgb(30, 0, 0, 0),
                Minimum = minY,
                Maximum = maxY,
                AbsoluteMinimum = _defaultMinY - yRange,
                AbsoluteMaximum = _defaultMaxY + yRange
            };
            valueAxis.AxisChanged += OnAxisChanged;

            plotModel.Axes.Add(timeAxis);
            plotModel.Axes.Add(valueAxis);

            var lineSeries = new LineSeries
            {
                Title = DisplayName,
                Color = OxyColors.Green,
                TrackerFormatString = $"{{1}}: {{2:yyyy-MM-dd HH:mm:ss.fff}}\n{DisplayName}: {{4:0.###}}{(_valueUnit.Length == 0 ? string.Empty : " " + _valueUnit)}",
                MarkerType = MarkerType.None,
                StrokeThickness = 1.5,
                MarkerSize = 3,
                MarkerStroke = OxyColors.Blue,
                MarkerFill = OxyColors.Blue,
                EdgeRenderingMode = EdgeRenderingMode.PreferSpeed,
                Decimator = Decimator.Decimate
            };

            FillSeriesPoints(lineSeries, minX, maxX);

            plotModel.Series.Add(lineSeries);
            return plotModel;
        }

        /// <summary>
        /// 就地刷新主图曲线数据（不重建 PlotModel / 轴），配合多级缓冲快速完成。
        /// </summary>
        private void RefreshSeries(double minX, double maxX)
        {
            if (PlotModel == null || PlotModel.Series.Count == 0) return;
            if (!(PlotModel.Series[0] is LineSeries lineSeries)) return;

            lineSeries.Points.Clear();
            FillSeriesPoints(lineSeries, minX, maxX);
            PlotModel.InvalidatePlot(true);
        }

        /// <summary>
        /// 使用当前选中的多级采样缓冲填充曲线点。
        /// </summary>
        private void FillSeriesPoints(LineSeries lineSeries, double minX, double maxX)
        {
            var data = CurrentDataset.GetChannel(_channelType);
            var time = CurrentDataset.Timeline;
            var visibleStartIndex = FindFirstIndex(minX);
            var visibleEndIndex = FindLastIndex(maxX);
            var visiblePointCount = Math.Max(0, visibleEndIndex - visibleStartIndex + 1);
            // Include 5% of the visible sample count on both sides, with at least one sample.
            var padding = Math.Max(1, (visiblePointCount + 19) / 20);
            var startIndex = Math.Max(0, visibleStartIndex - padding);
            var endIndex = Math.Min(time.Count - 1, visibleEndIndex + padding);
            var pointCount = endIndex - startIndex + 1;
            const int targetPointCount = 1000;

            if (pointCount <= 0) return;

            if (targetPointCount >= pointCount)
            {
                for (var i = startIndex; i <= endIndex; i++)
                {
                    var oaDateValue = ConvertLongTimeToOaDate(time[i]);
                    lineSeries.Points.Add(new DataPoint(oaDateValue, data[i]));
                }
                return;
            }

            if (_samplingBuffer == null)
                _samplingBuffer = CreateSamplingBuffer(_samplingMode, data);

            var sampledPoints = _samplingBuffer.Sample(startIndex, endIndex, targetPointCount);
            foreach (var point in sampledPoints)
            {
                var oaDateValue = ConvertLongTimeToOaDate(time[point.Index]);
                lineSeries.Points.Add(new DataPoint(oaDateValue, point.Value));
            }
        }

        public void SetSamplingMode(MultiLevelSamplingMode mode)
        {
            if (mode != MultiLevelSamplingMode.MinMax && mode != MultiLevelSamplingMode.Average)
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported sampling mode.");
            if (_samplingMode == mode && (_samplingBuffer != null || CurrentDataset.SampleCount == 0))
            {
                OnPropertyChanged(nameof(SamplingMode));
                return;
            }

            _samplingBuffer = null;
            _samplingMode = mode;
            OnPropertyChanged(nameof(SamplingMode));
            if (CurrentDataset.SampleCount > 0)
            {
                var data = CurrentDataset.GetChannel(_channelType);
                _samplingBuffer = CreateSamplingBuffer(mode, data);
            }

            RefreshSeries(_currentMinX, _currentMaxX);
        }

        private static MultiLevelSamplingBuffer CreateSamplingBuffer(
            MultiLevelSamplingMode mode,
            System.Collections.Generic.IReadOnlyList<float> data)
        {
            switch (mode)
            {
                case MultiLevelSamplingMode.MinMax:
                    return new MultiLevelMinMaxBuffer(data);
                case MultiLevelSamplingMode.Average:
                    return new MultiLevelAverageBuffer(data);
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported sampling mode.");
            }
        }

        private int FindFirstIndex(double target)
        {
            var time = CurrentDataset.Timeline;
            int low = 0, high = CurrentDataset.SampleCount - 1;
            while (low <= high)
            {
                var mid = low + (high - low) / 2;
                if (time[mid] < target)
                    low = mid + 1;
                else
                    high = mid - 1;
            }
            return low;
        }

        private int FindLastIndex(double target)
        {
            var time = CurrentDataset.Timeline;
            int low = 0, high = CurrentDataset.SampleCount - 1;
            while (low <= high)
            {
                var mid = low + (high - low) / 2;
                if (time[mid] <= target)
                    low = mid + 1;
                else
                    high = mid - 1;
            }
            return high;
        }

        private void UpdatePlot(double minX, double maxX, double minY, double maxY)
        {
            _currentMinX = minX;
            _currentMaxX = maxX;
            _currentMinY = minY;
            _currentMaxY = maxY;
            PlotModel = CreatePlotModel(minX, maxX, minY, maxY);
            UpdateNavigatorFractions();
        }

        /// <summary>
        /// 创建缩略图专用 PlotModel（独立实例，不与主 PlotView 冲突）。
        /// 无标题、无轴标签、无交互，仅展示全量数据概览。
        /// </summary>
        private PlotModel CreateThumbnailPlotModel()
        {
            var plotModel = new PlotModel { Title = null };

            var data = CurrentDataset.GetChannel(_channelType);
            var time = CurrentDataset.Timeline;
            var sampleCount = CurrentDataset.SampleCount;
            if (sampleCount == 0)
                return plotModel;

            var timeAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                IsAxisVisible = false,
                IsPanEnabled = false,
                IsZoomEnabled = false
            };
            var valueAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                IsAxisVisible = false,
                IsPanEnabled = false,
                IsZoomEnabled = false
            };
            plotModel.Axes.Add(timeAxis);
            plotModel.Axes.Add(valueAxis);

            var lineSeries = new LineSeries
            {
                StrokeThickness = 0.8,
                Color = OxyColors.Green,
                EdgeRenderingMode = EdgeRenderingMode.PreferSpeed,
                Decimator = Decimator.Decimate
            };

            const int maxThumbPoints = 300;
            var step = Math.Max(1, (int)Math.Ceiling((double)sampleCount / maxThumbPoints));
            for (var i = 0; i < sampleCount; i += step)
            {
                var oaDate = CurrentDataset.Time
                    .AddSeconds((double)time[i] / Math.Max(CurrentDataset.SampleRate, 1))
                    .ToOADate();
                lineSeries.Points.Add(new DataPoint(oaDate, data[i]));
            }
            if ((sampleCount - 1) % step != 0)
            {
                var last = sampleCount - 1;
                var oaDate = CurrentDataset.Time
                    .AddSeconds((double)time[last] / Math.Max(CurrentDataset.SampleRate, 1))
                    .ToOADate();
                lineSeries.Points.Add(new DataPoint(oaDate, data[last]));
            }

            plotModel.Series.Add(lineSeries);
            return plotModel;
        }

        /// <summary>
        /// 创建底部导航条专用 PlotModel：全量数据、无交互、隐藏坐标轴。
        /// </summary>
        private PlotModel CreateNavigatorPlotModel()
        {
            var plotModel = new PlotModel
            {
                Title = null,
                IsLegendVisible = false
            };

            var data = CurrentDataset.GetChannel(_channelType);
            var time = CurrentDataset.Timeline;
            var sampleCount = CurrentDataset.SampleCount;
            if (sampleCount == 0)
                return plotModel;

            var minY = data[0];
            var maxY = data[0];
            for (var i = 1; i < sampleCount; i++)
            {
                if (data[i] < minY) minY = data[i];
                if (data[i] > maxY) maxY = data[i];
            }
            var yMargin = (float)((maxY - minY) * 0.05);
            if (yMargin <= 0)
                yMargin = Math.Max(Math.Abs(minY) * 0.05f, 1e-6f);
            minY -= yMargin;
            maxY += yMargin;

            var timeAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                IsAxisVisible = false,
                IsPanEnabled = false,
                IsZoomEnabled = false
            };
            var valueAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                IsAxisVisible = false,
                IsPanEnabled = false,
                IsZoomEnabled = false,
                Minimum = minY,
                Maximum = maxY
            };
            plotModel.Axes.Add(timeAxis);
            plotModel.Axes.Add(valueAxis);

            var lineSeries = new LineSeries
            {
                StrokeThickness = 0.6,
                Color = OxyColors.Green,
                EdgeRenderingMode = EdgeRenderingMode.PreferSpeed,
                Decimator = Decimator.Decimate
            };

            const int maxNavPoints = 2000;
            if (maxNavPoints >= sampleCount)
            {
                for (var i = 0; i < sampleCount; i++)
                {
                    var oaDate = CurrentDataset.Time
                        .AddSeconds((double)time[i] / Math.Max(CurrentDataset.SampleRate, 1))
                        .ToOADate();
                    lineSeries.Points.Add(new DataPoint(oaDate, data[i]));
                }
            }
            else
            {
                var sampledIndices = NormalUtils.MinMaxSampled(data, maxNavPoints, 0, sampleCount - 1);
                foreach (var index in sampledIndices)
                {
                    var oaDate = CurrentDataset.Time
                        .AddSeconds((double)time[index] / Math.Max(CurrentDataset.SampleRate, 1))
                        .ToOADate();
                    lineSeries.Points.Add(new DataPoint(oaDate, data[index]));
                }
            }

            plotModel.Series.Add(lineSeries);
            return plotModel;
        }
        
        private void OnAxisChanged(object sender, AxisChangedEventArgs e)
        {
            switch (sender)
            {
                case DateTimeAxis axis when axis.Position == AxisPosition.Bottom:
                {
                    var minX = ConvertOaDateToLongTime(axis.ActualMinimum);
                    var maxX = ConvertOaDateToLongTime(axis.ActualMaximum);
                    if (!(Math.Abs(_currentMinX - minX) > 1e-6) &&
                        !(Math.Abs(_currentMaxX - maxX) > 1e-6)) return;
                    UpdatePlot(minX, maxX, _currentMinY, _currentMaxY);
                    break;
                }
                case LinearAxis axis when axis.Position == AxisPosition.Left:
                {
                    var minY = axis.ActualMinimum;
                    var maxY = axis.ActualMaximum;
                    if (!(Math.Abs(_currentMinY - minY) > 1e-6) &&
                        !(Math.Abs(_currentMaxY - maxY) > 1e-6)) return;
                    UpdatePlot(_currentMinX, _currentMaxX, minY, maxY);
                    break;
                }
            }
        }
        
        private double ConvertLongTimeToOaDate(double longTime)
        {
            var timeFreq = Math.Max(CurrentDataset.SampleRate, 1);
            var seconds = longTime / timeFreq;
            var actualTime = CurrentDataset.Time.AddSeconds(seconds);
            return actualTime.ToOADate();
        }

        private static void EnsureNonZeroRange(ref double minimum, ref double maximum, double minimumPadding)
        {
            if (maximum > minimum) return;

            var padding = Math.Max(Math.Abs(minimum) * 0.05, minimumPadding);
            minimum -= padding;
            maximum += padding;
        }

        private double ConvertOaDateToLongTime(double oaDate)
        {
            var dateTime = DateTime.FromOADate(oaDate);
            var seconds = (dateTime - CurrentDataset.Time).TotalSeconds;
            var timeFreq = Math.Max(CurrentDataset.SampleRate, 1);
            return seconds * timeFreq;
        }

        private void UpdateAbsoluteAxisRanges()
        {
            if (PlotModel == null || PlotModel.Axes.Count < 2) return;
            if (!(PlotModel.Axes[0] is DateTimeAxis timeAxis) ||
                !(PlotModel.Axes[1] is LinearAxis valueAxis)) return;

            var minTime = ConvertLongTimeToOaDate(_defaultMinX);
            var maxTime = ConvertLongTimeToOaDate(_defaultMaxX);
            var timeRange = maxTime - minTime;
            if (timeRange <= 0)
                timeRange = TimeSpan.FromSeconds(1).TotalDays;

            timeAxis.AbsoluteMinimum = minTime - timeRange;
            timeAxis.AbsoluteMaximum = maxTime + timeRange;

            var valueRange = _defaultMaxY - _defaultMinY;
            if (valueRange <= 0)
                valueRange = Math.Max(Math.Abs(_defaultMinY) * 0.05, 1e-6);

            valueAxis.AbsoluteMinimum = _defaultMinY - valueRange;
            valueAxis.AbsoluteMaximum = _defaultMaxY + valueRange;
        }

        /// <summary>
        ///  数据更新时更新图的函数
        /// </summary>
        public void RefreshDataset()
        {
            if (!_datasetNeedsRefresh) return;
            _datasetNeedsRefresh = false;
            UpdateDataset();
        }

        private void OnDatasetChanged()
        {
            _datasetNeedsRefresh = true;
            _thumbnailPlotModel = CreateThumbnailPlotModel();
            OnPropertyChanged(nameof(ThumbnailPlotModel));
        }

        private void UpdateDataset()
        {
            var sampleCount = CurrentDataset.SampleCount;
            if (sampleCount > 0)
            {
                var data = CurrentDataset.GetChannel(_channelType);
                var time = CurrentDataset.Timeline;
                _defaultMinX = time[0];
                _defaultMaxX = time[sampleCount - 1];

                // 计算Y轴的最小最大值
                _defaultMinY = data[0];
                _defaultMaxY = data[0];
                for (var i = 1; i < sampleCount; i++)
                {
                    if (data[i] < _defaultMinY)
                        _defaultMinY = data[i];
                    if (data[i] > _defaultMaxY)
                        _defaultMaxY = data[i];
                }
            }
            else
            {
                _defaultMinX = 0;
                _defaultMaxX = 10;
                _defaultMinY = 0;
                _defaultMaxY = 10;
            }

            // 数据重新加载后只建立当前选中的采样缓冲。
            _samplingBuffer = null;
            if (sampleCount > 0)
                _samplingBuffer = CreateSamplingBuffer(
                    _samplingMode,
                    CurrentDataset.GetChannel(_channelType));

            UpdateAbsoluteAxisRanges();
            UpdatePlot(_defaultMinX, _defaultMaxX, _defaultMinY, _defaultMaxY);
            NavigatorPlotModel = CreateNavigatorPlotModel();
            UpdateNavigatorFractions();
        }
    }
}
