using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CurrentDataProcessing.ViewModels.Home;

namespace CurrentDataProcessing.Views.Home
{
    public partial class CorrectionProfilesWindow : Window
    {
        public CorrectionProfilesWindow()
        {
            InitializeComponent();
        }

        private void FocusEditedName(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var viewModel = DataContext as CorrectionProfileManagerViewModel;
                if (viewModel?.SelectedProfile == null) return;
                ProfileList.ScrollIntoView(viewModel.SelectedProfile);
                var container = ProfileList.ItemContainerGenerator.ContainerFromItem(viewModel.SelectedProfile)
                               as ListBoxItem;
                var editor = FindVisualChild<TextBox>(container);
                if (editor == null) return;
                editor.Focus();
                editor.SelectAll();
            }));
        }

        private void ProfileName_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            var viewModel = DataContext as CorrectionProfileManagerViewModel;
            viewModel?.CommitRenameCommand.Execute(null);
        }

        private void ProfileName_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            var viewModel = DataContext as CorrectionProfileManagerViewModel;
            viewModel?.CommitRenameCommand.Execute(null);
            ProfileList.Focus();
            e.Handled = true;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (HasValidationError(this))
            {
                MessageBox.Show(
                    "请先修正无效的参数值。",
                    "参数无效",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var viewModel = DataContext as CorrectionProfileManagerViewModel;
            viewModel?.SaveCommand.Execute(null);
        }

        private static bool HasValidationError(DependencyObject parent)
        {
            if (Validation.GetHasError(parent)) return true;
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
            {
                if (HasValidationError(VisualTreeHelper.GetChild(parent, index)))
                    return true;
            }

            return false;
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
            {
                var child = VisualTreeHelper.GetChild(parent, index);
                if (child is T result) return result;
                var descendant = FindVisualChild<T>(child);
                if (descendant != null) return descendant;
            }

            return null;
        }
    }
}
