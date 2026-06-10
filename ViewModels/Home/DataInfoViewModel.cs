namespace CurrentDataProcessing.ViewModels.Home
{
    public class DataInfoViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "数据信息";

        public DataInfoViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
