namespace CurrentDataProcessing.ViewModels.Home
{
    public class CurrentChannel1ViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "1号电流通道";

        public CurrentChannel1ViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
