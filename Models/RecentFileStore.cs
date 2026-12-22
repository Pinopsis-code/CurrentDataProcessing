using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CurrentDataProcessing.Models
{
    public sealed class RecentFileStore
    {
        private const int MaxFileCount = 10;
        private readonly string _filePath;

        public RecentFileStore()
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "CurrentDataProcessing");
            _filePath = Path.Combine(folder, "recent-file.txt");
        }

        public IList<string> Load()
        {
            if (!File.Exists(_filePath)) return new List<string>();
            return File.ReadAllLines(_filePath, Encoding.UTF8)
                .Select(filePath => filePath.Trim())
                .Where(filePath => !string.IsNullOrWhiteSpace(filePath))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(MaxFileCount)
                .ToList();
        }

        public IList<string> Add(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("最近文件路径不能为空。", nameof(filePath));

            var fullPath = Path.GetFullPath(filePath);
            var paths = Load()
                .Where(File.Exists)
                .Where(path => !string.Equals(path, fullPath, StringComparison.OrdinalIgnoreCase))
                .ToList();
            paths.Insert(0, fullPath);
            var recentPaths = paths.Take(MaxFileCount).ToList();
            Save(recentPaths);
            return recentPaths;
        }

        public void Save(IEnumerable<string> filePaths)
        {
            if (filePaths == null) throw new ArgumentNullException(nameof(filePaths));
            var paths = filePaths
                .Where(filePath => !string.IsNullOrWhiteSpace(filePath))
                .Select(Path.GetFullPath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(MaxFileCount)
                .ToList();
            if (paths.Count == 0)
            {
                Clear();
                return;
            }

            var folder = Path.GetDirectoryName(_filePath);
            Directory.CreateDirectory(folder);
            File.WriteAllLines(_filePath, paths, Encoding.UTF8);
        }

        public void Clear()
        {
            if (File.Exists(_filePath))
                File.Delete(_filePath);
        }
    }
}
