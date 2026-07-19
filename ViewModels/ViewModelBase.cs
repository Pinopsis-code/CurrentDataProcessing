using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using OxyPlot;

namespace CurrentDataProcessing.ViewModels
{
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        /// <summary>
        /// 二级菜单缩略图所用的 PlotModel。子类可覆写以提供缩略图。
        /// 默认返回 null（不显示缩略图）。
        /// </summary>
        public virtual PlotModel ThumbnailPlotModel => null;

        /// <summary>
        /// 是否在二级菜单中显示缩略图。子类覆写为 true 以启用。
        /// </summary>
        public virtual bool HasThumbnail => false;
    }
}
