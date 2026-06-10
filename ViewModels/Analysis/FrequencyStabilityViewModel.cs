namespace CurrentDataProcessing.ViewModels.Analysis
{
    public class FrequencyStabilityViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "3.频率稳定性";

        public FrequencyStabilityViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
