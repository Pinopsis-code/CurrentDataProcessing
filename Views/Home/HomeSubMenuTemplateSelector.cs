using System.Windows;
using System.Windows.Controls;

namespace CurrentDataProcessing.Views.Home
{
    /// <summary>
    /// 按 ListBoxItem 索引分发不同的二级内容模板
    /// </summary>
    public class HomeSubMenuTemplateSelector : DataTemplateSelector
    {
        public DataTemplate Template0 { get; set; }
        public DataTemplate Template1 { get; set; }
        public DataTemplate Template2 { get; set; }
        public DataTemplate Template3 { get; set; }
        public DataTemplate Template4 { get; set; }

        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            if (!(item is ListBoxItem listBoxItem)) return null;
            var listBox = ItemsControl.ItemsControlFromItemContainer(listBoxItem);
            if (listBox == null) return null;
            var index = listBox.ItemContainerGenerator.IndexFromContainer(listBoxItem);
            switch (index)
            {
                case 0: return Template0;
                case 1: return Template1;
                case 2: return Template2;
                case 3: return Template3;
                case 4: return Template4;
            }
            return null;
        }
    }
}
