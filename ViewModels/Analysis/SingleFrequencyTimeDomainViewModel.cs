namespace CurrentDataProcessing.ViewModels.Analysis
{
    public class SingleFrequencyTimeDomainViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "4.单频时域分析";

        public SingleFrequencyTimeDomainViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
