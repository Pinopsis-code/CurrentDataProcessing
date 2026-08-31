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
using System.Windows.Input;

namespace CurrentDataProcessing.ViewModels
{
    public sealed class CurrentDataProcessingViewModel : INotifyPropertyChanged
    {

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
            MainPlot = new MainPlotViewModel(FileLoader.CurrentDataset);
            SidePlot = new SidePlotViewModel();
        }

        public ICommand SelectFileCommand { get; private set; }
        public ICommand ResetToDefaultCommand { get; private set; }
        public ICommand TimeFrequencyPlotCommand { get; private set; }
        public ICommand FrequencyPlotCommand { get; private set; }
        public ICommand FrequencyStabilityPlotCommand { get; private set; }
        public ICommand AmplitudeDriftPlotCommand { get; private set; }
        public ICommand AdjacentAmplitudeDiffPlotCommand { get; private set; }
        public ICommand AmplitudeDiffStatsPlotCommand { get; private set; }

        private FileLoadModel FileLoader { get; }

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
            FileLoader.LoadFile(openFileDialog.FileName);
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
            FileRecordDuration = FileDataLength / SampleRate;
            FileRecordTime = dataset.Time;
            FileRecordEndTime = FileRecordTime.AddSeconds(FileRecordDuration);

            var current = dataset.GetChannel(CurrentChannelType.CurrentA);
            var threshold = (dataset.MaxCurrent - dataset.MinCurrent) * 0.2;
            var average = (dataset.MaxCurrent + dataset.MinCurrent) / 2;
            var lowLevelCurrentCount = current.Count(value => value < average + threshold && value > average - threshold);
            Continuity = 1 - (float)lowLevelCurrentCount / dataset.SampleCount;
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
