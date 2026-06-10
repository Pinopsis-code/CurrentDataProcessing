using System.Windows;
using System.Windows.Controls;

namespace CurrentDataProcessing.Views.Test
{
    /// <summary>
    /// 按 ListBoxItem 索引分发不同的二级内容模板（"测试" Tab 专用）
    /// </summary>
    public class TestSubMenuTemplateSelector : DataTemplateSelector
    {
        public DataTemplate Template0 { get; set; }

        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            if (item is ListBoxItem listBoxItem)
            {
                var listBox = ItemsControl.ItemsControlFromItemContainer(listBoxItem);
                if (listBox != null)
                {
                    var index = listBox.ItemContainerGenerator.IndexFromContainer(listBoxItem);
                    switch (index)
                    {
                        case 0: return Template0;
                        default: return null;
                    }
                }
            }
            return null;
        }
    }
}
