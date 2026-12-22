using System;
using CurrentDataProcessing.Models;
using NWaves.Signals;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public sealed class AmplitudeFrequencyViewModel : DatasetAnalysisViewModel
    {
        public AmplitudeFrequencyViewModel(CurrentDataset dataset)
            : base(dataset)
        {
        }

        public override string DisplayName => "1.幅频分析";
        protected override string PlotTitle => "幅频图";
        public override bool ShowsDecimationFactor => true;

        protected override void CreateAnalysisPlot(DiscreteSignal signal, DateTime startTime)
        {
            AnalysisPlot.SetFrequencyPlot(signal);
        }
    }
}
