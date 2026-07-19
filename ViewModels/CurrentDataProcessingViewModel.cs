using CurrentDataProcessing.Commands;
using CurrentDataProcessing.Models;
using CurrentDataProcessing.ViewModels.Analysis;
using CurrentDataProcessing.ViewModels.Home;
using CurrentDataProcessing.ViewModels.Settings;
using NWaves.Signals;
using System;
using System.Windows.Input;

namespace CurrentDataProcessing.ViewModels
{
    public sealed class CurrentDataProcessingViewModel : ViewModelBase
    {
        public event Action CurrentDatasetChanged;

        public CurrentDataProcessingViewModel()
        {
            FileLoader = new FileLoadModel();
            SelectFileCommand = new DelegateCommand(SelectFile);
            ResetToDefaultCommand = new DelegateCommand(() => MainPlot.ResetToDefault());
            TimeFrequencyPlotCommand = new DelegateCommand(CreateTimeFrequencyPlot);
            FrequencyPlotCommand = new DelegateCommand(CreateFrequencyPlot);
            FrequencyStabilityPlotCommand = new DelegateCommand(CreateFrequencyStabilityPlot);
            AmplitudeDriftPlotCommand = new DelegateCommand(CreateAmplitudeDriftPlot);
            AdjacentAmplitudeDiffPlotCommand = new DelegateCommand(CreateAdjacentAmplitudeDiffPlot);
            AmplitudeDiffStatsPlotCommand = new DelegateCommand(CreateAmplitudeDiffStatsPlot);
            ExportPlotCommand = new DelegateCommand<string>(ExportPlot);
            
            MainPlot = new MainPlotViewModel(FileLoader.CurrentDataset);
            CurrentDatasetChanged += MainPlot.SetDefaultRange;
            
            SidePlot = new SidePlotViewModel();
            _photoExporter = new PhotoExportModel();

            HomeTab = new HomeTabViewModel(this);
            AnalysisTab = new AnalysisTabViewModel(this);
            SettingsTab = new SettingsTabViewModel(this);
        }

        public HomeTabViewModel HomeTab { get; }
        public AnalysisTabViewModel AnalysisTab { get; }
        public SettingsTabViewModel SettingsTab { get; }

        public ICommand SelectFileCommand { get; private set; }
        public ICommand ResetToDefaultCommand { get; private set; }
        public ICommand TimeFrequencyPlotCommand { get; private set; }
        public ICommand FrequencyPlotCommand { get; private set; }
        public ICommand FrequencyStabilityPlotCommand { get; private set; }
        public ICommand AmplitudeDriftPlotCommand { get; private set; }
        public ICommand AdjacentAmplitudeDiffPlotCommand { get; private set; }
        public ICommand AmplitudeDiffStatsPlotCommand { get; private set; }
        public ICommand ExportPlotCommand { get; private set; }

        internal FileLoadModel FileLoader { get; }

        public CurrentDataset CurrentDataset => FileLoader.CurrentDataset;

        public MainPlotViewModel MainPlot { get; }
        
        public SidePlotViewModel SidePlot { get; }

        private readonly PhotoExportModel _photoExporter;

        private double _plotViewWidth = 600;
        public double PlotViewWidth
        {
            get => _plotViewWidth;
            set => SetField(ref _plotViewWidth, value);
        }

        private double _plotViewHeight = 400;
        public double PlotViewHeight
        {
            get => _plotViewHeight;
            set => SetField(ref _plotViewHeight, value);
        }
        
        
        //UI显示的数值声明
        private DateTime _fileRecordTime;
        public DateTime FileRecordTime
        {
            get => _fileRecordTime;
            set => SetField(ref _fileRecordTime, value);
        }
        private DateTime _fileRecordEndTime;
        public DateTime FileRecordEndTime
        {
            get => _fileRecordEndTime;
            set => SetField(ref _fileRecordEndTime, value);
        }
        
        private int _sampleRate;
        public int SampleRate
        {
            get => _sampleRate;
            set => SetField(ref _sampleRate, value);
        }
        private int _fileRecordDuration;
        public int FileRecordDuration
        {
            get => _fileRecordDuration;
            set => SetField(ref _fileRecordDuration, value);
        }
        private int _fileDataLength;
        public int FileDataLength
        {
            get => _fileDataLength;
            set => SetField(ref _fileDataLength, value);
        }

