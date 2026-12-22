using System;
using CurrentDataProcessing.Models;
using NWaves.Signals;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public sealed class SingleFrequencyTimeDomainRateViewModel : DatasetAnalysisViewModel
    {
        public SingleFrequencyTimeDomainRateViewModel(CurrentDataset dataset)
            : base(dataset)
        {
        }

        public override string DisplayName => "5.单频时域变化率分析";
        protected override string PlotTitle => "相邻幅频差值图";
        public override bool ShowsAnalysisFrequency => true;
        public override bool ShowsSignalPeriod => true;

        protected override void CreateAnalysisPlot(DiscreteSignal signal, DateTime startTime)
        {
            AnalysisPlot.SetAdjacentAmplitudeDiffPlot(signal, startTime);
        }
    }
}
