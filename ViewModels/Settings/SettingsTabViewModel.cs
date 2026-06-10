using System.Collections.ObjectModel;

namespace CurrentDataProcessing.ViewModels.Settings
{
    public class SettingsTabViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;

        public SettingsTabViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
            SubItems = new ObservableCollection<object>
            {
                new DataSettingsViewModel(root),
                new AppSettingsViewModel(root),
            };
        }

        public ObservableCollection<object> SubItems { get; }

        private object _selectedSubItem;
        public object SelectedSubItem
        {
            get => _selectedSubItem;
            set => SetField(ref _selectedSubItem, value);
        }
    }
}
