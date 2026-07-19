using System;
using System.Globalization;
using System.Windows.Data;

namespace CurrentDataProcessing.Converters
{
    /// <summary>
    /// 只读模式下格式化 double 参数显示：
    ///   |value| ≥ 1,000,000 → 科学计数法，3 位有效数字
    ///   |value| ≥ 1         → 7 位有效数字 (G7)
    ///   |value| &lt; 1         → 最多 6 位小数，去除尾部零
    /// </summary>
    [ValueConversion(typeof(double), typeof(string))]
    public class DoubleDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double d)
            {
                double abs = Math.Abs(d);

                if (abs >= 1_000_000.0)
                {
                    // 科学计数法，3 位有效数字
                    return d.ToString("G3", CultureInfo.InvariantCulture);
                }
                if (abs >= 1.0)
                {
                    // 7 位有效数字
                    return d.ToString("G7", CultureInfo.InvariantCulture);
                }
                // 小于 1：最多 6 位小数，去除尾部零
                return d.ToString("0.######", CultureInfo.InvariantCulture);
            }
            return value?.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string s && double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double result))
                return result;
            return Binding.DoNothing;
        }
    }
}
