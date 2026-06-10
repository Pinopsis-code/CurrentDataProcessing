namespace CurrentDataProcessing.ViewModels.Home
{
    public class CurrentChannel2ViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "2号电流通道";

        public CurrentChannel2ViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