        private string _fileName;
        public string FileName
        {
            get => _fileName;
            set => SetField(ref _fileName, value);
        }

        private string _fileDirectory;
        public string FileDirectory
        {
            get => _fileDirectory;
            set => SetField(ref _fileDirectory, value);
        }

        private long _fileSize;
        public long FileSize
        {
            get => _fileSize;
            set
            {
                if (SetField(ref _fileSize, value))
                    OnPropertyChanged(nameof(FileSizeText));
            }
        }

        public string FileSizeText
        {
            get
            {
                if (FileSize < 1024)
                    return $"{FileSize} B";
                if (FileSize < 1024 * 1024)
                    return $"{FileSize / 1024.0:F2} KB";
                if (FileSize < 1024 * 1024 * 1024)
                    return $"{FileSize / (1024.0 * 1024.0):F2} MB";
                return $"{FileSize / (1024.0 * 1024.0 * 1024.0):F2} GB";
            }
        }

        private DiscreteSignal GetSelectedData()
        {
            var dataset = MainPlot.GetDataset();
            if (dataset == null || dataset.Count == 0)
            {
                SidePlot.SetEmptyPlot();
                return null;
            }
            
            var startIndex = MainPlot.FirstPointIndex;
            var endIndex = MainPlot.LastPointIndex;
            var length = endIndex - startIndex + 1;

            var samples = new DiscreteSignal(MainPlot.GetSampleRate(), new float[length]);
            for (var i = 0; i < length; i++)
            {
                samples[i] = dataset[startIndex + i];
            }
            return samples;
        }
        
        private void CreateTimeFrequencyPlot()
        {
            var samples = GetSelectedData();
            if (samples == null) return;
            SidePlot.SetTimeFrequencyPlot(samples,MainPlot.GetStartDateTime());
        }
        
        private void CreateFrequencyStabilityPlot()
        {
            var samples = GetSelectedData();
            if (samples == null) return;
            SidePlot.SetFrequencyStabilityPlot(samples,MainPlot.GetStartDateTime());
        }

        private void CreateAmplitudeDriftPlot()
        {
            var samples = GetSelectedData();
            if (samples == null) return;
            SidePlot.SetAmplitudeDriftPlot(samples, MainPlot.GetStartDateTime());
        }

        private void CreateAdjacentAmplitudeDiffPlot()
        {
            var samples = GetSelectedData();
            if (samples == null) return;
            SidePlot.SetAdjacentAmplitudeDiffPlot(samples, MainPlot.GetStartDateTime());
        }

        private void CreateAmplitudeDiffStatsPlot()
        {
            var samples = GetSelectedData();
            if (samples == null) return;
            SidePlot.SetAmplitudeDiffStatsPlot(samples, MainPlot.GetStartDateTime());
        }

        private void CreateFrequencyPlot()
        {
            var samples = GetSelectedData();
            if (samples == null) return;
            SidePlot.SetFrequencyPlot(samples);
        }

        private void SelectFile()
        {
            if (!FileLoader.SelectFile()) return;

            RefreshAfterLoad();
        }

        /// <summary>
        /// 在文件重新加载后刷新所有 UI 绑定（供 DataInfoViewModel 保存修正参数后调用）。
        /// </summary>
        public void RefreshAfterReload()
        {
            RefreshAfterLoad();
        }

        private void RefreshAfterLoad()
        {
            var dataset = FileLoader.CurrentDataset;
            SampleRate = dataset.SampleRate;
            FileDataLength = dataset.SampleCount;
            FileRecordDuration = FileDataLength / SampleRate;
            FileRecordTime = dataset.Time;
            FileRecordEndTime = FileRecordTime.AddSeconds(FileRecordDuration);

            // 文件信息
            var filePath = FileLoader.LastFilePath;
            if (!string.IsNullOrEmpty(filePath))
            {
                var fileInfo = new System.IO.FileInfo(filePath);
                FileName = fileInfo.Name;
                FileDirectory = fileInfo.DirectoryName;
                FileSize = fileInfo.Length;
            }

            CurrentDatasetChanged?.Invoke();
            HomeTab.DataInfo.Refresh();
        }

        private void ExportPlot(string format)
        {
            _photoExporter.Export(MainPlot?.PlotModel, PlotViewWidth, PlotViewHeight, format);
        }
    }
}
