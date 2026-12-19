using CurrentDataProcessing.Models;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace CurrentDataProcessing
{
    public partial class FormulaSettingsWindow : Window
    {
        public FormulaSettingsWindow(ChannelFormulaSet currentFormulas)
        {
            InitializeComponent();
            LoadFormulas(currentFormulas ?? ChannelFormulaSet.CreateDefault());
        }

        public ChannelFormulaSet Result { get; private set; }

        private void LoadFormulas(ChannelFormulaSet formulas)
        {
            Channel1Multiplier.Text = FormatNumber(formulas.Channel1.Multiplier);
            Channel1Offset.Text = FormatNumber(formulas.Channel1.Offset);
            Channel2Multiplier.Text = FormatNumber(formulas.Channel2.Multiplier);
            Channel2Offset.Text = FormatNumber(formulas.Channel2.Offset);
            Channel3Multiplier.Text = FormatNumber(formulas.Channel3.Multiplier);
            Channel3Offset.Text = FormatNumber(formulas.Channel3.Offset);
            Channel4Multiplier.Text = FormatNumber(formulas.Channel4.Multiplier);
            Channel4Offset.Text = FormatNumber(formulas.Channel4.Offset);
        }

        private static string FormatNumber(double value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private void ResetDefaults_Click(object sender, RoutedEventArgs e)
        {
            LoadFormulas(ChannelFormulaSet.CreateDefault());
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            var formulas = new ChannelFormulaSet();
            if (!TryReadChannel(formulas.Channel1, Channel1Multiplier, Channel1Offset, "通道1（电流A）")) return;
            if (!TryReadChannel(formulas.Channel2, Channel2Multiplier, Channel2Offset, "通道2（电流B）")) return;
            if (!TryReadChannel(formulas.Channel3, Channel3Multiplier, Channel3Offset, "通道3（电压）")) return;
            if (!TryReadChannel(formulas.Channel4, Channel4Multiplier, Channel4Offset, "通道4（控制波）")) return;

            Result = formulas;
            DialogResult = true;
        }

        private bool TryReadChannel(ChannelFormula formula, TextBox multiplierBox, TextBox offsetBox, string channelName)
        {
            if (!TryParseNumber(multiplierBox.Text, out var multiplier))
            {
                ShowInputError(channelName, "乘数", multiplierBox);
                return false;
            }

            if (!TryParseNumber(offsetBox.Text, out var offset))
            {
                ShowInputError(channelName, "偏移量", offsetBox);
                return false;
            }

            formula.Multiplier = multiplier;
            formula.Offset = offset;
            return true;
        }

        private static bool TryParseNumber(string text, out double value)
        {
            text = (text ?? string.Empty).Trim();
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) ||
                double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return !double.IsNaN(value) && !double.IsInfinity(value);
            }

            value = 0;
            return false;
        }

        private void ShowInputError(string channelName, string fieldName, TextBox textBox)
        {
            MessageBox.Show($"{channelName} 的{fieldName}不是有效数字。", "输入错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            textBox.Focus();
            textBox.SelectAll();
        }
    }
}
