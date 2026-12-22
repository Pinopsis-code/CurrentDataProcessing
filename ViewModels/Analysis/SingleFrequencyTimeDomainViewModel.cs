using System;
using CurrentDataProcessing.Models;
using NWaves.Signals;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public sealed class SingleFrequencyTimeDomainViewModel : DatasetAnalysisViewModel
    {
        public SingleFrequencyTimeDomainViewModel(CurrentDataset dataset)
            : base(dataset)
        {
        }

        public override string DisplayName => "4.单频时域分析";
        protected override string PlotTitle => "幅频漂移图";
        public override bool ShowsAnalysisFrequency => true;
        public override bool ShowsSignalPeriod => true;

        protected override void CreateAnalysisPlot(DiscreteSignal signal, DateTime startTime)
        {
            AnalysisPlot.SetAmplitudeDriftPlot(signal, startTime);
        }
    }
}
