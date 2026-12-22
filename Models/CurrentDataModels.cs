using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace CurrentDataProcessing.Models
{
    /// <summary>
    /// 电流数据集，包含时间、采样频率、采样点数。
    /// </summary>
    public sealed class CurrentDataset
    {
        public event Action DataChanged;

        public CurrentDataset(
            DateTime time,
            int sampleRate)
            : this(new CurrentDataFileInfo { Time = time, SampleRate = sampleRate })
        {
        }

        public CurrentDataset(CurrentDataFileInfo fileInfo)
            : this(fileInfo, 1100000)
        {
        }

        internal CurrentDataset(CurrentDataFileInfo fileInfo, int initialCapacity)
        {
            Time = fileInfo.Time;
            SampleRate = fileInfo.SampleRate;
            _timeline = new List<long>(initialCapacity);
            _channel1 = new List<float>(initialCapacity);
            _channel2 = new List<float>(initialCapacity);
            _channel3 = new List<float>(initialCapacity);
            _channel4 = new List<float>(initialCapacity);
        }
        
        public DateTime Time { get; set; }

        public int SampleRate { get; set; }
        
        private List<long> _timeline;
        private List<float> _channel1;
        private List<float> _channel2;
        private List<float> _channel3;
        private List<float> _channel4;
        public IReadOnlyList<long> Timeline => _timeline;
        
        public int SampleCount { get; private set; }

        public void AddSample(long time, float channel1, float channel2, float channel3, float channel4)
        {
            _timeline.Add(time);
            _channel1.Add(channel1);
            _channel2.Add(channel2);
            _channel3.Add(channel3);
            _channel4.Add(channel4);
            SampleCount++;
        }

        public void ClearSeries()
        {
            _timeline.Clear();
            _channel1.Clear();
            _channel2.Clear();
            _channel3.Clear();
            _channel4.Clear();
            SampleCount = 0;
        }

        internal void ReplaceData(CurrentDataset source)
        {
            Time = source.Time;
            SampleRate = source.SampleRate;
            _timeline = source._timeline;
            _channel1 = source._channel1;
            _channel2 = source._channel2;
            _channel3 = source._channel3;
            _channel4 = source._channel4;
            SampleCount = source.SampleCount;
        }

        public async Task NotifyDataChangedAsync(Dispatcher dispatcher)
        {
            if (dispatcher == null)
                throw new ArgumentNullException(nameof(dispatcher));

            var handlers = DataChanged;
            if (handlers == null) return;

            foreach (Action handler in handlers.GetInvocationList())
            {
                await dispatcher.InvokeAsync(handler, DispatcherPriority.Background).Task;
            }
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
