using System;
using CurrentDataProcessing.Models;
using NWaves.Signals;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public sealed class SingleFrequencyTimeDomainStatsViewModel : DatasetAnalysisViewModel
    {
        public SingleFrequencyTimeDomainStatsViewModel(CurrentDataset dataset)
            : base(dataset)
        {
        }

        public override string DisplayName => "6.单频时域变化统计分析";
        protected override string PlotTitle => "幅频差值统计图";
        public override bool ShowsAnalysisFrequency => true;
        public override bool ShowsSignalPeriod => true;

        protected override void CreateAnalysisPlot(DiscreteSignal signal, DateTime startTime)
        {
            AnalysisPlot.SetAmplitudeDiffStatsPlot(signal, startTime);
        }
    }
}
