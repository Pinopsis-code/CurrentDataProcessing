namespace CurrentDataProcessing.ViewModels.Home
{
    public class VoltageChannelViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "电压通道";

        public VoltageChannelViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
