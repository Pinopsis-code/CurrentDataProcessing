using CurrentDataProcessing.Models;

namespace CurrentDataProcessing.ViewModels.Home
{
    public sealed class CurrentChannel1ViewModel : SignalChannelViewModel
    {
        public CurrentChannel1ViewModel(CurrentDataset dataset)
            : base(dataset, CurrentChannelType.CurrentA, "霍尔传感电流", "霍尔传感电流（A）", "A")
        {
        }
    }
}
