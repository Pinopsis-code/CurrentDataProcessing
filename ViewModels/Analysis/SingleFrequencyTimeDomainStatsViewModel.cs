namespace CurrentDataProcessing.ViewModels.Analysis
{
    public class SingleFrequencyTimeDomainStatsViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "6.单频时域变化统计分析";

        public SingleFrequencyTimeDomainStatsViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
        }
    }
}
