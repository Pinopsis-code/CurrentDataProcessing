using System;
using System.Windows.Input;
using CurrentDataProcessing.Commands;

namespace CurrentDataProcessing.ViewModels.Home
{
    public class DataInfoViewModel : ViewModelBase
    {
        private readonly CurrentDataProcessingViewModel _root;
        public CurrentDataProcessingViewModel Root => _root;
        public string DisplayName => "数据信息";

        public DataInfoViewModel(CurrentDataProcessingViewModel root)
        {
            _root = root;
            ModifyParamsCommand = new DelegateCommand(EnterEditMode);
            SaveParamsCommand = new DelegateCommand(SaveParams);
            CancelEditParamsCommand = new DelegateCommand(CancelEdit);
            LoadCurrentParams();
        }

        public ICommand SelectFileCommand => _root.SelectFileCommand;

        // ---- 文件基本信息 ----
        public string FileName => _root.FileName;
        public string FileDirectory => _root.FileDirectory;
        public string FileSizeText => _root.FileSizeText;

        // ---- 数据信息（与测试目录一致） ----
        public int SampleRate => _root.SampleRate;
        public int FileRecordDuration => _root.FileRecordDuration;
        public int FileDataLength => _root.FileDataLength;

        // ---- 文件记录时间 ----
        public DateTime FileRecordTime => _root.FileRecordTime;
        public DateTime FileRecordEndTime => _root.FileRecordEndTime;

        // ========== 数据修正参数（Double） ==========

        private double _channel1Multiplier;
        public double Channel1Multiplier
        {
            get => _channel1Multiplier;
            set => SetField(ref _channel1Multiplier, value);
        }

        private double _channel1Offset;
        public double Channel1Offset
        {
            get => _channel1Offset;
            set => SetField(ref _channel1Offset, value);
        }

        private double _channel2Multiplier;
        public double Channel2Multiplier
        {
            get => _channel2Multiplier;
            set => SetField(ref _channel2Multiplier, value);
        }

        private double _channel2Offset;
        public double Channel2Offset
        {
            get => _channel2Offset;
            set => SetField(ref _channel2Offset, value);
        }

        private double _channel3Multiplier;
        public double Channel3Multiplier
        {
            get => _channel3Multiplier;
            set => SetField(ref _channel3Multiplier, value);
        }

        private double _channel3Offset;
        public double Channel3Offset
        {
            get => _channel3Offset;
            set => SetField(ref _channel3Offset, value);
        }

        private double _channel4Multiplier;
        public double Channel4Multiplier
        {
            get => _channel4Multiplier;
            set => SetField(ref _channel4Multiplier, value);
        }

        private double _channel4Offset;
        public double Channel4Offset
        {
            get => _channel4Offset;
            set => SetField(ref _channel4Offset, value);
        }

        // ========== 编辑模式 ==========

        private bool _isEditingParams;
        public bool IsEditingParams
        {
            get => _isEditingParams;
            set
            {
                if (SetField(ref _isEditingParams, value))
                {
                    OnPropertyChanged(nameof(IsParamsReadOnly));
                    OnPropertyChanged(nameof(ShowModifyButton));
                    OnPropertyChanged(nameof(ShowSaveCancelButtons));
                }
            }
        }

        /// <summary>参数是否只读（编辑模式下可写）</summary>
        public bool IsParamsReadOnly => !IsEditingParams;

        /// <summary>是否显示“修改”按钮（非编辑模式）</summary>
        public bool ShowModifyButton => !IsEditingParams;

        /// <summary>是否显示“保存”和“取消”按钮（编辑模式）</summary>
        public bool ShowSaveCancelButtons => IsEditingParams;

        public ICommand ModifyParamsCommand { get; }
        public ICommand SaveParamsCommand { get; }
        public ICommand CancelEditParamsCommand { get; }

        /// <summary>
        /// 从 FileLoader 读取当前修正参数到 ViewModel。
        /// </summary>
        public void LoadCurrentParams()
        {
            var loader = _root.FileLoader;
            Channel1Multiplier = loader.Channel1Multiplier;
            Channel1Offset = loader.Channel1Offset;
            Channel2Multiplier = loader.Channel2Multiplier;
            Channel2Offset = loader.Channel2Offset;
            Channel3Multiplier = loader.Channel3Multiplier;
            Channel3Offset = loader.Channel3Offset;
            Channel4Multiplier = loader.Channel4Multiplier;
            Channel4Offset = loader.Channel4Offset;
        }

        private void EnterEditMode()
        {
            IsEditingParams = true;
        }

        private void SaveParams()
        {
            var loader = _root.FileLoader;
            loader.Channel1Multiplier = Channel1Multiplier;
            loader.Channel1Offset = Channel1Offset;
            loader.Channel2Multiplier = Channel2Multiplier;
            loader.Channel2Offset = Channel2Offset;
            loader.Channel3Multiplier = Channel3Multiplier;
            loader.Channel3Offset = Channel3Offset;
            loader.Channel4Multiplier = Channel4Multiplier;
            loader.Channel4Offset = Channel4Offset;

            IsEditingParams = false;

            // 如果有已加载的文件，立即重新加载
            if (loader.ReloadFile())
            {
                // 刷新 Root 中的数据并通知界面
                _root.RefreshAfterReload();
            }
        }

        private void CancelEdit()
        {
            // 恢复到 FileLoader 中的当前值（即编辑前的值）
            LoadCurrentParams();
            IsEditingParams = false;
        }

        /// <summary>
        /// 当 Root 属性变化时，手动刷新本 ViewModel 的绑定。
        /// 在 SelectFile 完成后由 Root 调用。
        /// </summary>
        public void Refresh()
        {
            LoadCurrentParams();
            OnPropertyChanged(nameof(FileName));
            OnPropertyChanged(nameof(FileDirectory));
            OnPropertyChanged(nameof(FileSizeText));
            OnPropertyChanged(nameof(SampleRate));
            OnPropertyChanged(nameof(FileRecordDuration));
            OnPropertyChanged(nameof(FileDataLength));
            OnPropertyChanged(nameof(FileRecordTime));
            OnPropertyChanged(nameof(FileRecordEndTime));
            OnPropertyChanged(nameof(Channel1Multiplier));
            OnPropertyChanged(nameof(Channel1Offset));
            OnPropertyChanged(nameof(Channel2Multiplier));
            OnPropertyChanged(nameof(Channel2Offset));
            OnPropertyChanged(nameof(Channel3Multiplier));
            OnPropertyChanged(nameof(Channel3Offset));
            OnPropertyChanged(nameof(Channel4Multiplier));
            OnPropertyChanged(nameof(Channel4Offset));
        }
    }
}
