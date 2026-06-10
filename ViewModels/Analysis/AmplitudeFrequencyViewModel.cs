namespace CurrentDataProcessing.ViewModels.Analysis
{
    public class AmplitudeFrequencyViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "1.幅频分析";

        public AmplitudeFrequencyViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
