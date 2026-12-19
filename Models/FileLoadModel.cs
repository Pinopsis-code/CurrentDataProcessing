using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace CurrentDataProcessing.Models
{
    public class FileLoadModel
    {
        private const int HeaderSize = 512;

        // 旧格式：每条记录 21 字节（4 字节时间 + 4 个 2 字节通道 + 9 字节附加数据）
        private const int LegacyFrameSize = 21;

        // TF 卡格式：每帧 15 字节（0: 帧头 0x40，1~4: 采样计数，5~12: 四个 2 字节通道，13~14: 未使用）
        private const int TfCardFrameSize = 15;
        private const byte TfCardFrameHeader = 0x40;

        // 文件格式匹配
        private static readonly Regex StartTimeRegex = new Regex(
            "#Start_Time:(\\d{4}-\\d{2}-\\d{2}_\\d{2}:\\d{2}:\\d{2}:\\d{3})",
            RegexOptions.Compiled);
        private static readonly Regex SampleRegex = new Regex(
            "#Sample:(\\d+)Hz",
            RegexOptions.Compiled);
        // TF 卡格式的文件头只有 "yyyy-MM-dd-HH-mm-ss"，其余用 0x00 填充到 512 字节
        private static readonly Regex TfCardTimeRegex = new Regex(
            @"^(\d{4}-\d{2}-\d{2}-\d{2}-\d{2}-\d{2})",
            RegexOptions.Compiled);

        public CurrentDataset CurrentDataset { get; } = new CurrentDataset(new CurrentDataFileInfo());

        /// <summary>
        /// 原始值到通道值的换算公式（旧格式和 TF 卡格式共用）。
        /// </summary>
        public ChannelFormulaSet ConversionFormula { get; set; } = ChannelFormulaSet.Load();

        public void LoadFile(string filePath)
        {
            var headerText = ReadHeader(filePath);

            if (TryReadLegacyHeader(headerText))
            {
                ReadLegacyData(filePath);
                return;
            }

            if (TryReadTfCardHeader(headerText))
            {
                ReadTfCardData(filePath);
                return;
            }

            throw new InvalidDataException(
                "无法识别的文件格式：文件头既没有 “#Start_Time:” 标记，也没有 “yyyy-MM-dd-HH-mm-ss” 时间标记。");
        }

        private static string ReadHeader(string filePath)
        {
            var headerBuffer = new byte[HeaderSize];
            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var readCount = fileStream.Read(headerBuffer, 0, headerBuffer.Length);
                return Encoding.ASCII.GetString(headerBuffer, 0, readCount);
            }
        }

        private bool TryReadLegacyHeader(string headerText)
        {
            var startTimeMatch = StartTimeRegex.Match(headerText);
            if (!startTimeMatch.Success) return false;

            if (!DateTime.TryParseExact(
                    startTimeMatch.Groups[1].Value,
                    "yyyy-MM-dd_HH:mm:ss:fff",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedTime))
            {
                return false;
            }

            CurrentDataset.Time = parsedTime;
            TryReadSampleRate(headerText);
            return true;
        }

        private bool TryReadTfCardHeader(string headerText)
        {
            var startTimeMatch = TfCardTimeRegex.Match(headerText);
            if (!startTimeMatch.Success) return false;

            if (!DateTime.TryParseExact(
                    startTimeMatch.Groups[1].Value,
                    "yyyy-MM-dd-HH-mm-ss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedTime))
            {
                return false;
            }

            CurrentDataset.Time = parsedTime;
            TryReadSampleRate(headerText);
            return true;
        }

        private void TryReadSampleRate(string headerText)
        {
            var sampleMatch = SampleRegex.Match(headerText);
            if (!sampleMatch.Success) return;
            if (!int.TryParse(sampleMatch.Groups[1].Value, out var sample) || sample <= 0) return;
            CurrentDataset.SampleRate = sample;
        }

        private void ReadLegacyData(string filePath)
        {
            CurrentDataset.ClearSeries();
            var frameBuffer = new byte[LegacyFrameSize * 1000];

            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                fileStream.Seek(HeaderSize, SeekOrigin.Begin);
                ReadFrames(fileStream, frameBuffer, LegacyFrameSize, AddLegacySample);
            }
        }

        /// <summary>
        /// TF 卡格式：512 字节文件头 + 15 字节定长帧。
        /// 帧内 1~4 字节是设备的采样计数（不随文件归零），丢帧时会出现跳号（正常现象），
        /// 减去首帧计数后作为时间轴，使时间轴起点与文件头/文件名一致。
        /// </summary>
        private void ReadTfCardData(string filePath)
        {
            CurrentDataset.ClearSeries();
            var frameBuffer = new byte[TfCardFrameSize * 1024];
            var firstCounter = -1L;
            var lastTime = -1L;

            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                fileStream.Seek(HeaderSize, SeekOrigin.Begin);
                ReadFrames(fileStream, frameBuffer, TfCardFrameSize, (data, offset) =>
                {
                    // 帧头不符说明文件被截断或损坏，已解析部分保留，不再继续
                    if (data[offset] != TfCardFrameHeader) return false;

                    var counter = ((long)data[offset + 1] << 24) | ((long)data[offset + 2] << 16) |
                                  ((long)data[offset + 3] << 8) | data[offset + 4];
                    if (firstCounter < 0) firstCounter = counter;

                    var time = counter - firstCounter;
                    // 计数回绕或损坏时退化为前一点 +1，保证时间轴单调（绘图按时间轴做二分查找）
                    if (time <= lastTime) time = lastTime + 1;
                    lastTime = time;

                    AddTfCardSample(data, offset, time);
                    return true;
                });
            }
        }

        /// <summary>
        /// 按定长帧顺序读取，跨读取块残留的不足一帧的字节留到下一轮，
        /// 避免把尾部残帧当作有效样本（读到的旧缓冲内容是随机极值）。
        /// 回调返回 false 表示后续数据已不可信，停止解析。
        /// </summary>
        private static void ReadFrames(FileStream fileStream, byte[] buffer, int frameSize, Func<byte[], int, bool> addFrame)
        {
            var carry = 0;
            int readCount;
            while ((readCount = fileStream.Read(buffer, carry, buffer.Length - carry)) > 0)
            {
                var available = carry + readCount;
                var offset = 0;
                while (offset + frameSize <= available)
                {
                    if (!addFrame(buffer, offset)) return;
                    offset += frameSize;
                }

                carry = available - offset;
                if (carry > 0)
                {
                    Buffer.BlockCopy(buffer, offset, buffer, 0, carry);
                }
            }
        }

        private bool AddLegacySample(byte[] data, int offset)
        {
            var time = ((long)data[offset] << 24) | ((long)data[offset + 1] << 16) |
                       ((long)data[offset + 2] << 8) | data[offset + 3];
            time += CurrentDataset.Time.Millisecond;
            var formula = ConversionFormula;
            var channel1 = formula.Channel1.Convert(data[offset + 4] * 256 + data[offset + 5]);
            var channel2 = formula.Channel2.Convert(data[offset + 6] * 256 + data[offset + 7]);
            var channel3 = formula.Channel3.Convert(data[offset + 8] * 256 + data[offset + 9]);
            var channel4 = formula.Channel4.Convert(data[offset + 10] * 256 + data[offset + 11]);
            CurrentDataset.AddSample(time, channel1, channel2, channel3, channel4);
            return true;
        }

        private void AddTfCardSample(byte[] data, int offset, long time)
        {
            var formula = ConversionFormula;
            var channel1 = formula.Channel1.Convert(data[offset + 5] * 256 + data[offset + 6]);
            var channel2 = formula.Channel2.Convert(data[offset + 7] * 256 + data[offset + 8]);
            var channel3 = formula.Channel3.Convert(data[offset + 9] * 256 + data[offset + 10]);
            var channel4 = formula.Channel4.Convert(data[offset + 11] * 256 + data[offset + 12]);
            CurrentDataset.AddSample(time, channel1, channel2, channel3, channel4);
        }
    }
}