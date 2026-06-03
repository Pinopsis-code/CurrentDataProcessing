using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CurrentDataProcessing.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private string _title = "Current Data Processing";

        public string Title
        {
            get => _title;
            set
            {
                if (_title == value)
                {
                    return;
                }

                _title = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            var handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
