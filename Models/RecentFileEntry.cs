using System;
using System.IO;

namespace CurrentDataProcessing.Models
{
    public sealed class RecentFileEntry
    {
        public RecentFileEntry(string fullPath)
        {
            FullPath = fullPath ?? throw new ArgumentNullException(nameof(fullPath));
        }

        public string FileName => Path.GetFileName(FullPath);
        public string FullPath { get; }
    }
}
