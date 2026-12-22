using System.Windows;
using System.Windows.Controls;

namespace CurrentDataProcessing.Views
{
    public partial class BottomInfoBar : UserControl
    {
        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(
                nameof(Text),
                typeof(string),
                typeof(BottomInfoBar),
                new PropertyMetadata(string.Empty));

        public BottomInfoBar()
        {
            InitializeComponent();
        }

        public string Text
        {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }
    }
}
