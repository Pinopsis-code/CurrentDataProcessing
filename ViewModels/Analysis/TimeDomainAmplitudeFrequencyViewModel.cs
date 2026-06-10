namespace CurrentDataProcessing.ViewModels.Analysis
{
    public class TimeDomainAmplitudeFrequencyViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "2.时域幅频分析";

        public TimeDomainAmplitudeFrequencyViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
