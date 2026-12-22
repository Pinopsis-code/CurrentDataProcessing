using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;

namespace CurrentDataProcessing.Models
{
    public class CorrectionProfile : INotifyPropertyChanged
    {
        private string _name;
        private bool _isNameEditable;
        private double _channel1Multiplier;
        private double _channel1Offset;
        private double _channel2Multiplier;
        private double _channel2Offset;
        private double _channel3Multiplier;
        private double _channel3Offset;
        private double _channel4Multiplier;
        private double _channel4Offset;

        public event PropertyChangedEventHandler PropertyChanged;

        public string Name
        {
            get => _name;
            set => SetField(ref _name, value);
        }

        public double Channel1Multiplier
        {
            get => _channel1Multiplier;
            set => SetField(ref _channel1Multiplier, value);
        }

        public double Channel1Offset
        {
            get => _channel1Offset;
            set => SetField(ref _channel1Offset, value);
        }

        public double Channel2Multiplier
        {
            get => _channel2Multiplier;
            set => SetField(ref _channel2Multiplier, value);
        }

        public double Channel2Offset
        {
            get => _channel2Offset;
            set => SetField(ref _channel2Offset, value);
        }

        public double Channel3Multiplier
        {
            get => _channel3Multiplier;
            set => SetField(ref _channel3Multiplier, value);
        }

        public double Channel3Offset
        {
            get => _channel3Offset;
            set => SetField(ref _channel3Offset, value);
        }

        public double Channel4Multiplier
        {
            get => _channel4Multiplier;
            set => SetField(ref _channel4Multiplier, value);
        }

        public double Channel4Offset
        {
            get => _channel4Offset;
            set => SetField(ref _channel4Offset, value);
        }

        [XmlIgnore]
        public bool IsNameEditable
        {
            get => _isNameEditable;
            set
            {
                if (!SetField(ref _isNameEditable, value)) return;
                OnPropertyChanged(nameof(IsNameReadOnly));
            }
        }

        [XmlIgnore]
        public bool IsNameReadOnly => !IsNameEditable;

        public CorrectionProfile Clone()
        {
            return new CorrectionProfile
            {
                Name = Name,
                Channel1Multiplier = Channel1Multiplier,
                Channel1Offset = Channel1Offset,
                Channel2Multiplier = Channel2Multiplier,
                Channel2Offset = Channel2Offset,
                Channel3Multiplier = Channel3Multiplier,
                Channel3Offset = Channel3Offset,
                Channel4Multiplier = Channel4Multiplier,
                Channel4Offset = Channel4Offset
            };
        }

        public static CorrectionProfile FromFileLoadModel(string name, FileLoadModel loader)
        {
            if (loader == null) throw new ArgumentNullException(nameof(loader));
            return new CorrectionProfile
            {
                Name = name,
                Channel1Multiplier = loader.Channel1Multiplier,
                Channel1Offset = loader.Channel1Offset,
                Channel2Multiplier = loader.Channel2Multiplier,
                Channel2Offset = loader.Channel2Offset,
                Channel3Multiplier = loader.Channel3Multiplier,
                Channel3Offset = loader.Channel3Offset,
                Channel4Multiplier = loader.Channel4Multiplier,
                Channel4Offset = loader.Channel4Offset
            };
        }

        private bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
