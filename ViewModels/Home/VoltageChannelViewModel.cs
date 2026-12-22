using CurrentDataProcessing.Models;

namespace CurrentDataProcessing.ViewModels.Home
{
    public sealed class VoltageChannelViewModel : SignalChannelViewModel
    {
        public VoltageChannelViewModel(CurrentDataset dataset)
            : base(dataset, CurrentChannelType.Voltage, "极间电圧", "极间电圧（V）", "V")
        {
        }
    }
}
