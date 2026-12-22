using System;
using System.Collections.Generic;
using System.Windows.Input;
using CurrentDataProcessing.Commands;
using CurrentDataProcessing.Models;
using NWaves.Signals;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public abstract class DatasetAnalysisViewModel : ViewModelBase
    {
        private const int MinPointCount = 2;
        private static readonly ChannelOption[] ChannelOptions =
        {
            new ChannelOption(CurrentChannelType.CurrentA, "霍尔传感电流"),
            new ChannelOption(CurrentChannelType.CurrentB, "采样电阻电流"),
            new ChannelOption(CurrentChannelType.Voltage, "极间电压"),
            new ChannelOption(CurrentChannelType.ControlWave, "控制波形")
        };

        private readonly CurrentDataset _dataset;
        private readonly AnalysisPlotViewModel _analysisPlot = new AnalysisPlotViewModel();
        private readonly PhotoExportModel _photoExporter = new PhotoExportModel();
        private int _startIndex;
        private int _endIndex;
        private int _sampleCount;
        private bool _datasetNeedsRefresh = true;
        private CurrentChannelType _selectedChannel;
        private PlotModel _navigatorPlotModel;
        private string _analysisFrequencyText = "0.05";
        private string _signalPeriodText = "20";
        private double _plotViewWidth = 800;
        private double _plotViewHeight = 500;

        protected DatasetAnalysisViewModel(CurrentDataset dataset)
        {
            _dataset = dataset ?? throw new ArgumentNullException(nameof(dataset));
            UpdateCommand = new DelegateCommand(UpdateAnalysisPlot);
            ResetPlotViewCommand = new DelegateCommand(ResetPlotView);
            ExportPlotCommand = new DelegateCommand<string>(ExportPlot);
            _dataset.DataChanged += MarkDatasetChanged;

            ResetRangeToDataset();
            UpdateNavigatorPlot();
            UpdateAnalysisPlot();
        }

        public void RefreshDataset()
        {
            if (!_datasetNeedsRefresh) return;
            _datasetNeedsRefresh = false;
            OnDatasetChanged();
        }

        public abstract string DisplayName { get; }
        protected abstract string PlotTitle { get; }
        public virtual bool ShowsAnalysisFrequency => false;
        public virtual bool ShowsSignalPeriod => false;
        public virtual bool ShowsDecimationFactor => false;

        public IReadOnlyList<ChannelOption> Channels => ChannelOptions;
        public DelegateCommand UpdateCommand { get; }
        public ICommand ResetPlotViewCommand { get; }
        public ICommand ExportPlotCommand { get; }

        public PlotModel PlotModel => _analysisPlot.PlotModel;

        public PlotModel NavigatorPlotModel
        {
            get => _navigatorPlotModel;
            private set => SetField(ref _navigatorPlotModel, value);
        }

        public double PlotViewWidth
        {
            get => _plotViewWidth;
            set => SetField(ref _plotViewWidth, value);
        }

        public double PlotViewHeight
        {
            get => _plotViewHeight;
            set => SetField(ref _plotViewHeight, value);
        }

        public string AnalysisFrequencyText
        {
            get => _analysisFrequencyText;
            set => SetField(ref _analysisFrequencyText, value);
        }

        public string SignalPeriodText
        {
            get => _signalPeriodText;
            set => SetField(ref _signalPeriodText, value);
        }

        public string DecimateFactor
        {
            get => _analysisPlot.DecimateFactor;
            set
            {
                if (_analysisPlot.DecimateFactor == value) return;
                _analysisPlot.DecimateFactor = value;
                OnPropertyChanged();
            }
        }

        public CurrentChannelType SelectedChannel
        {
            get => _selectedChannel;
            set
            {
                if (!SetField(ref _selectedChannel, value)) return;
                UpdateNavigatorPlot();
                UpdateAnalysisPlot();
            }
        }

        public double NavigatorViewMinFraction =>
            _sampleCount == 0 ? 0 : (double)_startIndex / _sampleCount;

        public double NavigatorViewMaxFraction =>
            _sampleCount == 0 ? 1 : (double)(_endIndex + 1) / _sampleCount;

        public int StartPointNumber
        {
            get => _sampleCount == 0 ? 0 : _startIndex + 1;
            set => SetRange(Clamp(value - 1, 0, Math.Max(0, _sampleCount - 1)), _endIndex);
        }

        public int EndPointNumber
        {
            get => _sampleCount == 0 ? 0 : _endIndex + 1;
            set => SetRange(_startIndex, Clamp(value - 1, _startIndex, Math.Max(_startIndex, _sampleCount - 1)));
        }

        public int PointCount
        {
            get => _sampleCount == 0 ? 0 : _endIndex - _startIndex + 1;
            set
            {
                if (_sampleCount == 0) return;
                var available = _sampleCount - _startIndex;
                var count = Clamp(value, Math.Min(MinPointCount, available), available);
                SetRange(_startIndex, _startIndex + count - 1);
            }
        }

        public double StartTimeSeconds
        {
            get => GetSampleRate() <= 0 ? 0 : (double)_startIndex / GetSampleRate();
            set
            {
                if (_sampleCount == 0) return;
                var start = TimeToIndex(value);
                SetRange(start, Math.Max(start + MinPointCount - 1, _endIndex));
            }
        }

        public double EndTimeSeconds
        {
            get => GetSampleRate() <= 0 ? 0 : (double)_endIndex / GetSampleRate();
            set
            {
                if (_sampleCount == 0) return;
                var end = TimeToIndex(value);
                SetRange(Math.Min(_startIndex, end), end);
            }
        }

        public double DurationSeconds
        {
            get => GetSampleRate() <= 0 || _sampleCount == 0
                ? 0
                : (double)(_endIndex - _startIndex) / GetSampleRate();
            set
            {
                if (_sampleCount == 0) return;
                var rate = GetSampleRate();
                if (rate <= 0) return;
                var available = _sampleCount - _startIndex;
                var maxDuration = (double)(available - 1) / rate;
                var duration = double.IsNaN(value) || double.IsInfinity(value)
                    ? 0
                    : Math.Max(0, Math.Min(value, maxDuration));
                var count = (int)Math.Round(duration * rate) + 1;
                count = Clamp(count, Math.Min(MinPointCount, available), available);
                SetRange(_startIndex, _startIndex + count - 1);
            }
        }

        public void SetNavigatorViewRange(double minFraction, double maxFraction)
        {
            if (_sampleCount == 0) return;

            minFraction = ClampFraction(minFraction);
            maxFraction = ClampFraction(maxFraction);
            if (maxFraction < minFraction)
                maxFraction = minFraction;

            var start = Clamp((int)Math.Floor(minFraction * _sampleCount), 0, _sampleCount - 1);
            var end = Clamp((int)Math.Ceiling(maxFraction * _sampleCount) - 1, start, _sampleCount - 1);
            SetRange(start, end);
        }

        protected abstract void CreateAnalysisPlot(DiscreteSignal signal, DateTime startTime);

        private void UpdateAnalysisPlot()
        {
            var sampleRate = _dataset.SampleRate;
            if (_sampleCount == 0)
            {
                _analysisPlot.SetEmptyPlot(PlotTitle, "尚未加载数据");
            }
            else if (sampleRate <= 0)
            {
                _analysisPlot.SetEmptyPlot(PlotTitle, "采样率无效，无法进行分析");
            }
            else if (_endIndex - _startIndex + 1 < MinPointCount)
            {
                _analysisPlot.SetEmptyPlot(PlotTitle, "当前选取的数据点数不足");
            }
            else
            {
                var source = _dataset.GetChannel(_selectedChannel);
                var samples = new float[_endIndex - _startIndex + 1];
                for (var i = 0; i < samples.Length; i++)
                    samples[i] = source[_startIndex + i];

                _analysisPlot.AnalysisFrequencyText = AnalysisFrequencyText;
                _analysisPlot.SignalPeriodText = SignalPeriodText;
                var startTime = _dataset.Time.AddSeconds(
                    (double)_dataset.Timeline[_startIndex] / sampleRate);
                CreateAnalysisPlot(new DiscreteSignal(sampleRate, samples), startTime);
            }

            OnPropertyChanged(nameof(PlotModel));
        }

        private void ResetPlotView()
        {
            PlotModel.ResetAllAxes();
            PlotModel.InvalidatePlot(false);
        }

        private void ExportPlot(string option)
        {
            var parts = option.Split('-');
            var format = parts[0];
            var whiteBackground = parts.Length > 1 && parts[1] == "White";
            var originalBackground = PlotModel.Background;
            if (whiteBackground)
                PlotModel.Background = OxyColors.White;
            try
            {
                _photoExporter.Export(PlotModel, PlotViewWidth, PlotViewHeight, format);
            }
            finally
            {
                if (whiteBackground)
                    PlotModel.Background = originalBackground;
            }
        }

        private void MarkDatasetChanged()
        {
            _datasetNeedsRefresh = true;
        }

        private void OnDatasetChanged()
        {
            ResetRangeToDataset();
            UpdateNavigatorPlot();
            UpdateAnalysisPlot();
        }

        private void ResetRangeToDataset()
        {
            _sampleCount = _dataset.SampleCount;
            _startIndex = 0;
            _endIndex = Math.Max(0, _sampleCount - 1);
            NotifyRangeChanged();
        }

        private void SetRange(int start, int end)
        {
            if (_sampleCount == 0)
            {
                _startIndex = 0;
                _endIndex = 0;
            }
            else if (_sampleCount == 1)
            {
                _startIndex = 0;
                _endIndex = 0;
            }
            else
            {
                _startIndex = Clamp(start, 0, _sampleCount - MinPointCount);
                _endIndex = Clamp(end, _startIndex + MinPointCount - 1, _sampleCount - 1);
            }

            NotifyRangeChanged();
        }

        private void NotifyRangeChanged()
        {
            OnPropertyChanged(nameof(StartPointNumber));
            OnPropertyChanged(nameof(EndPointNumber));
            OnPropertyChanged(nameof(PointCount));
            OnPropertyChanged(nameof(StartTimeSeconds));
            OnPropertyChanged(nameof(EndTimeSeconds));
            OnPropertyChanged(nameof(DurationSeconds));
            OnPropertyChanged(nameof(NavigatorViewMinFraction));
            OnPropertyChanged(nameof(NavigatorViewMaxFraction));
        }

        private int TimeToIndex(double seconds)
        {
            var rate = GetSampleRate();
            if (rate <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                return _startIndex;
            var maxSeconds = (double)(_sampleCount - 1) / rate;
            seconds = Math.Max(0, Math.Min(seconds, maxSeconds));
            return (int)Math.Round(seconds * rate);
        }

        private int GetSampleRate()
        {
            return _dataset.SampleRate;
        }

        private void UpdateNavigatorPlot()
        {
            var plotModel = new PlotModel { IsLegendVisible = false };
            if (_dataset.SampleCount == 0)
            {
                NavigatorPlotModel = plotModel;
                return;
            }

            var data = _dataset.GetChannel(_selectedChannel);
            var time = _dataset.Timeline;
            var minY = data[0];
            var maxY = data[0];
            for (var i = 1; i < _dataset.SampleCount; i++)
            {
                minY = Math.Min(minY, data[i]);
                maxY = Math.Max(maxY, data[i]);
            }

            var margin = (maxY - minY) * 0.05;
            if (margin <= 0) margin = 1;
            plotModel.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                IsAxisVisible = false,
                IsPanEnabled = false,
                IsZoomEnabled = false
            });
            plotModel.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                IsAxisVisible = false,
                IsPanEnabled = false,
                IsZoomEnabled = false,
                Minimum = minY - margin,
                Maximum = maxY + margin
            });

            var series = new LineSeries
            {
                StrokeThickness = 0.6,
                Color = OxyColors.Green,
                EdgeRenderingMode = EdgeRenderingMode.PreferSpeed,
                Decimator = Decimator.Decimate
            };
            const int maxPoints = 2000;
            var step = Math.Max(1, (int)Math.Ceiling((double)_dataset.SampleCount / maxPoints));
            for (var i = 0; i < _dataset.SampleCount; i += step)
            {
                var oaDate = _dataset.Time.AddSeconds(
                    (double)time[i] / Math.Max(_dataset.SampleRate, 1)).ToOADate();
                series.Points.Add(new DataPoint(oaDate, data[i]));
            }
            if ((_dataset.SampleCount - 1) % step != 0)
            {
                var last = _dataset.SampleCount - 1;
                var oaDate = _dataset.Time.AddSeconds(
                    (double)time[last] / Math.Max(_dataset.SampleRate, 1)).ToOADate();
                series.Points.Add(new DataPoint(oaDate, data[last]));
            }

            plotModel.Series.Add(series);
            NavigatorPlotModel = plotModel;
        }

        private static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private static double ClampFraction(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return 0;
            return Math.Max(0, Math.Min(1, value));
        }

        public sealed class ChannelOption
        {
            public ChannelOption(CurrentChannelType channel, string displayName)
            {
                Channel = channel;
                DisplayName = displayName;
            }

            public CurrentChannelType Channel { get; }
            public string DisplayName { get; }
        }

        protected AnalysisPlotViewModel AnalysisPlot => _analysisPlot;
    }
}
