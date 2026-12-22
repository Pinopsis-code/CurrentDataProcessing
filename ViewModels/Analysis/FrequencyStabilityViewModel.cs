using System;
using CurrentDataProcessing.Models;
using NWaves.Signals;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public sealed class FrequencyStabilityViewModel : DatasetAnalysisViewModel
    {
        public FrequencyStabilityViewModel(CurrentDataset dataset)
            : base(dataset)
        {
        }

        public override string DisplayName => "3.频率稳定性";
        protected override string PlotTitle => "频率稳定性";
        public override bool ShowsAnalysisFrequency => true;

        protected override void CreateAnalysisPlot(DiscreteSignal signal, DateTime startTime)
        {
            AnalysisPlot.SetFrequencyStabilityPlot(signal, startTime);
        }
    }
}
