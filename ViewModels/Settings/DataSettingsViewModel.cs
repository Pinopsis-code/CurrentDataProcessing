namespace CurrentDataProcessing.ViewModels.Settings
{
    public class DataSettingsViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "数据";

        public DataSettingsViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
