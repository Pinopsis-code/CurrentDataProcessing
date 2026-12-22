using System.Collections.ObjectModel;
using CurrentDataProcessing.Models;

namespace CurrentDataProcessing.ViewModels.Home
{
    public class HomeTabViewModel : ViewModelBase
    {
        public HomeTabViewModel(FileLoadModel fileLoader)
        {
            DataInfo = new DataInfoViewModel(fileLoader);
            SubItems = new ObservableCollection<object>
            {
                DataInfo,
                new CurrentChannel1ViewModel(fileLoader.CurrentDataset),
                new CurrentChannel2ViewModel(fileLoader.CurrentDataset),
                new VoltageChannelViewModel(fileLoader.CurrentDataset),
                new ControlSignalViewModel(fileLoader.CurrentDataset),
            };
            SelectedSubItem = DataInfo;
        }

        public DataInfoViewModel DataInfo { get; }

        public ObservableCollection<object> SubItems { get; }

        private object _selectedSubItem;
        public object SelectedSubItem
        {
            get => _selectedSubItem;
            set
            {
                if (!SetField(ref _selectedSubItem, value)) return;
                if (value is SignalChannelViewModel signalChannel)
                    signalChannel.RefreshDataset();
            }
        }
    }
}
