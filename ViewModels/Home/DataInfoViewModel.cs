using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CurrentDataProcessing.Commands;
using CurrentDataProcessing.Models;
using CurrentDataProcessing.Views.Home;

namespace CurrentDataProcessing.ViewModels.Home
{
    public class DataInfoViewModel : ViewModelBase
    {
        private const string ConfigureOption = "配置...";
        private readonly FileLoadModel _fileLoader;
        private readonly CorrectionProfileStore _profileStore;
        private readonly RecentFileStore _recentFileStore;
        private readonly ObservableCollection<CorrectionProfile> _correctionProfiles;
        private string _editorSelectedProfileName;
        public string DisplayName => "数据信息";

        private string _statusMessage = "就绪";
        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetField(ref _statusMessage, value);
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (SetField(ref _isLoading, value))
                    OnPropertyChanged(nameof(CanSelectFile));
            }
        }

        public bool CanSelectFile => !IsLoading;

        public ObservableCollection<RecentFileEntry> RecentFiles { get; } =
            new ObservableCollection<RecentFileEntry>();
        public bool HasRecentFile => RecentFiles.Count > 0;

        public DataInfoViewModel(FileLoadModel fileLoader)
        {
            _fileLoader = fileLoader ?? throw new ArgumentNullException(nameof(fileLoader));
            _profileStore = new CorrectionProfileStore();
            _recentFileStore = new RecentFileStore();
            LoadRecentFilePath();
            CorrectionProfileDocument profileDocument;
            try
            {
                profileDocument = _profileStore.Load(
                    CorrectionProfile.FromFileLoadModel("原始数据", _fileLoader));
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "无法读取修正参数配置文件，将使用内置默认配置：" + exception.Message,
                    "配置读取失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                var defaultProfile = CorrectionProfile.FromFileLoadModel("原始数据", _fileLoader);
                profileDocument = new CorrectionProfileDocument
                {
                    Profiles = new List<CorrectionProfile> { defaultProfile },
                    SelectedProfileName = defaultProfile.Name,
                    EditorSelectedProfileName = defaultProfile.Name
                };
            }

            _correctionProfiles = new ObservableCollection<CorrectionProfile>(profileDocument.Profiles);
            BuildCorrectionOptions();
            var selectedProfile = _correctionProfiles.FirstOrDefault(
                                      profile => profile.Name == profileDocument.SelectedProfileName)
                                  ?? _correctionProfiles.First();
            _editorSelectedProfileName = _correctionProfiles.Any(
                                             profile => profile.Name == profileDocument.EditorSelectedProfileName)
                                         ? profileDocument.EditorSelectedProfileName
                                         : selectedProfile.Name;
            _selectedCorrectionOption = selectedProfile.Name;
            ApplyProfileToLoader(selectedProfile);

            SelectFileCommand = new DelegateCommand(SelectFile);
            OpenRecentFileCommand = new DelegateCommand<string>(OpenRecentFile);
            OpenCorrectionProfileManagerCommand = new DelegateCommand(OpenCorrectionProfileManager);
            LoadCurrentParams();
            RefreshFileInfo();
        }

        public ICommand SelectFileCommand { get; }
        public ICommand OpenRecentFileCommand { get; }
        public ICommand OpenCorrectionProfileManagerCommand { get; }

        // ---- 文件基本信息 ----
        private string _fileName;
        public string FileName
        {
            get => _fileName;
            private set => SetField(ref _fileName, value);
        }

        private string _fileDirectory;
        public string FileDirectory
        {
            get => _fileDirectory;
            private set => SetField(ref _fileDirectory, value);
        }

        private long _fileSize;
        public long FileSize
        {
            get => _fileSize;
            private set
            {
                if (SetField(ref _fileSize, value))
                    OnPropertyChanged(nameof(FileSizeText));
            }
        }

        public string FileSizeText
        {
            get
            {
                if (FileSize < 1024)
                    return $"{FileSize} B";
                if (FileSize < 1024 * 1024)
                    return $"{FileSize / 1024.0:F2} KB";
                if (FileSize < 1024 * 1024 * 1024)
                    return $"{FileSize / (1024.0 * 1024.0):F2} MB";
                return $"{FileSize / (1024.0 * 1024.0 * 1024.0):F2} GB";
            }
        }

        private int _sampleRate;
        public int SampleRate
        {
            get => _sampleRate;
            private set => SetField(ref _sampleRate, value);
        }

        private int _fileRecordDuration;
        public int FileRecordDuration
        {
            get => _fileRecordDuration;
            private set => SetField(ref _fileRecordDuration, value);
        }

        private int _fileDataLength;
        public int FileDataLength
        {
            get => _fileDataLength;
            private set => SetField(ref _fileDataLength, value);
        }

        // ---- 文件记录时间 ----
        private DateTime _fileRecordTime;
        public DateTime FileRecordTime
        {
            get => _fileRecordTime;
            private set => SetField(ref _fileRecordTime, value);
        }

        private DateTime _fileRecordEndTime;
        public DateTime FileRecordEndTime
        {
            get => _fileRecordEndTime;
            private set => SetField(ref _fileRecordEndTime, value);
        }

        // ========== 数据修正参数（Double） ==========

        private double _channel1Multiplier;
        public double Channel1Multiplier
        {
            get => _channel1Multiplier;
            set => SetField(ref _channel1Multiplier, value);
        }

        private double _channel1Offset;
        public double Channel1Offset
        {
            get => _channel1Offset;
            set => SetField(ref _channel1Offset, value);
        }

        private double _channel2Multiplier;
        public double Channel2Multiplier
        {
            get => _channel2Multiplier;
            set => SetField(ref _channel2Multiplier, value);
        }

        private double _channel2Offset;
        public double Channel2Offset
        {
            get => _channel2Offset;
            set => SetField(ref _channel2Offset, value);
        }

        private double _channel3Multiplier;
        public double Channel3Multiplier
        {
            get => _channel3Multiplier;
            set => SetField(ref _channel3Multiplier, value);
        }

        private double _channel3Offset;
        public double Channel3Offset
        {
            get => _channel3Offset;
            set => SetField(ref _channel3Offset, value);
        }

        private double _channel4Multiplier;
        public double Channel4Multiplier
        {
            get => _channel4Multiplier;
            set => SetField(ref _channel4Multiplier, value);
        }

        private double _channel4Offset;
        public double Channel4Offset
        {
            get => _channel4Offset;
            set => SetField(ref _channel4Offset, value);
        }

        public ObservableCollection<string> CorrectionOptions { get; } = new ObservableCollection<string>();

        private string _selectedCorrectionOption;
        public string SelectedCorrectionOption
        {
            get => _selectedCorrectionOption;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || value == _selectedCorrectionOption) return;
                var profile = _correctionProfiles.FirstOrDefault(item => item.Name == value);
                if (profile == null) return;

                var previousOption = _selectedCorrectionOption;
                _selectedCorrectionOption = value;
                OnPropertyChanged();
                try
                {
                    _profileStore.Save(_correctionProfiles, value, _editorSelectedProfileName);
                }
                catch (Exception exception)
                {
                    _selectedCorrectionOption = previousOption;
                    OnPropertyChanged();
                    MessageBox.Show(
                        "无法保存当前选中的修正参数配置：" + exception.Message,
                        "配置保存失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                ApplyProfile(profile);
            }
        }

        public void RefreshSelectedCorrectionOption()
        {
            var profile = _correctionProfiles.FirstOrDefault(
                              item => item.Name == _selectedCorrectionOption)
                          ?? _correctionProfiles.FirstOrDefault();
            if (profile == null)
                throw new InvalidOperationException("没有可用的修正参数配置。");

            _selectedCorrectionOption = profile.Name;
            OnPropertyChanged(nameof(SelectedCorrectionOption));
        }

        /// <summary>
        /// 从 FileLoader 读取当前修正参数到 ViewModel。
        /// </summary>
        private void LoadCurrentParams()
        {
            var loader = _fileLoader;
            Channel1Multiplier = loader.Channel1Multiplier;
            Channel1Offset = loader.Channel1Offset;
            Channel2Multiplier = loader.Channel2Multiplier;
            Channel2Offset = loader.Channel2Offset;
            Channel3Multiplier = loader.Channel3Multiplier;
            Channel3Offset = loader.Channel3Offset;
            Channel4Multiplier = loader.Channel4Multiplier;
            Channel4Offset = loader.Channel4Offset;
        }

        private async void SelectFile()
        {
            await TrySelectFileAsync();
        }

        private async void OpenRecentFile(string filePath)
        {
            if (IsLoading || string.IsNullOrWhiteSpace(filePath)) return;
            if (!File.Exists(filePath))
            {
                RemoveRecentFile(filePath);
                MessageBox.Show(
                    "最近打开的文件已不存在：" + filePath,
                    "文件不存在",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            await LoadFileAsync(filePath);
        }

        public async Task<bool> TrySelectFileAsync()
        {
            if (IsLoading) return false;

            var filePath = SelectFilePath();
            if (string.IsNullOrEmpty(filePath)) return false;
            return await LoadFileAsync(filePath);
        }

        public string SelectFilePath()
        {
            return IsLoading ? null : _fileLoader.SelectFilePath();
        }

        public async Task<bool> LoadFileAsync(string filePath)
        {
            if (IsLoading || string.IsNullOrWhiteSpace(filePath)) return false;
            return await LoadSelectedFileAsync(filePath);
        }

        private void ApplyProfileToLoader(CorrectionProfile profile)
        {
            _fileLoader.Channel1Multiplier = profile.Channel1Multiplier;
            _fileLoader.Channel1Offset = profile.Channel1Offset;
            _fileLoader.Channel2Multiplier = profile.Channel2Multiplier;
            _fileLoader.Channel2Offset = profile.Channel2Offset;
            _fileLoader.Channel3Multiplier = profile.Channel3Multiplier;
            _fileLoader.Channel3Offset = profile.Channel3Offset;
            _fileLoader.Channel4Multiplier = profile.Channel4Multiplier;
            _fileLoader.Channel4Offset = profile.Channel4Offset;
            LoadCurrentParams();
        }

        private async void ApplyProfile(CorrectionProfile profile)
        {
            ApplyProfileToLoader(profile);
            await ReloadCurrentFileAsync();
        }

        private void OpenCorrectionProfileManager()
        {
            var managerViewModel = new CorrectionProfileManagerViewModel(
                _correctionProfiles,
                _editorSelectedProfileName ?? _selectedCorrectionOption,
                SaveManagedProfiles);
            var window = new CorrectionProfilesWindow { DataContext = managerViewModel };
            var windows = Application.Current?.Windows.Cast<Window>().ToArray();
            var owner = windows?.FirstOrDefault(candidate => candidate.IsActive)
                        ?? windows?.FirstOrDefault(candidate => candidate.IsVisible);
            if (owner != null)
                window.Owner = owner;
            window.ShowDialog();
        }

        private void SaveManagedProfiles(IList<CorrectionProfile> profiles, string editorSelectedName)
        {
            if (profiles == null || profiles.Count == 0)
                throw new InvalidDataException("至少需要保留一个修正参数配置。");
            if (profiles.Any(profile => !HasFiniteParameters(profile)))
                throw new InvalidDataException("修正参数必须为有效的有限数值。");

            var activeProfile = profiles.FirstOrDefault(profile => profile.Name == _selectedCorrectionOption)
                                ?? profiles.FirstOrDefault(profile => profile.Name == editorSelectedName)
                                ?? profiles[0];
            _profileStore.Save(profiles, activeProfile.Name, editorSelectedName);

            _correctionProfiles.Clear();
            foreach (var profile in profiles)
                _correctionProfiles.Add(profile.Clone());
            _editorSelectedProfileName = editorSelectedName;
            BuildCorrectionOptions();
            _selectedCorrectionOption = activeProfile.Name;
            OnPropertyChanged(nameof(SelectedCorrectionOption));
            ApplyProfile(activeProfile);
        }

        private static bool HasFiniteParameters(CorrectionProfile profile)
        {
            return profile != null &&
                   IsFinite(profile.Channel1Multiplier) && IsFinite(profile.Channel1Offset) &&
                   IsFinite(profile.Channel2Multiplier) && IsFinite(profile.Channel2Offset) &&
                   IsFinite(profile.Channel3Multiplier) && IsFinite(profile.Channel3Offset) &&
                   IsFinite(profile.Channel4Multiplier) && IsFinite(profile.Channel4Offset);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private void BuildCorrectionOptions()
        {
            CorrectionOptions.Clear();
            foreach (var profile in _correctionProfiles)
                CorrectionOptions.Add(profile.Name);
            CorrectionOptions.Add(ConfigureOption);
        }

        private async Task<bool> ReloadCurrentFileAsync()
        {
            var filePath = _fileLoader.LastFilePath;
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return false;

            return await LoadSelectedFileAsync(filePath);
        }

        private async Task<bool> LoadSelectedFileAsync(string filePath)
        {
            IsLoading = true;
            StatusMessage = "数据读取中...";
            try
            {
                await _fileLoader.LoadFileAsync(filePath);
                RememberRecentFile(filePath);
                Refresh();
                StatusMessage = "数据读取完毕";
                return true;
            }
            catch (IOException exception)
            {
                ShowLoadError(exception);
                return false;
            }
            catch (UnauthorizedAccessException exception)
            {
                ShowLoadError(exception);
                return false;
            }
            finally
            {
                IsLoading = false;
                if (StatusMessage == "数据读取中...")
                    StatusMessage = "数据读取失败";
            }
        }

        private static void ShowLoadError(Exception exception)
        {
            MessageBox.Show(
                "无法读取文件：" + exception.Message,
                "文件读取失败",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        private void LoadRecentFilePath()
        {
            try
            {
                var storedPaths = _recentFileStore.Load();
                var availablePaths = storedPaths
                    .Where(File.Exists)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(10)
                    .ToList();
                SetRecentFiles(availablePaths);
                if (!storedPaths.SequenceEqual(availablePaths, StringComparer.OrdinalIgnoreCase))
                    _recentFileStore.Save(availablePaths);
            }
            catch (IOException exception)
            {
                ShowRecentFileStoreError(exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                ShowRecentFileStoreError(exception);
            }
        }

        private void RememberRecentFile(string filePath)
        {
            var fullPath = Path.GetFullPath(filePath);
            try
            {
                SetRecentFiles(_recentFileStore.Add(fullPath));
            }
            catch (IOException exception)
            {
                AddRecentFileInMemory(fullPath);
                ShowRecentFileStoreError(exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                AddRecentFileInMemory(fullPath);
                ShowRecentFileStoreError(exception);
            }
        }

        private void RemoveRecentFile(string filePath)
        {
            var paths = RecentFiles
                .Where(recentFile => !string.Equals(
                    recentFile.FullPath, filePath, StringComparison.OrdinalIgnoreCase))
                .Select(recentFile => recentFile.FullPath)
                .ToList();
            SetRecentFiles(paths);
            try
            {
                _recentFileStore.Save(paths);
            }
            catch (IOException exception)
            {
                ShowRecentFileStoreError(exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                ShowRecentFileStoreError(exception);
            }
        }

        private void AddRecentFileInMemory(string filePath)
        {
            var paths = RecentFiles
                .Where(recentFile => !string.Equals(
                    recentFile.FullPath, filePath, StringComparison.OrdinalIgnoreCase))
                .Select(recentFile => recentFile.FullPath)
                .ToList();
            paths.Insert(0, filePath);
            SetRecentFiles(paths.Take(10));
        }

        private void SetRecentFiles(IEnumerable<string> paths)
        {
            RecentFiles.Clear();
            foreach (var path in paths)
                RecentFiles.Add(new RecentFileEntry(path));
            OnPropertyChanged(nameof(HasRecentFile));
        }

        private static void ShowRecentFileStoreError(Exception exception)
        {
            MessageBox.Show(
                "无法保存或读取最近打开的文件记录：" + exception.Message,
                "最近文件记录错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        /// <summary>
        /// 刷新文件信息和修正参数绑定。
        /// </summary>
        private void Refresh()
        {
            LoadCurrentParams();
            RefreshFileInfo();
        }

        private void RefreshFileInfo()
        {
            var dataset = _fileLoader.CurrentDataset;
            SampleRate = dataset.SampleRate;
            FileDataLength = dataset.SampleCount;
            FileRecordDuration = SampleRate > 0 ? FileDataLength / SampleRate : 0;
            FileRecordTime = dataset.Time;
            FileRecordEndTime = FileRecordTime.AddSeconds(FileRecordDuration);

            var filePath = _fileLoader.LastFilePath;
            if (string.IsNullOrEmpty(filePath))
            {
                FileName = null;
                FileDirectory = null;
                FileSize = 0;
                return;
            }

            var fileInfo = new System.IO.FileInfo(filePath);
            FileName = fileInfo.Name;
            FileDirectory = fileInfo.DirectoryName;
            FileSize = fileInfo.Length;
        }
    }
}
