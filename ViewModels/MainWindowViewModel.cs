using CurrentDataProcessing.Models;
using CurrentDataProcessing.ViewModels.Analysis;
using CurrentDataProcessing.ViewModels.Home;
using CurrentDataProcessing.ViewModels.Settings;

namespace CurrentDataProcessing.ViewModels
{
    public sealed class MainWindowViewModel
    {
        public MainWindowViewModel()
        {
            var fileLoader = new FileLoadModel();
            HomeTab = new HomeTabViewModel(fileLoader);
            AnalysisTab = new AnalysisTabViewModel(fileLoader.CurrentDataset);
            SettingsTab = new SettingsTabViewModel();
        }

        public HomeTabViewModel HomeTab { get; }
        public AnalysisTabViewModel AnalysisTab { get; }
        public SettingsTabViewModel SettingsTab { get; }

    }
}
