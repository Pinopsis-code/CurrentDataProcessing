using System;
using CurrentDataProcessing.Models;
using NWaves.Signals;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public sealed class TimeDomainAmplitudeFrequencyViewModel : DatasetAnalysisViewModel
    {
        public TimeDomainAmplitudeFrequencyViewModel(CurrentDataset dataset)
            : base(dataset)
        {
        }

        public override string DisplayName => "2.时域幅频分析";
        protected override string PlotTitle => "时域幅频图";

        protected override void CreateAnalysisPlot(DiscreteSignal signal, DateTime startTime)
        {
            AnalysisPlot.SetTimeFrequencyPlot(signal, startTime);
        }
    }
}
