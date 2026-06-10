namespace CurrentDataProcessing.ViewModels.Home
{
    public class ControlSignalViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "控制信号";

        public ControlSignalViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
