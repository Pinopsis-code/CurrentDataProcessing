using System.Collections.ObjectModel;
using CurrentDataProcessing.Models;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public class AnalysisTabViewModel : ViewModelBase
    {
        public AnalysisTabViewModel(CurrentDataset dataset)
        {
            SubItems = new ObservableCollection<object>
            {
                new AmplitudeFrequencyViewModel(dataset),
                new TimeDomainAmplitudeFrequencyViewModel(dataset),
                new FrequencyStabilityViewModel(dataset),
                new SingleFrequencyTimeDomainViewModel(dataset),
                new SingleFrequencyTimeDomainRateViewModel(dataset),
                new SingleFrequencyTimeDomainStatsViewModel(dataset),
            };
            SelectedSubItem = SubItems[0];
        }

        public ObservableCollection<object> SubItems { get; }

        private object _selectedSubItem;
        public object SelectedSubItem
        {
            get => _selectedSubItem;
            set
            {
                if (!SetField(ref _selectedSubItem, value)) return;
                RefreshSelectedDataset();
            }
        }

        public void RefreshSelectedDataset()
        {
            if (SelectedSubItem is DatasetAnalysisViewModel analysisViewModel)
                analysisViewModel.RefreshDataset();
        }
    }
}
