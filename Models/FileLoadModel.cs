using CurrentDataProcessing.Utils;
using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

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

        /// <summary>通道1 乘数（默认 1.112）</summary>
        public double Channel1Multiplier { get; set; } = 1.112;

        /// <summary>通道1 偏移（默认 -2271）</summary>
        public double Channel1Offset { get; set; } = -2271.0;

        /// <summary>通道2 乘数（默认 2.91545）</summary>
        public double Channel2Multiplier { get; set; } = 2.91545;

        /// <summary>通道2 偏移（默认 -5975）</summary>
        public double Channel2Offset { get; set; } = -5975.0;

        /// <summary>通道3 乘数（默认 0.17436）</summary>
        public double Channel3Multiplier { get; set; } = 0.17436;

        /// <summary>通道3 偏移（默认 -359.7）</summary>
        public double Channel3Offset { get; set; } = -359.7;

        /// <summary>通道4 乘数（默认 3.0/1023.0）</summary>
        public double Channel4Multiplier { get; set; } = 3.0 / 1023.0;

        /// <summary>通道4 偏移（默认 0）</summary>
        public double Channel4Offset { get; set; } = 0.0;

        public FileLoadModel()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _dataFolderPath = NormalUtils.EnsureFolder(Path.Combine(baseDir, "data"));
        }

        /// <summary>
        /// 弹出文件选择对话框并加载数据，返回是否成功。
        /// </summary>
        public bool SelectFile()
        {
            var dialog = new OpenFileDialog
            {
                Title = "选择文件",
                InitialDirectory = _dataFolderPath,
                Filter = "txt file (*.txt)|*.txt|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true) return false;
            _dataFolderPath = Path.GetDirectoryName(dialog.FileName);
            LastFilePath = dialog.FileName;
            LoadFile(dialog.FileName);
            return true;
        }

        public void LoadFile(string filePath)
        {
            TryReadHeaderInfo(filePath);
            TryReadData(filePath);
        }

        /// <summary>
        /// 使用当前修正参数重新加载最近一次的文件。如果没有已加载的文件则不做任何事。
        /// </summary>
        public bool ReloadFile()
        {
            if (string.IsNullOrEmpty(LastFilePath) || !File.Exists(LastFilePath))
                return false;
            LoadFile(LastFilePath);
            return true;
        }

        private void TryReadHeaderInfo(string filePath)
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
                        CurrentDataset.Time = parsedTime;
                    }
                }

                var sampleMatch = SampleRegex.Match(headerText);
                if (!sampleMatch.Success) return;
                {
                    var parsed = int.TryParse(sampleMatch.Groups[1].Value, out var sample);
                    if (parsed)
                    {
                        CurrentDataset.SampleRate = sample;
                    }
                }
            }
        }

        private void TryReadData(string filePath)
        {
            var headerBuffer = new byte[21000];
            var dataSampleBuffer = new byte[21];
            CurrentDataset.ClearSeries();
            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                fileStream.Seek(512, SeekOrigin.Begin);
                while (fileStream.Position < fileStream.Length)
                {
                    var readCount = fileStream.Read(headerBuffer, 0, headerBuffer.Length);
                    if (readCount == 0) return;
                    for (var i = 0; i < readCount; i += 21)
                    {
                        Array.ConstrainedCopy(headerBuffer, i, dataSampleBuffer, 0, dataSampleBuffer.Length);
                        long time = dataSampleBuffer[0] * 256 * 256 * 256 + dataSampleBuffer[1] * 256 * 256 +
                                    dataSampleBuffer[2] * 256 + dataSampleBuffer[3] + 
                                    CurrentDataset.Time.Millisecond;
                        int raw1 = dataSampleBuffer[4] * 256 + dataSampleBuffer[5];
                        int raw2 = dataSampleBuffer[6] * 256 + dataSampleBuffer[7];
                        int raw3 = dataSampleBuffer[8] * 256 + dataSampleBuffer[9];
                        int raw4 = dataSampleBuffer[10] * 256 + dataSampleBuffer[11];
                        float channel1 = (float)(raw1 * Channel1Multiplier + Channel1Offset);
                        float channel2 = (float)(raw2 * Channel2Multiplier + Channel2Offset);
                        float channel3 = (float)(raw3 * Channel3Multiplier + Channel3Offset);
                        float channel4 = (float)(raw4 * Channel4Multiplier + Channel4Offset);
                        CurrentDataset.AddSample(time,channel1,channel2,channel3,channel4);
                        
                    }
                }
            }
        }
    }
}