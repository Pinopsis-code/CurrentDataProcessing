using CurrentDataProcessing.Models;

namespace CurrentDataProcessing.ViewModels.Home
{
    public sealed class CurrentChannel2ViewModel : SignalChannelViewModel
    {
        public CurrentChannel2ViewModel(CurrentDataset dataset)
            : base(dataset, CurrentChannelType.CurrentB, "采样电阻电流", "采样电阻电流（A）", "A")
        {
        }
    }
}
