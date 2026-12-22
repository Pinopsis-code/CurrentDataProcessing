using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CurrentDataProcessing.Commands;
using CurrentDataProcessing.Models;

namespace CurrentDataProcessing.ViewModels.Home
{
    public sealed class CorrectionProfileManagerViewModel : ViewModelBase
    {
        private const string ConfigureOption = "配置...";
        private readonly Action<IList<CorrectionProfile>, string> _saveProfiles;
        private List<CorrectionProfile> _savedProfiles;
        private string _savedSelectedName;
        private CorrectionProfile _selectedProfile;
        private string _editingOriginalName;
        private readonly DispatcherTimer _savedMessageTimer;
        private bool _isSavedMessageVisible;

        public CorrectionProfileManagerViewModel(
            IEnumerable<CorrectionProfile> profiles,
            string selectedProfileName,
            Action<IList<CorrectionProfile>, string> saveProfiles)
        {
            if (profiles == null) throw new ArgumentNullException(nameof(profiles));
            _saveProfiles = saveProfiles ?? throw new ArgumentNullException(nameof(saveProfiles));
            Profiles = new ObservableCollection<CorrectionProfile>(profiles.Select(profile => profile.Clone()));
            SelectedProfile = Profiles.FirstOrDefault(profile => profile.Name == selectedProfileName)
                              ?? Profiles.FirstOrDefault();
            AddProfileCommand = new DelegateCommand(AddProfile);
            DeleteProfileCommand = new DelegateCommand(DeleteProfile);
            RenameProfileCommand = new DelegateCommand(BeginRename);
            CommitRenameCommand = new DelegateCommand(CommitRename);
            SaveCommand = new DelegateCommand(Save);
            UndoCommand = new DelegateCommand(Undo);
            SaveSnapshot();
            _savedMessageTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _savedMessageTimer.Tick += (sender, args) =>
            {
                _savedMessageTimer.Stop();
                IsSavedMessageVisible = false;
            };
        }

        public ObservableCollection<CorrectionProfile> Profiles { get; }

        public CorrectionProfile SelectedProfile
        {
            get => _selectedProfile;
            set
            {
                if (_selectedProfile != null && _selectedProfile.IsNameEditable)
                    CommitRename();
                if (!SetField(ref _selectedProfile, value)) return;
                OnPropertyChanged(nameof(CanDeleteProfile));
            }
        }

        public bool CanDeleteProfile => Profiles.Count > 1;

        public bool IsSavedMessageVisible
        {
            get => _isSavedMessageVisible;
            private set => SetField(ref _isSavedMessageVisible, value);
        }

        public ICommand AddProfileCommand { get; }
        public ICommand DeleteProfileCommand { get; }
        public ICommand RenameProfileCommand { get; }
        public ICommand CommitRenameCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand UndoCommand { get; }

        private void AddProfile()
        {
            var source = SelectedProfile ?? Profiles.FirstOrDefault();
            if (source == null) return;

            var profile = source.Clone();
            profile.Name = CreateUniqueName("新配置");
            var index = SelectedProfile == null ? Profiles.Count : Profiles.IndexOf(SelectedProfile) + 1;
            Profiles.Insert(index, profile);
            SelectedProfile = profile;
            OnPropertyChanged(nameof(CanDeleteProfile));
            BeginRename();
        }

        private void DeleteProfile()
        {
            if (Profiles.Count <= 1 || SelectedProfile == null) return;
            var index = Profiles.IndexOf(SelectedProfile);
            Profiles.Remove(SelectedProfile);
            SelectedProfile = Profiles[Math.Min(index, Profiles.Count - 1)];
            OnPropertyChanged(nameof(CanDeleteProfile));
        }

        private void BeginRename()
        {
            if (SelectedProfile == null) return;
            _editingOriginalName = SelectedProfile.Name;
            SelectedProfile.IsNameEditable = true;
        }

        private void CommitRename()
        {
            TryCommitRename();
        }

        private bool TryCommitRename()
        {
            if (SelectedProfile == null || !SelectedProfile.IsNameEditable) return true;

            var name = (SelectedProfile.Name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name) ||
                string.Equals(name, ConfigureOption, StringComparison.OrdinalIgnoreCase) ||
                Profiles.Any(profile => profile != SelectedProfile &&
                                        string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                SelectedProfile.Name = _editingOriginalName;
                MessageBox.Show(
                    "配置名称不能为空、不能重复，且不能使用“配置...”作为名称。",
                    "配置名称无效",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                SelectedProfile.IsNameEditable = false;
                return false;
            }

            SelectedProfile.Name = name;
            SelectedProfile.IsNameEditable = false;
            return true;
        }

        private void Save()
        {
            if (!TryCommitRename()) return;
            if (Profiles.Any(profile => string.IsNullOrWhiteSpace(profile.Name)) ||
                Profiles.Any(profile => string.Equals(profile.Name, ConfigureOption, StringComparison.OrdinalIgnoreCase)) ||
                Profiles.Select(profile => profile.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Profiles.Count)
            {
                MessageBox.Show(
                    "配置名称不能为空、不能重复，且不能使用“配置...”作为名称。",
                    "配置名称无效",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                _saveProfiles(Profiles.ToList(), SelectedProfile?.Name);
                SaveSnapshot();
                IsSavedMessageVisible = true;
                _savedMessageTimer.Stop();
                _savedMessageTimer.Start();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "无法保存修正参数配置：" + exception.Message,
                    "保存失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Undo()
        {
            if (SelectedProfile != null)
                SelectedProfile.IsNameEditable = false;
            _selectedProfile = null;
            Profiles.Clear();
            foreach (var profile in _savedProfiles)
                Profiles.Add(profile.Clone());
            SelectedProfile = Profiles.FirstOrDefault(profile => profile.Name == _savedSelectedName)
                              ?? Profiles.FirstOrDefault();
            OnPropertyChanged(nameof(CanDeleteProfile));
        }

        private void SaveSnapshot()
        {
            _savedProfiles = Profiles.Select(profile => profile.Clone()).ToList();
            _savedSelectedName = SelectedProfile?.Name;
        }

        private string CreateUniqueName(string baseName)
        {
            var name = baseName;
            var suffix = 2;
            while (Profiles.Any(profile => string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase)))
                name = baseName + suffix++;
            return name;
        }
    }
}
