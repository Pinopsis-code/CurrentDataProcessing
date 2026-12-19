using CurrentDataProcessing.Models;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using CurrentDataProcessing.Utils;

namespace CurrentDataProcessing.ViewModels
{
    public sealed class MainPlotViewModel : INotifyPropertyChanged
    {
        
        private double _defaultMinX;
        private double _defaultMaxX = 10;
        private double _defaultMinY;
        private double _defaultMaxY = 10;


        private double _currentMinX;
        private double _currentMaxX;
        private double _currentMinY;
        private double _currentMaxY;

        // OLE 日期（OADate）只支持 0100-01-01 ~ 9999-12-31，越界会让 ToOADate/FromOADate 抛异常
        private static readonly DateTime MinOaDateTime = DateTime.FromOADate(-657434.0);
        private static readonly DateTime MaxOaDateTime = DateTime.FromOADate(2958465.0);
        private static readonly double MinOaDate = MinOaDateTime.ToOADate();
        private static readonly double MaxOaDate = MaxOaDateTime.ToOADate();

        // 文件尚未加载时时间戳为默认值，转换后上下限会重合，需要保留一个最小跨度
        private const double MinTimeAxisRange = 1.0 / 86400.0;

        public MainPlotViewModel(CurrentDataset dataset)
        {
            CurrentDataset = dataset ?? throw new ArgumentNullException(nameof(dataset));
            PlotModel = CreatePlotModel(_defaultMinX, _defaultMaxX, _defaultMinY, _defaultMaxY);
        }

        private CurrentDataset CurrentDataset { get; }

        private PlotModel _plotModel;
        public PlotModel PlotModel
        {
            get => _plotModel;
            set => SetField(ref _plotModel, value);
        }

        public int FirstPointIndex { get; private set; }

        public int LastPointIndex { get; private set; }
        
        public static Array AllChannels => Enum.GetValues(typeof(CurrentChannelType));
        
        private CurrentChannelType _selectedChannel = CurrentChannelType.CurrentA;

        public CurrentChannelType SelectedChannel
        {
            get => _selectedChannel;
            set
            {
                SetField(ref _selectedChannel, value);
                OnChannelChanged();
            } 
        }
        

        public IReadOnlyList<float> GetDataset()
        {
            return CurrentDataset.GetChannel(SelectedChannel);
        }

        public int GetSampleRate()
        {
            return CurrentDataset.SampleRate;
        }
        public DateTime GetStartDateTime()
        {
            var timeline = CurrentDataset.Timeline;
            if (timeline.Count == 0) return CurrentDataset.Time;
            var index = Math.Min(Math.Max(FirstPointIndex, 0), timeline.Count - 1);
            return DateTime.FromOADate(ConvertLongTimeToOaDate(timeline[index]));
        }

        public void SetDefaultRange()
        {
            var sampleCount = CurrentDataset.SampleCount;
            if (sampleCount > 0)
            {
                var data = CurrentDataset.GetChannel(SelectedChannel);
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

            // 数据时间戳乱序或取值异常时保证坐标轴区间有效
            if (!(_defaultMaxX > _defaultMinX)) _defaultMaxX = _defaultMinX + 1;
            if (!(_defaultMaxY > _defaultMinY)) _defaultMaxY = _defaultMinY + 1;

            UpdatePlot(_defaultMinX, _defaultMaxX, _defaultMinY, _defaultMaxY);
        }

        public void UpdatePlot(double minX, double maxX, double minY, double maxY)
        {
            _currentMinX = minX;
            _currentMaxX = maxX;
            _currentMinY = minY;
            _currentMaxY = maxY;
            PlotModel = CreatePlotModel(minX, maxX, minY, maxY);
        }

        public void ResetToDefault()
        {
            UpdatePlot(_defaultMinX, _defaultMaxX, _defaultMinY, _defaultMaxY);
        }

        private PlotModel CreatePlotModel(double minX, double maxX, double minY, double maxY)
        {
            var plotModel = new PlotModel
            {
                Title = $"通道 {SelectedChannel}",
                TitleFontSize = 14,
            };

            var timeAxisMin = ConvertLongTimeToOaDate(minX);
            var timeAxisMax = ConvertLongTimeToOaDate(maxX);
            var defaultAxisMin = ConvertLongTimeToOaDate(_defaultMinX);
            var defaultAxisMax = ConvertLongTimeToOaDate(_defaultMaxX);
            if (!(defaultAxisMax > defaultAxisMin)) defaultAxisMax = defaultAxisMin + MinTimeAxisRange;
            if (!(timeAxisMax > timeAxisMin)) timeAxisMax = timeAxisMin + MinTimeAxisRange;
            var timeRangeSize = defaultAxisMax - defaultAxisMin;
            var absoluteMin = Math.Max(MinOaDate, defaultAxisMin - timeRangeSize);
            var absoluteMax = Math.Min(MaxOaDate, defaultAxisMax + timeRangeSize);

            var timeAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                Title = "时间",
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.None,
                MajorGridlineColor = OxyColor.FromArgb(30, 0, 0, 0),
                Minimum = timeAxisMin,
                Maximum = timeAxisMax,
                AbsoluteMinimum = absoluteMin,
                AbsoluteMaximum = absoluteMax
            };
            timeAxis.AxisChanged += OnAxisChanged;

            var yRange = _defaultMaxY - _defaultMinY;
            var title = (SelectedChannel == CurrentChannelType.CurrentA ||
                         SelectedChannel == CurrentChannelType.CurrentB)
                ? "电流(A)"
                : "电压(V)";
            var valueAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = title,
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
                MarkerType = MarkerType.None,
                StrokeThickness = 1.5,
                MarkerSize = 3,
                MarkerStroke = OxyColors.Blue,
                MarkerFill = OxyColors.Blue,
                EdgeRenderingMode = EdgeRenderingMode.PreferSpeed,
                Decimator = Decimator.Decimate
            };

            var dataRange = CurrentDataset.SampleCount;
            var data = CurrentDataset.GetChannel(SelectedChannel);
            var time = CurrentDataset.Timeline;
            var startIndex = FindFirstIndex(minX);
            var endIndex = FindLastIndex(maxX);
            
            FirstPointIndex = startIndex;
            LastPointIndex = endIndex;
            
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

        private void OnChannelChanged()
        {
            SetDefaultRange();
        }

        private double ConvertLongTimeToOaDate(double longTime)
        {
            if (double.IsNaN(longTime) || double.IsInfinity(longTime)) return MinOaDate;

            var timeFreq = Math.Max(CurrentDataset.SampleRate, 1);
            var seconds = longTime / timeFreq;

            DateTime actualTime;
            try
            {
                actualTime = CurrentDataset.Time.AddSeconds(seconds);
            }
            catch (ArgumentOutOfRangeException)
            {
                actualTime = seconds < 0 ? MinOaDateTime : MaxOaDateTime;
            }

            // OLE 日期只支持 0100-01-01 ~ 9999-12-31，越界时 ToOADate 会抛 OverflowException
            if (actualTime < MinOaDateTime) actualTime = MinOaDateTime;
            if (actualTime > MaxOaDateTime) actualTime = MaxOaDateTime;
            return actualTime.ToOADate();
        }

        private double ConvertOaDateToLongTime(double oaDate)
        {
            var dateTime = DateTime.FromOADate(oaDate);
            var seconds = (dateTime - CurrentDataset.Time).TotalSeconds;
            var timeFreq = Math.Max(CurrentDataset.SampleRate, 1);
            return seconds * timeFreq;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
