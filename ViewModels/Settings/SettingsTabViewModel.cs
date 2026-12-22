using System.Collections.ObjectModel;

namespace CurrentDataProcessing.ViewModels.Settings
{
    public class SettingsTabViewModel : ViewModelBase
    {
        public SettingsTabViewModel()
        {
            SubItems = new ObservableCollection<object>
            {
                new DataSettingsViewModel(),
                new AppSettingsViewModel(),
            };
            SelectedSubItem = SubItems[0];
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
