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
    public class CurrentChannel1ViewModel : ViewModelBase
    {
        private CurrentDataProcessingViewModel Root { get; }

        public string DisplayName => "1号电流通道";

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
        /// 由导航条调用：设置新的可见范围（比例为 0.0~1.0），并刷新主图。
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
            UpdatePlot(newMinX, newMaxX, _currentMinY, _currentMaxY);
            UpdateNavigatorFractions();
        }

        /// <summary>
        /// 根据当前 _currentMinX/_currentMaxX 同步 NavigatorViewMinFraction / NavigatorViewMaxFraction。
        /// </summary>
        private void UpdateNavigatorFractions()
        {
            var range = _defaultMaxX - _defaultMinX;
            if (range <= 0) return;
            NavigatorViewMinFraction = (_currentMinX - _defaultMinX) / range;
            NavigatorViewMaxFraction = (_currentMaxX - _defaultMinX) / range;
        }

        public CurrentChannel1ViewModel(CurrentDataProcessingViewModel root)
        {
            Root = root;
            CurrentDataset = Root.CurrentDataset;
            Root.CurrentDatasetChanged += UpdateDataset;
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
            var valueAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "电流（A）",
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
                Title = "数据",
                Color = OxyColors.Green,
                MarkerType = MarkerType.None,
                StrokeThickness = 1.5,
                MarkerSize = 3,
                MarkerStroke = OxyColors.Blue,
                MarkerFill = OxyColors.Blue,
                EdgeRenderingMode = EdgeRenderingMode.PreferSpeed,
                Decimator = Decimator.Decimate
            };

            var dataRange = CurrentDataset.SampleCount;
            var data = CurrentDataset.GetChannel(CurrentChannelType.CurrentA);
            var time = CurrentDataset.Timeline;
            var startIndex = FindFirstIndex(minX);
            var endIndex = FindLastIndex(maxX);
            
            var pointCount = endIndex - startIndex + 1;
            const int visiblePointCount = 1000;
            
            if (visiblePointCount >= pointCount)
            {
                for (var i = startIndex; i <= endIndex; i++)
                {
                    var oaDateValue = ConvertLongTimeToOaDate(time[i]);
                    lineSeries.Points.Add(new DataPoint(oaDateValue, data[i]));
                }
            }
            else
            {
                var sampledIndices = NormalUtils.MinMaxSampled(data, visiblePointCount, startIndex, endIndex);
                foreach (var index in sampledIndices)
                {
                    var oaDateValue = ConvertLongTimeToOaDate(time[index]);
                    lineSeries.Points.Add(new DataPoint(oaDateValue, data[index]));
                }
            }

            plotModel.Series.Add(lineSeries);
            return plotModel;

            int FindFirstIndex(double target)
            {
                int low = 0, high = dataRange - 1;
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

            int FindLastIndex(double target)
            {
                int low = 0, high = dataRange - 1;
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

            var data = CurrentDataset.GetChannel(CurrentChannelType.CurrentA);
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
                StrokeThickness = 0.8,
                Color = OxyColors.Green,
                EdgeRenderingMode = EdgeRenderingMode.PreferSpeed,
                Decimator = Decimator.Decimate
            };

            const int maxThumbPoints = 300;
            if (maxThumbPoints >= sampleCount)
            {
                for (var i = 0; i < sampleCount; i++)
                {
                    var oaDate = CurrentDataset.Time.AddSeconds((double)time[i] / Math.Max(CurrentDataset.SampleRate, 1)).ToOADate();
                    lineSeries.Points.Add(new DataPoint(oaDate, data[i]));
                }
            }
            else
            {
                var sampledIndices = NormalUtils.MinMaxSampled(data, maxThumbPoints, 0, sampleCount - 1);
                foreach (var index in sampledIndices)
                {
                    var oaDate = CurrentDataset.Time.AddSeconds((double)time[index] / Math.Max(CurrentDataset.SampleRate, 1)).ToOADate();
                    lineSeries.Points.Add(new DataPoint(oaDate, data[index]));
                }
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

            var data = CurrentDataset.GetChannel(CurrentChannelType.CurrentA);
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
                    var newMinX = axis.ActualMinimum;
                    var newMaxX = axis.ActualMaximum;
                    var convertedMinX = ConvertOaDateToLongTime(newMinX);
                    var convertedMaxX = ConvertOaDateToLongTime(newMaxX);
                    if (!(Math.Abs(_currentMinX - convertedMinX) > 1e-6) && !(Math.Abs(_currentMaxX - convertedMaxX) > 1e-6)) return;
                    UpdatePlot(convertedMinX, convertedMaxX, _currentMinY, _currentMaxY);
                    break;
                }
                case LinearAxis linearAxis when linearAxis.Position == AxisPosition.Left:
                {
                    var newMinY = linearAxis.ActualMinimum;
                    var newMaxY = linearAxis.ActualMaximum;
                    if (!(Math.Abs(_currentMinY - newMinY) > 1e-6) && !(Math.Abs(_currentMaxY - newMaxY) > 1e-6)) return;
                    UpdatePlot(_currentMinX, _currentMaxX, newMinY, newMaxY);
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

        private double ConvertOaDateToLongTime(double oaDate)
        {
            var dateTime = DateTime.FromOADate(oaDate);
            var seconds = (dateTime - CurrentDataset.Time).TotalSeconds;
            var timeFreq = Math.Max(CurrentDataset.SampleRate, 1);
            return seconds * timeFreq;
        }

        /// <summary>
        ///  数据更新时更新图的函数
        /// </summary>
        private void UpdateDataset()
        {
            var sampleCount = CurrentDataset.SampleCount;
            if (sampleCount > 0)
            {
                var data = CurrentDataset.GetChannel(CurrentChannelType.CurrentA);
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

            UpdatePlot(_defaultMinX, _defaultMaxX, _defaultMinY, _defaultMaxY);
            _thumbnailPlotModel = CreateThumbnailPlotModel();
            OnPropertyChanged(nameof(ThumbnailPlotModel));
            NavigatorPlotModel = CreateNavigatorPlotModel();
            UpdateNavigatorFractions();
        }
    }
}
