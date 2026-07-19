using System.Collections.ObjectModel;

namespace CurrentDataProcessing.ViewModels.Home
{
    public class HomeTabViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;

        public HomeTabViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
            DataInfo = new DataInfoViewModel(root);
            SubItems = new ObservableCollection<object>
            {
                DataInfo,
                new CurrentChannel1ViewModel(root),
                new CurrentChannel2ViewModel(root),
                new VoltageChannelViewModel(root),
                new ControlSignalViewModel(root),
            };
        }

        public DataInfoViewModel DataInfo { get; }

        public ObservableCollection<object> SubItems { get; }

        private object _selectedSubItem;
        public object SelectedSubItem
        {
            get => _selectedSubItem;
            set => SetField(ref _selectedSubItem, value);
        }
    }
}
