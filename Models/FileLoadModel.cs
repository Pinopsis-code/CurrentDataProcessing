using CurrentDataProcessing.Utils;
using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;

namespace CurrentDataProcessing.Models
{
    public class FileLoadModel
    {
        // 文件格式匹配
        private static readonly Regex StartTimeRegex = new Regex(
            "#Start_Time:(\\d{4}-\\d{2}-\\d{2}_\\d{2}:\\d{2}:\\d{2}:\\d{3})",
            RegexOptions.Compiled);
        private static readonly Regex SampleRegex = new Regex(
            "#Sample:(\\d+)Hz",
            RegexOptions.Compiled);

        public CurrentDataset CurrentDataset { get; } = new CurrentDataset(new CurrentDataFileInfo());

        /// <summary>
        /// 最近一次成功加载的文件完整路径。
        /// </summary>
        public string LastFilePath { get; private set; }

        private string _dataFolderPath;

        // ---- 数据修正参数（Double 类型，可外部读写） ----

        /// <summary>通道1 乘数</summary>
        public double Channel1Multiplier { get; set; } = 1.0;

        /// <summary>通道1 偏移</summary>
        public double Channel1Offset { get; set; } = 0.0;

        /// <summary>通道2 乘数</summary>
        public double Channel2Multiplier { get; set; } = 1.0;

        /// <summary>通道2 偏移</summary>
        public double Channel2Offset { get; set; } = 0.0;

        /// <summary>通道3 乘数</summary>
        public double Channel3Multiplier { get; set; } = 1.0;

        /// <summary>通道3 偏移</summary>
        public double Channel3Offset { get; set; } = 0.0;

        /// <summary>通道4 乘数</summary>
        public double Channel4Multiplier { get; set; } = 1.0;

        /// <summary>通道4 偏移</summary>
        public double Channel4Offset { get; set; } = 0.0;

        public FileLoadModel()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _dataFolderPath = NormalUtils.EnsureFolder(Path.Combine(baseDir, "data"));
        }

        /// <summary>
        /// 弹出文件选择对话框并返回所选路径。
        /// </summary>
        public string SelectFilePath()
        {
            var dialog = new OpenFileDialog
            {
                Title = "选择文件",
                InitialDirectory = _dataFolderPath,
                Filter = "txt file (*.txt)|*.txt|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true) return null;
            _dataFolderPath = Path.GetDirectoryName(dialog.FileName);
            return dialog.FileName;
        }

        public async Task LoadFileAsync(string filePath)
        {
            var channel1Multiplier = Channel1Multiplier;
            var channel1Offset = Channel1Offset;
            var channel2Multiplier = Channel2Multiplier;
            var channel2Offset = Channel2Offset;
            var channel3Multiplier = Channel3Multiplier;
            var channel3Offset = Channel3Offset;
            var channel4Multiplier = Channel4Multiplier;
            var channel4Offset = Channel4Offset;

            var loadedDataset = await Task.Run(() => ReadFile(
                filePath,
                channel1Multiplier,
                channel1Offset,
                channel2Multiplier,
                channel2Offset,
                channel3Multiplier,
                channel3Offset,
                channel4Multiplier,
                channel4Offset));

            CurrentDataset.ReplaceData(loadedDataset);
            LastFilePath = filePath;
            await CurrentDataset.NotifyDataChangedAsync(Application.Current.Dispatcher);
        }

        private static CurrentDataset ReadFile(
            string filePath,
            double channel1Multiplier,
            double channel1Offset,
            double channel2Multiplier,
            double channel2Offset,
            double channel3Multiplier,
            double channel3Offset,
            double channel4Multiplier,
            double channel4Offset)
        {
            var fileLength = new FileInfo(filePath).Length;
            if (fileLength < 512 || (fileLength - 512) % 21 != 0)
                throw new InvalidDataException("文件格式无效或数据不完整。");

            var sampleCount = (fileLength - 512) / 21;
            if (sampleCount > int.MaxValue)
                throw new InvalidDataException("文件包含的数据点过多，无法加载。");

            var dataset = new CurrentDataset(new CurrentDataFileInfo(), (int)sampleCount);
            TryReadHeaderInfo(filePath, dataset);
            TryReadData(
                filePath,
                dataset,
                channel1Multiplier,
                channel1Offset,
                channel2Multiplier,
                channel2Offset,
                channel3Multiplier,
                channel3Offset,
                channel4Multiplier,
                channel4Offset);
            return dataset;
        }

        private static void TryReadHeaderInfo(string filePath, CurrentDataset dataset)
        {
            var headerBuffer = new byte[512];

            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var readCount = fileStream.Read(headerBuffer, 0, headerBuffer.Length);
                var headerText = Encoding.ASCII.GetString(headerBuffer, 0, readCount);

                var startTimeMatch = StartTimeRegex.Match(headerText);
                if (startTimeMatch.Success)
                {
                    var parsed = DateTime.TryParseExact(
                        startTimeMatch.Groups[1].Value,
                        "yyyy-MM-dd_HH:mm:ss:fff",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var parsedTime);

                    if (parsed)
                    {
                        dataset.Time = parsedTime;
                    }
                }

                var sampleMatch = SampleRegex.Match(headerText);
                if (!sampleMatch.Success) return;
                {
                    var parsed = int.TryParse(sampleMatch.Groups[1].Value, out var sample);
                    if (parsed)
                    {
                        dataset.SampleRate = sample;
                    }
                }
            }
        }

