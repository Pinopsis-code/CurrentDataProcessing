using System;
using System.Windows;
using System.Windows.Threading;

namespace CurrentDataProcessing
{
    /// <summary>
    /// App.xaml 的交互逻辑
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        }

        // 未捕获异常会让 WPF 直接终止进程（表现为“闪退”），这里统一提示并保持程序存活
        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            ShowError(e.Exception);
        }

        private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ShowError(e.ExceptionObject as Exception);
        }

        private static void ShowError(Exception exception)
        {
            var message = exception == null
                ? "发生未知错误。"
                : $"{exception.Message}\n\n类型：{exception.GetType().FullName}";
            MessageBox.Show(message, "程序错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
