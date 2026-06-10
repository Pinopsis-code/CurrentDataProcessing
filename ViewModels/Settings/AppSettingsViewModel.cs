namespace CurrentDataProcessing.ViewModels.Settings
{
    public class AppSettingsViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "应用";

        public AppSettingsViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
