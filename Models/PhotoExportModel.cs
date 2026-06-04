using CurrentDataProcessing.Utils;
using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Wpf;
using System;
using System.IO;
using SvgExporter = OxyPlot.SvgExporter;

namespace CurrentDataProcessing.Models
{
    public sealed class PhotoExportModel
    {
        private string _photoFolderPath;

        public PhotoExportModel()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _photoFolderPath = NormalUtils.EnsureFolder(Path.Combine(baseDir, "photo"));
        }

        /// <summary>
        /// 弹出保存对话框并导出 PlotModel 为 PNG 或 SVG。
        /// </summary>
        /// <param name="plotModel">要导出的 OxyPlot 模型</param>
        /// <param name="width">导出宽度</param>
        /// <param name="height">导出高度</param>
        /// <param name="format">"PNG" 或 "SVG"</param>
        public void Export(PlotModel plotModel, double width, double height, string format)
        {
            if (plotModel == null) return;

            var isPng = string.Equals(format, "PNG", StringComparison.OrdinalIgnoreCase);
            var filter = isPng ? "PNG (*.png)|*.png" : "SVG (*.svg)|*.svg";
            var defaultExt = isPng ? ".png" : ".svg";

            var dialog = new SaveFileDialog
            {
                Title = "导出图片",
                InitialDirectory = _photoFolderPath,
                Filter = filter,
                DefaultExt = defaultExt,
                FileName = $"Plot_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() != true) return;
            _photoFolderPath = Path.GetDirectoryName(dialog.FileName);

            if (isPng)
            {
                var exporter = new PngExporter
                {
                    Width = (int)width,
                    Height = (int)height
                };
                exporter.ExportToFile(plotModel, dialog.FileName);
            }
            else
            {
                using (var stream = File.Create(dialog.FileName))
                {
                    var exporter = new SvgExporter
                    {
                        Width = width,
                        Height = height
                    };
                    exporter.Export(plotModel, stream);
                }
            }
        }
    }
}
