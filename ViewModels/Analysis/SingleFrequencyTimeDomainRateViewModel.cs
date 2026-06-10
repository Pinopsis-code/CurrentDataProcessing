namespace CurrentDataProcessing.ViewModels.Analysis
{
    public class SingleFrequencyTimeDomainRateViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "5.单频时域变化率分析";

        public SingleFrequencyTimeDomainRateViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
