using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace CurrentDataProcessing
{
    /// <summary>
    /// Interaction logic for MainCurrentDataProcessing.xaml
    /// </summary>
    public partial class MainCurrentDataProcessing : Window
    {
        public MainCurrentDataProcessing()
        {
            InitializeComponent();
            DecimateFactor.PreviewTextInput += NumCheck;
            AnalysisFrequencyText.PreviewTextInput += NumCheck;
        }
        private static void NumCheck(object sender, TextCompositionEventArgs e)
        {
            // 检查每个字符是否是数字
            if (e.Text.All(char.IsDigit)) return;
            e.Handled = true;  // 阻止输入
        }
    }
}
