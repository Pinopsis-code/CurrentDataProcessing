using CurrentDataProcessing.Commands;
using CurrentDataProcessing.Models;
using Microsoft.Win32;
using NWaves.Signals;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace CurrentDataProcessing.ViewModels
{
    public sealed class CurrentDataProcessingViewModel : INotifyPropertyChanged
    {

        public CurrentDataProcessingViewModel()
        {
            FileLoader = new FileLoadModel();
            SelectFileCommand = new DelegateCommand(SelectFile);
            FormulaSettingsCommand = new DelegateCommand(OpenFormulaSettings);
            ResetToDefaultCommand = new DelegateCommand(() => MainPlot.ResetToDefault());
            TimeFrequencyPlotCommand = new DelegateCommand(CreateTimeFrequencyPlot);
            FrequencyPlotCommand = new DelegateCommand(CreateFrequencyPlot);
            FrequencyStabilityPlotCommand = new DelegateCommand(CreateFrequencyStabilityPlot);
            AmplitudeDriftPlotCommand = new DelegateCommand(CreateAmplitudeDriftPlot);
            AdjacentAmplitudeDiffPlotCommand = new DelegateCommand(CreateAdjacentAmplitudeDiffPlot);
            AmplitudeDiffStatsPlotCommand = new DelegateCommand(CreateAmplitudeDiffStatsPlot);
            MainPlot = new MainPlotViewModel(FileLoader.CurrentDataset);
            SidePlot = new SidePlotViewModel();
        }

        public ICommand SelectFileCommand { get; private set; }
        public ICommand FormulaSettingsCommand { get; private set; }
        public ICommand ResetToDefaultCommand { get; private set; }
        public ICommand TimeFrequencyPlotCommand { get; private set; }
        public ICommand FrequencyPlotCommand { get; private set; }
        public ICommand FrequencyStabilityPlotCommand { get; private set; }
        public ICommand AmplitudeDriftPlotCommand { get; private set; }
        public ICommand AdjacentAmplitudeDiffPlotCommand { get; private set; }
        public ICommand AmplitudeDiffStatsPlotCommand { get; private set; }

        private FileLoadModel FileLoader { get; }

        private string _currentFilePath;

        public MainPlotViewModel MainPlot { get; }
        
        public SidePlotViewModel SidePlot { get; }
        
        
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
        private float _continuity;
        public float Continuity
        {
            get => _continuity;
            set => SetField(ref _continuity, value);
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

        private void OpenFormulaSettings()
        {
            var dialog = new FormulaSettingsWindow(FileLoader.ConversionFormula);
            var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            if (owner != null) dialog.Owner = owner;

            if (dialog.ShowDialog() != true) return;

            FileLoader.ConversionFormula = dialog.Result;
            try
            {
                dialog.Result.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"公式设置保存失败：{ex.Message}", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            if (!string.IsNullOrEmpty(_currentFilePath))
            {
                LoadFile(_currentFilePath);
            }
        }

        private void SelectFile()
        {
            var openFileDialog = new OpenFileDialog
            {
                Title = "选择文件",
                InitialDirectory = Environment.CurrentDirectory,
                Filter = "txt file (*.txt)|*.txt|All files (*.*)|*.*"
            };

            var result = openFileDialog.ShowDialog();
            if (result != true) return;

            LoadFile(openFileDialog.FileName);
        }

        private void LoadFile(string filePath)
        {
            try
            {
                FileLoader.LoadFile(filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"文件加载失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _currentFilePath = filePath;

            if (FileLoader.CurrentDataset.SampleCount > 0)
            {
                MainPlot.SetDefaultRange();
            }
            else
            {
                MainPlot.UpdatePlot(0, 10, 0, 10);
            }

            var dataset = FileLoader.CurrentDataset;
            SampleRate = dataset.SampleRate;
            FileDataLength = dataset.SampleCount;
            // 丢帧时时间轴跨度大于样本数/采样率，记录时长按时间轴实际跨度计算
            var timeSpan = dataset.SampleCount > 1
                ? dataset.Timeline[dataset.SampleCount - 1] - dataset.Timeline[0] + 1
                : dataset.SampleCount;
            FileRecordDuration = (int)(timeSpan / Math.Max(dataset.SampleRate, 1));
            FileRecordTime = dataset.Time;
            FileRecordEndTime = FileRecordTime.AddSeconds(FileRecordDuration);

            var current = dataset.GetChannel(CurrentChannelType.CurrentA);
            var threshold = (dataset.MaxCurrent - dataset.MinCurrent) * 0.2;
            var average = (dataset.MaxCurrent + dataset.MinCurrent) / 2;
            var highLevelCurrentCount = 0;
            var startFlag = false;
            var startSampleCount = 0;
            var endSampleCount = 0;
            foreach (var value in current)
            {
                if (value > average + threshold || value < average - threshold)
                {
                    highLevelCurrentCount++;
                    startFlag = true;
                    endSampleCount = 0;
                }
                else
                {
                    if (startFlag == false) startSampleCount++;
                    endSampleCount++;
                }
            }

            var effectiveSampleCount = dataset.SampleCount - startSampleCount - endSampleCount;
            Continuity = effectiveSampleCount > 0 ? (float)highLevelCurrentCount / effectiveSampleCount : 0f;
        }



        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;
            OnPropertyChanged(propertyName);
        }
    }
}