        private static void TryReadData(
            string filePath,
            CurrentDataset dataset,
            double channel1Multiplier,
            double channel1Offset,
            double channel2Multiplier,
            double channel2Offset,
            double channel3Multiplier,
            double channel3Offset,
            double channel4Multiplier,
            double channel4Offset)
        {
            var headerBuffer = new byte[21000];
            const int sampleSize = 21;
            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (fileStream.Length < 512 || (fileStream.Length - 512) % sampleSize != 0)
                    throw new InvalidDataException("文件格式无效或数据不完整。");

                fileStream.Seek(512, SeekOrigin.Begin);
                var bufferedBytes = 0;
                while (true)
                {
                    var readCount = fileStream.Read(
                        headerBuffer,
                        bufferedBytes,
                        headerBuffer.Length - bufferedBytes);
                    if (readCount == 0) break;

                    var availableBytes = bufferedBytes + readCount;
                    var completeBytes = availableBytes - availableBytes % sampleSize;
                    for (var i = 0; i < completeBytes; i += sampleSize)
                    {
                        long time = headerBuffer[i] * 256 * 256 * 256 + headerBuffer[i + 1] * 256 * 256 +
                                    headerBuffer[i + 2] * 256 + headerBuffer[i + 3] +
                                    dataset.Time.Millisecond;
                        int raw1 = headerBuffer[i + 4] * 256 + headerBuffer[i + 5];
                        int raw2 = headerBuffer[i + 6] * 256 + headerBuffer[i + 7];
                        int raw3 = headerBuffer[i + 8] * 256 + headerBuffer[i + 9];
                        int raw4 = headerBuffer[i + 10] * 256 + headerBuffer[i + 11];
                        float channel1 = (float)(raw1 * channel1Multiplier + channel1Offset);
                        float channel2 = (float)(raw2 * channel2Multiplier + channel2Offset);
                        float channel3 = (float)(raw3 * channel3Multiplier + channel3Offset);
                        float channel4 = (float)(raw4 * channel4Multiplier + channel4Offset);
                        dataset.AddSample(time, channel1, channel2, channel3, channel4);
                    }

                    bufferedBytes = availableBytes - completeBytes;
                    if (bufferedBytes > 0)
                        Array.Copy(headerBuffer, completeBytes, headerBuffer, 0, bufferedBytes);
                }
            }
        }
    }
}