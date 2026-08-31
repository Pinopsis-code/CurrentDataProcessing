using System;
using System.Collections.Generic;

namespace CurrentDataProcessing.Models
{
    /// <summary>
    /// 电流数据集，包含时间、采样频率、采样点数。
    /// </summary>
    public sealed class CurrentDataset
    {
        public CurrentDataset(
            DateTime time,
            int sampleRate)
        {
            Time = time;
            SampleRate = sampleRate;
            MaxCurrent = float.MinValue;
            MinCurrent = float.MaxValue;
        }

        public CurrentDataset(CurrentDataFileInfo fileInfo)
        {
            Time = fileInfo.Time;
            SampleRate = fileInfo.SampleRate;
        }
        
        public DateTime Time { get; set; }

        public int SampleRate { get; set; }
        
        private readonly List<long> _timeline = new List<long>(1100000);
        private readonly List<float> _channel1 = new List<float>(1100000);
        private readonly List<float> _channel2 = new List<float>(1100000);
        private readonly List<float> _channel3 = new List<float>(1100000);
        private readonly List<float> _channel4 = new List<float>(1100000);
        public IReadOnlyList<long> Timeline => _timeline;
        
        public int SampleCount { get; private set; }
        public float MaxCurrent { get; private set; }
        public float MinCurrent { get; private set; }

        public void AddSample(long time, float channel1, float channel2, float channel3, float channel4)
        {
            _timeline.Add(time);
            _channel1.Add(channel1);
            _channel2.Add(channel2);
            _channel3.Add(channel3);
            _channel4.Add(channel4);
            if (MaxCurrent < channel1) MaxCurrent = channel1;
            if (MinCurrent > channel1) MinCurrent = channel1;
            SampleCount++;
        }

        public void ClearSeries()
        {
            _timeline.Clear();
            _channel1.Clear();
            _channel2.Clear();
            _channel3.Clear();
            _channel4.Clear();
            MaxCurrent = float.MinValue;
            MinCurrent = float.MaxValue;
            SampleCount = 0;
        }

        public IReadOnlyList<float> GetChannel(CurrentChannelType channel)
        {
            switch (channel)
            {
                case CurrentChannelType.CurrentA: return _channel1;
                case CurrentChannelType.CurrentB: return _channel2;
                case CurrentChannelType.Voltage: return _channel3;
                case CurrentChannelType.ControlWave: return _channel4;
                default:
                    throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            }
        }
        
    }

    /// <summary>
    /// 文件头基础信息（开始时间、采样频率）。
    /// </summary>
    public sealed class CurrentDataFileInfo
    {
        public DateTime Time { get; set; }

        public int SampleRate { get; set; } = 150;
    }

    public enum CurrentChannelType
    {
        CurrentA = 0,
        CurrentB = 1,
        Voltage = 2,
        ControlWave = 3
    }
}
