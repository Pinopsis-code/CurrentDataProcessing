using CurrentDataProcessing.Models;

namespace CurrentDataProcessing.ViewModels.Home
{
    public sealed class ControlSignalViewModel : SignalChannelViewModel
    {
        public ControlSignalViewModel(CurrentDataset dataset)
            : base(dataset, CurrentChannelType.ControlWave, "控制波形", "控制波形", string.Empty)
        {
        }
    }
}
