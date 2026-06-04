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

        private string _dataFolderPath;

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
            LoadFile(dialog.FileName);
            return true;
        }

        public void LoadFile(string filePath)
        {
            TryReadHeaderInfo(filePath);
            TryReadData(filePath);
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
                        float channel1 = (float)((dataSampleBuffer[4] * 256 + dataSampleBuffer[5]) * 1.112 - 2271);
                        float channel2 = (float)((dataSampleBuffer[6] * 256 + dataSampleBuffer[7]) * 2.91545 - 5975);
                        float channel3 = (float)((dataSampleBuffer[8] * 256 + dataSampleBuffer[9]) * 0.17436 - 359.7);
                        float channel4 = (float)(dataSampleBuffer[10] * 256 + dataSampleBuffer[11]) * 3 / 1023;
                        CurrentDataset.AddSample(time,channel1,channel2,channel3,channel4);
                        
                    }
                }
            }
        }
    }
}