using System.Collections.ObjectModel;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public class AnalysisTabViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;

        public AnalysisTabViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
            SubItems = new ObservableCollection<object>
            {
                new AmplitudeFrequencyViewModel(root),
                new TimeDomainAmplitudeFrequencyViewModel(root),
                new FrequencyStabilityViewModel(root),
                new SingleFrequencyTimeDomainViewModel(root),
                new SingleFrequencyTimeDomainRateViewModel(root),
                new SingleFrequencyTimeDomainStatsViewModel(root),
            };
        }

        public ObservableCollection<object> SubItems { get; }

        private object _selectedSubItem;
        public object SelectedSubItem
        {
            get => _selectedSubItem;
            set => SetField(ref _selectedSubItem, value);
        }
    }
}
