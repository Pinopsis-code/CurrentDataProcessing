using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using CurrentDataProcessing.Utils;
using NWaves.Operations;
using NWaves.Signals;
using NWaves.Transforms;
using NWaves.Utils;
using NWaves.Windows;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace CurrentDataProcessing.ViewModels.Analysis
{
    public sealed class AnalysisPlotViewModel : INotifyPropertyChanged
    {
        private PlotModel _plotModel;
        public PlotModel PlotModel
        {
            get => _plotModel;
            set => SetField(ref _plotModel, value);
        }
        
        private string _decimateFactor = "1";  // 降采样因子 (Hz)
        public string DecimateFactor
        {
            get => _decimateFactor;
            set => SetField(ref _decimateFactor, value);
        }
        
        private string _analysisFrequencyText = "0.05";  // 分析频率 (Hz)
        public string AnalysisFrequencyText
        {
            get => _analysisFrequencyText;
            set => SetField(ref _analysisFrequencyText, value);
        }

        private string _signalPeriodText = "20";  // 信号周期 (s)
        public string SignalPeriodText
        {
            get => _signalPeriodText;
            set => SetField(ref _signalPeriodText, value);
        }

        private float[] frequencyDataset;

        // 普通点间隔采样相关字段
        private List<int> _normalPointBinIndices;      // 普通点原始 FFT bin 索引
        private List<float> _normalPointAmplitudes;    // 普通点幅度值
        private double _savedDecimatedSampleRate;      // 降采样后的采样率
        private int _savedFrequencyN;                  // FFT 点数

        public void SetTimeFrequencyPlot(DiscreteSignal dataset, DateTime startTime)
        {
            if (dataset == null || dataset.Length == 0 || dataset.SamplingRate == 0)
            {
                SetEmptyPlot("时域幅频图", "数据为空或采样率无效");
                return;
            }

            const int timeRange = 20;//秒
            const int nFft = 1024;//对每个时间分段的welch方法fft的点数
            var timeBlockCount = dataset.Length / dataset.SamplingRate / timeRange;
            if (timeBlockCount <= 0)
            {
                SetEmptyPlot("时域幅频图", $"数据点数不足，至少需要 {timeRange} 秒数据");
                return;
            }
            var dataBlockLength = timeRange * dataset.SamplingRate;
            var results = new double[timeBlockCount,nFft / 2 + 1];
            var dataBuffer = new float[dataBlockLength];
            
            var window = Window.Hamming(dataBlockLength);
            var maxResult = 0d;
            var minResult = 0d;
            for (var i = 0; i < timeBlockCount; i++)
            {
                Array.Copy(dataset.Samples, i * dataBlockLength, dataBuffer, 0, dataBlockLength);
                var result = NormalUtils.ComputeWelchSpectrum(dataBuffer, dataset.SamplingRate, nFft, window, nFft / 4);
                for (var j = 0; j < result.Length; j++)
                {
                    var safeValue = Math.Max(result[j], float.Epsilon);
                    results[i,j] = 10 * Math.Log10(safeValue);
                    if(results[i,j] > maxResult) maxResult = results[i,j];
                    if(results[i,j] < minResult) minResult = results[i,j];
                }
            }
            // 绘制幅频图
            var plotModel = new PlotModel
            {
                Title = "时域幅频图",
                Subtitle = $"时间分辨率：{timeRange}s,频率分辨率：{(double)dataset.SamplingRate / nFft:F2}Hz"
            };

            // X轴：时间
            var xAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                Title = "时间",
                MajorGridlineStyle = LineStyle.Dash
            };
            plotModel.Axes.Add(xAxis);

            // Y轴：频率
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "频率(Hz)",
                MajorGridlineStyle = LineStyle.Dash,
                Minimum = 0,
                Maximum = (double)dataset.SamplingRate / 2
            };
            plotModel.Axes.Add(yAxis);
            
            // Z轴：频率幅度
            var zAxis = new LinearColorAxis
            {
                Position = AxisPosition.Right, // 颜色条放在右侧
                Palette = OxyPalettes.Rainbow(500), // 使用 Jet 色板 (也有 Rainbow, Hot 等)
                Title = "频率幅度(dB/Hz)",
                Minimum = minResult,
                Maximum = maxResult
            };
            plotModel.Axes.Add(zAxis);
            
            var heatMapSeries = new HeatMapSeries
            {
                Data = results,
                // 定义数据在坐标轴上的范围 (X0, X1 对应列数, Y0, Y1 对应行数)
                X0 = startTime.ToOADate(), 
                X1 = startTime.AddSeconds((double)dataset.Length / dataset.SamplingRate).ToOADate(), 
                Y0 = 0, 
                Y1 = (double)dataset.SamplingRate / 2,
                Interpolate = false, // 是否启用插值平滑 (true 更平滑, false 呈块状)
                RenderMethod = HeatMapRenderMethod.Bitmap // 推荐使用 Bitmap 渲染，性能更好
            };
            
            plotModel.Series.Add(heatMapSeries);
            
            PlotModel = plotModel;
        }
        
        public void SetAmplitudeDriftPlot(DiscreteSignal dataset, DateTime startTime)
        {
            if (dataset == null || dataset.SamplingRate == 0)
            {
                SetEmptyPlot("幅频漂移图", "数据为空或采样率无效");
                return;
            }
            //这里将AnalysisFrequencyText与SignalPeriodText变为了
            //analysisPeriodLength与analysisFreqIndex，即每段周期的点数与分析的频率的索引值，顺便把FFT的N长度也计算了
            var analysisFrequency = double.TryParse(AnalysisFrequencyText, out var n) ? n : 0;
            if (analysisFrequency > dataset.SamplingRate / 2.0) analysisFrequency = 0;
            var analysisPeriod = double.TryParse(SignalPeriodText, out var m) ? m : 0;
            var analysisPeriodLength = (int)(analysisPeriod * dataset.SamplingRate);
            var analysisFreqIndex = (int)(analysisFrequency / dataset.SamplingRate * analysisPeriodLength);
            //每段周期的点数不能超过数据长度，分析的频率的索引值不能超过奈奎斯特范围
            if (analysisPeriodLength <= 0)
            {
                SetEmptyPlot("幅频漂移图", "信号周期无效，请输入大于 0 的周期");
                return;
            }
            if (analysisPeriodLength > dataset.Length)
            {
                SetEmptyPlot("幅频漂移图", "数据点数不足，无法容纳一个完整信号周期");
                return;
            }
            if (analysisFreqIndex < 0 || analysisFreqIndex > analysisPeriodLength / 2)
            {
                SetEmptyPlot("幅频漂移图", "分析频率超出当前信号周期的有效范围");
                return;
            }

            var amplitude = ComputeSegmentAmplitude(dataset, analysisPeriodLength, analysisFreqIndex);

            // 绘制幅频漂移折线图
            var plotModel = new PlotModel
            {
                Title = "幅频漂移图",
                Subtitle = $"分析频率：{analysisFrequency}Hz, 信号周期：{analysisPeriod}s"
            };

            // X轴：时间
            var xAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                Title = "时间",
                MajorGridlineStyle = LineStyle.Dash
            };
            plotModel.Axes.Add(xAxis);

            // Y轴：幅度
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "幅度",
                MajorGridlineStyle = LineStyle.Dash
            };
            plotModel.Axes.Add(yAxis);

            // 折线图
            var lineSeries = new LineSeries
            {
                Title = "幅度",
                Color = OxyColors.SteelBlue,
                StrokeThickness = 2,
                MarkerType = MarkerType.Circle,
                MarkerSize = 3,
                MarkerFill = OxyColors.SteelBlue
            };

            var segmentCount = dataset.Length / analysisPeriodLength;
            for (var i = 0; i < segmentCount; i++)
            {
                var time = startTime.AddSeconds((i * analysisPeriodLength + analysisPeriodLength / 2.0) / dataset.SamplingRate);
                lineSeries.Points.Add(new DataPoint(DateTimeAxis.ToDouble(time), amplitude[i]));
            }

            plotModel.Series.Add(lineSeries);

            PlotModel = plotModel;
        }

        public void SetAdjacentAmplitudeDiffPlot(DiscreteSignal dataset, DateTime startTime)
        {
            if (dataset == null || dataset.SamplingRate == 0)
            {
                SetEmptyPlot("相邻幅频差值图", "数据为空或采样率无效");
                return;
            }
            //这里将AnalysisFrequencyText与SignalPeriodText变为了
            //analysisPeriodLength与analysisFreqIndex，即每段周期的点数与分析的频率的索引值
            var analysisFrequency = double.TryParse(AnalysisFrequencyText, out var n) ? n : 0;
            if (analysisFrequency > dataset.SamplingRate / 2.0) analysisFrequency = 0;
            var analysisPeriod = double.TryParse(SignalPeriodText, out var m) ? m : 0;
            var analysisPeriodLength = (int)(analysisPeriod * dataset.SamplingRate);
            var analysisFreqIndex = (int)(analysisFrequency / dataset.SamplingRate * analysisPeriodLength);
            //每段周期的点数不能超过数据长度，分析的频率的索引值不能超过奈奎斯特范围
            if (analysisPeriodLength <= 0)
            {
                SetEmptyPlot("相邻幅频差值图", "信号周期无效，请输入大于 0 的周期");
                return;
            }
            if (dataset.Length / analysisPeriodLength < 2)
            {
                SetEmptyPlot("相邻幅频差值图", "数据点数不足，至少需要两个完整信号周期");
                return;
            }
            if (analysisFreqIndex < 0 || analysisFreqIndex > analysisPeriodLength / 2)
            {
                SetEmptyPlot("相邻幅频差值图", "分析频率超出当前信号周期的有效范围");
                return;
            }

            var amplitude = ComputeSegmentAmplitude(dataset, analysisPeriodLength, analysisFreqIndex);
            var amplitudeDiff = new float[amplitude.Length - 1];
            for (var i = 0; i < amplitude.Length - 1; i++)
            {
                amplitudeDiff[i] = Math.Abs(amplitude[i]) > float.Epsilon
                    ? (amplitude[i + 1] - amplitude[i]) / amplitude[i]
                    : 0f;
            }
            // 绘制相邻幅频差值折线图
            var plotModel = new PlotModel
            {
                Title = "相邻幅频差值图",
                Subtitle = $"分析频率：{analysisFrequency}Hz, 信号周期：{analysisPeriod}s"
            };

            // X轴：时间
            var xAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                Title = "时间",
                MajorGridlineStyle = LineStyle.Dash
            };
            plotModel.Axes.Add(xAxis);

            // Y轴：幅度差值（百分比）
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "幅度差值 (%)",
                MajorGridlineStyle = LineStyle.Dash,
                LabelFormatter = val => (val * 100).ToString("F2")
            };
            plotModel.Axes.Add(yAxis);

            // 折线图
            var lineSeries = new LineSeries
            {
                Title = "相邻差值",
                Color = OxyColors.SteelBlue,
                StrokeThickness = 2,
                MarkerType = MarkerType.Circle,
                MarkerSize = 3,
                MarkerFill = OxyColors.SteelBlue
            };

            for (var i = 0; i < amplitudeDiff.Length; i++)
            {
                var time = startTime.AddSeconds(((i + 1) * analysisPeriodLength) / (double)dataset.SamplingRate);
                lineSeries.Points.Add(new DataPoint(DateTimeAxis.ToDouble(time), amplitudeDiff[i]));
            }

            plotModel.Series.Add(lineSeries);

            PlotModel = plotModel;
        }

        public void SetAmplitudeDiffStatsPlot(DiscreteSignal dataset, DateTime startTime)
        {
            if (dataset == null || dataset.SamplingRate == 0)
            {
                SetEmptyPlot("幅频差值统计图", "数据为空或采样率无效");
                return;
            }
            //这里将AnalysisFrequencyText与SignalPeriodText变为了
            //analysisPeriodLength与analysisFreqIndex，即每段周期的点数与分析的频率的索引值
            var analysisFrequency = double.TryParse(AnalysisFrequencyText, out var n) ? n : 0;
            if (analysisFrequency > dataset.SamplingRate / 2.0) analysisFrequency = 0;
            var analysisPeriod = double.TryParse(SignalPeriodText, out var m) ? m : 0;
            var analysisPeriodLength = (int)(analysisPeriod * dataset.SamplingRate);
            var analysisFreqIndex = (int)(analysisFrequency / dataset.SamplingRate * analysisPeriodLength);
            //每段周期的点数不能超过数据长度，分析的频率的索引值不能超过奈奎斯特范围
            if (analysisPeriodLength <= 0)
            {
                SetEmptyPlot("幅频差值统计图", "信号周期无效，请输入大于 0 的周期");
                return;
            }
            if (dataset.Length / analysisPeriodLength < 2)
            {
                SetEmptyPlot("幅频差值统计图", "数据点数不足，至少需要两个完整信号周期");
                return;
            }
            if (analysisFreqIndex < 0 || analysisFreqIndex > analysisPeriodLength / 2)
            {
                SetEmptyPlot("幅频差值统计图", "分析频率超出当前信号周期的有效范围");
                return;
            }

            var amplitude = ComputeSegmentAmplitude(dataset, analysisPeriodLength, analysisFreqIndex);
            var amplitudeDiff = new float[amplitude.Length - 1];
            for (var i = 0; i < amplitude.Length - 1; i++)
            {
                amplitudeDiff[i] = Math.Abs(amplitude[i]) > float.Epsilon
                    ? (amplitude[i + 1] - amplitude[i]) / amplitude[i]
                    : 0f;
            }

            // 绘制幅频差值统计直方图
            var plotModel = new PlotModel
            {
                Title = "幅频差值统计图",
                Subtitle = $"分析频率：{analysisFrequency}Hz, 信号周期：{analysisPeriod}s"
            };

            const double rangeMin = -0.004;
            const double rangeMax = 0.004;
            const int binCount = 40;
            var binWidth = (rangeMax - rangeMin) / binCount;
            var histogram = new int[binCount];

            // 分 bin 统计
            foreach (var diff in amplitudeDiff)
            {
                var binIndex = (int)((diff - rangeMin) / binWidth);
                if (binIndex >= 0 && binIndex < binCount)
                    histogram[binIndex]++;
            }

            // X轴：相对差值（百分比）
            var xAxis = new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "相对差值 (%)",
                MajorGridlineStyle = LineStyle.Dash,
                Minimum = rangeMin,
                Maximum = rangeMax,
                LabelFormatter = val => (val * 100).ToString("F2")
            };
            plotModel.Axes.Add(xAxis);

            // Y轴：频次
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "频次",
                MajorGridlineStyle = LineStyle.Dash,
                Minimum = 0
            };
            plotModel.Axes.Add(yAxis);

            // 条形图
            var barSeries = new RectangleBarSeries
            {
                Title = "统计",
                FillColor = OxyColors.SteelBlue,
                StrokeColor = OxyColors.Black,
                StrokeThickness = 1
            };

            for (var i = 0; i < binCount; i++)
            {
                var left = rangeMin + i * binWidth;
                var right = left + binWidth;
                barSeries.Items.Add(new RectangleBarItem(left, 0, right, histogram[i]));
            }

            plotModel.Series.Add(barSeries);

            PlotModel = plotModel;
        }

        public void SetFrequencyStabilityPlot(DiscreteSignal dataset,DateTime startTime)
        {
            const int nFft = 32768;
            if (dataset == null || dataset.Length / nFft == 0 || dataset.SamplingRate == 0)
            {
                SetEmptyPlot("频率稳定性", $"数据点数不足，至少需要 {nFft} 点且采样率有效");
                return;
            }

            var analysisFrequency = double.TryParse(AnalysisFrequencyText, out var n) ? n : 0;
            if (analysisFrequency <= 0 || analysisFrequency >= dataset.SamplingRate / 2.0)
            {
                SetEmptyPlot("频率稳定性", "分析频率必须大于 0 且低于奈奎斯特频率");
                return;
            }

            var analysisIndex = (int)(analysisFrequency / dataset.SamplingRate * nFft);
            if (analysisIndex <= 0 || analysisIndex >= nFft / 2)
            {
                SetEmptyPlot("频率稳定性", "当前数据长度下分析频率分辨率不足");
                return;
            }
            
            var resultCount = dataset.Length / nFft;
            var results = new float[resultCount];
            var dataBuffer = new float[nFft];
            var re = new float[nFft / 2 + 1];
            var im = new float[nFft / 2 + 1];
            var fft = new RealFft(nFft);
            for (var i = 0; i < resultCount; i++)
            {
                Array.Copy(dataset.Samples, i * nFft, dataBuffer, 0, nFft);
                fft.Direct(dataBuffer,re,im);
                var maxValue = 0f;
                var maxIndex = 0;
                for (var j = Math.Max(0,analysisIndex - 3); j < Math.Min(nFft / 2 , analysisIndex + 3); j++)
                {
                    if (maxValue > re[j] * re[j] + im[j] * im[j]) continue;
                    maxValue = re[j] * re[j] + im[j] * im[j];
                    maxIndex = j;
                }
                results[i] = (float)dataset.SamplingRate / nFft * maxIndex;
            }
            var resultAverage = results.Average();
            if (resultAverage > float.Epsilon)
            {
                for (var k = 0; k < resultCount; k++)
                {
                    results[k] = (results[k] - resultAverage) / resultAverage;
                }
            }
            var yAxisRange = results.Max(value => Math.Abs((double)value));
            yAxisRange = yAxisRange > 0 ? yAxisRange * 1.05 : 1e-6;
            
            
            var plotModel = new PlotModel
            {
                Title = "频率稳定性",
                Subtitle = $"({analysisFrequency}Hz)"
            };
            
            // X轴：各时间段
            var xAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                Title = "时间",
                MajorGridlineStyle = LineStyle.Dash
            };
            plotModel.Axes.Add(xAxis);

            // Y轴：幅度
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "幅度(×10⁻³)",
                MajorGridlineStyle = LineStyle.Dash,
                LabelFormatter = val => (val * 1000).ToString(CultureInfo.InvariantCulture),
                Minimum = -yAxisRange,
                Maximum = yAxisRange
            };
            plotModel.Axes.Add(yAxis);
            
            var series = new RectangleBarSeries
            {
                Title = "数据",
                FillColor = OxyColors.SteelBlue, // 钢蓝色
                StrokeColor = OxyColors.Black,
                StrokeThickness = 1
            };
            var timeDelta = (double)nFft / dataset.SamplingRate / 86400.0 / 2;
            for (var i = 0; i < results.Length; i++)
            {
                var oaDateValue = startTime.AddSeconds((double)i * nFft / dataset.SamplingRate).ToOADate();
                series.Items.Add(new RectangleBarItem(
                    oaDateValue - timeDelta, 0, 
                    oaDateValue + timeDelta, results[i]));
            }
            
            plotModel.Series.Add(series);

            PlotModel = plotModel;
        }

        

        public void SetFrequencyPlot(DiscreteSignal dataset)
        {
            if (dataset == null || dataset.Length == 0)
            {
                SetEmptyPlot("幅频图", "没有可用于分析的数据点");
                return;
            }

            var decimateFactor = int.TryParse(DecimateFactor, out var n) ? n : 1;
            if (decimateFactor <= 0) decimateFactor = 1;
            
            // 去直流
            var average = dataset.Samples.Average();
            for (var i = 0; i < dataset.Length; i++)
            {
                dataset[i] -= average;
            }

            var fixedDataset = decimateFactor > 1 ? Operation.Decimate(dataset, decimateFactor) : dataset;
            for (var j = 0; j < fixedDataset.Length; j++)
            {
                fixedDataset[j] /= 10000;
            }
            var decimatedSampleRate = fixedDataset.SamplingRate;
            var length = fixedDataset.Length;
            
            float[] frequencyResult;
            int frequencyN;

            if (length < 8192)
            {
                frequencyN = MathUtils.NextPowerOfTwo(length);
                if (frequencyN < 1) frequencyN = 2;
                
                frequencyResult = new float[frequencyN / 2 + 1];
                var input = new float[frequencyN];
                Array.Copy(fixedDataset.Samples, 0, input, 0, fixedDataset.Length);
                
                // 汉宁窗 + 相干增益补偿
                var window = Window.Hann(fixedDataset.Length);
                var coherentGain = 0f;
                for (var i = 0; i < fixedDataset.Length; i++)
                {
                    input[i] *= window[i];
                    coherentGain += window[i];
                }
                coherentGain /= frequencyN;
                
                var re = new float[frequencyN / 2 + 1];
                var im = new float[frequencyN / 2 + 1];
                var fft = new RealFft(frequencyN);
                fft.Direct(input, re, im);

                // 直流分量（单边谱归一化）
                frequencyResult[0] = (float)Math.Sqrt(re[0] * re[0] + im[0] * im[0]) / (frequencyN * coherentGain);
                // 交流分量（×2 为单边谱幅值）
                for (var i = 1; i < frequencyN / 2; i++)
                {
                    frequencyResult[i] = 2f * (float)Math.Sqrt(re[i] * re[i] + im[i] * im[i]) / (frequencyN * coherentGain);
                }
                // 奈奎斯特分量
                frequencyResult[frequencyN / 2] = (float)Math.Sqrt(re[frequencyN / 2] * re[frequencyN / 2] + im[frequencyN / 2] * im[frequencyN / 2]) / (frequencyN * coherentGain);
            }
            else
            {
                const int maxBlockCount = 100;
                frequencyN = length < (maxBlockCount + 1) * 2048 ? 4096 : length < (maxBlockCount + 1) * 4096 ? 8192 : length < (maxBlockCount + 1) * 8192 ? 16384 : 32768;
                var step = frequencyN / 2;
                var blockCount = Math.Min(maxBlockCount, length / step - 1);
                var startPoint = Math.Max(0, (length - ((blockCount - 1) * step + frequencyN)) / 2);

                var window = Window.Hann(frequencyN);
                
                // 计算汉宁窗相干增益用于幅值归一化
                var coherentGain = 0f;
                for (var i = 0; i < frequencyN; i++)
                {
                    coherentGain += window[i];
                }
                coherentGain /= frequencyN;
                var normFactor = 1f / (frequencyN * coherentGain);
                var normFactorAC = 2f * normFactor; // 单边谱交流分量 ×2

                var input = new float[frequencyN];
                var re = new float[frequencyN / 2 + 1];
                var im = new float[frequencyN / 2 + 1];
                frequencyResult = new float[frequencyN / 2 + 1];
                var fft = new RealFft(frequencyN);
                for (var block = 0; block < blockCount; block++)
                {
                    //块偏移
                    var offset = block * step + startPoint;
                    //汉宁窗
                    for (var i = 0; i < frequencyN; i++)
                    {
                        input[i] = fixedDataset[offset + i] * window[i];
                    }

                    fft.Direct(input, re, im);
                    // 幅值累加（直流分量）
                    frequencyResult[0] += (float)Math.Sqrt(re[0] * re[0] + im[0] * im[0]) * normFactor / blockCount;
                    // 交流分量（单边谱）
                    for (var i = 1; i < frequencyN / 2; i++)
                    {
                        frequencyResult[i] += (float)Math.Sqrt(re[i] * re[i] + im[i] * im[i]) * normFactorAC / blockCount;
                    }
                    // 奈奎斯特分量
                    frequencyResult[frequencyN / 2] += (float)Math.Sqrt(re[frequencyN / 2] * re[frequencyN / 2] + im[frequencyN / 2] * im[frequencyN / 2]) * normFactor / blockCount;
                }
            }

            frequencyDataset = frequencyResult;

            // 绘制幅频图
            var plotModel = new PlotModel
            {
                Title = "幅频图",
                Subtitle = "散点图显示"
            };

            // X轴：频率
            var xAxis = new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "频率/Hz",
                MajorGridlineStyle = LineStyle.Dash
            };
            plotModel.Axes.Add(xAxis);

            // Y轴：幅度
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "幅度",
                MajorGridlineStyle = LineStyle.Dash,
            };
            plotModel.Axes.Add(yAxis);

            // 计算阈值（取最大值的20%）
            float maxAmplitude = 0;
            for (var i = 0; i <= frequencyN / 2; i++)
            {
                if (frequencyResult[i] > maxAmplitude)
                    maxAmplitude = frequencyResult[i];
            }
            var threshold = maxAmplitude * 0.2f;
            
            // 创建散点数据，分为高亮和普通两组
            var normalSeries = new ScatterSeries
            {
                Title = "普通点",
                MarkerType = MarkerType.Circle,
                MarkerSize = 4,
                MarkerFill = OxyColor.FromRgb(100, 149, 237),  // 浅蓝色
                MarkerStroke = OxyColor.FromRgb(70, 130, 180),
                MarkerStrokeThickness = 1
            };

            var highlightedSeries = new ScatterSeries
            {
                Title = $"高亮点（> {threshold:F2}）",
                MarkerType = MarkerType.Circle,
                MarkerSize = 6,
                MarkerFill = OxyColor.FromRgb(255, 69, 0),    // 红色-橙色
                MarkerStroke = OxyColor.FromRgb(220, 20, 60),
                MarkerStrokeThickness = 2
            };

            // 收集普通点数据（存储 bin 索引和幅度，稍后采样渲染）
            _normalPointBinIndices = new List<int>();
            _normalPointAmplitudes = new List<float>();
            _savedDecimatedSampleRate = decimatedSampleRate;
            _savedFrequencyN = frequencyN;
            
            for (var index = 0; index <= frequencyN / 2; index++)
            {
                if (frequencyResult[index] > threshold)
                {
                    var frequency = (double)index * decimatedSampleRate / frequencyN;
                    var point = new ScatterPoint(frequency, frequencyResult[index]);
                    highlightedSeries.Points.Add(point);
                }
                else
                {
                    _normalPointBinIndices.Add(index);
                    _normalPointAmplitudes.Add(frequencyResult[index]);
                }
            }

            // 初始渲染普通点（全范围采样到最多1000个点）
            RenderNormalPoints(normalSeries);

            plotModel.Series.Add(normalSeries);
            plotModel.Series.Add(highlightedSeries);

            // 订阅横轴变化事件，在缩放/平移时重新采样
            xAxis.AxisChanged += (sender, args) =>
            {
                RenderNormalPoints(normalSeries, xAxis.ActualMinimum, xAxis.ActualMaximum);
                plotModel.InvalidatePlot(true);
            };

            PlotModel = plotModel;
        }

        /// <summary>
        /// 对普通点进行间隔采样渲染，始终最多显示 1000 个点。
        /// 若指定 xMin/xMax 则仅渲染可见频率范围内的点。
        /// </summary>
        private void RenderNormalPoints(ScatterSeries normalSeries, double? xMin = null, double? xMax = null)
        {
            if (_normalPointBinIndices == null || _normalPointAmplitudes == null)
                return;

            normalSeries.Points.Clear();

            var startIdx = 0;
            var endIdx = _normalPointBinIndices.Count - 1;

            // 根据可见横轴范围过滤数据点
            if (xMin.HasValue && xMax.HasValue)
            {
                var minFreq = xMin.Value;
                var maxFreq = xMax.Value;

                while (startIdx < _normalPointBinIndices.Count &&
                       (double)_normalPointBinIndices[startIdx] * _savedDecimatedSampleRate / _savedFrequencyN < minFreq)
                    startIdx++;
                while (endIdx >= 0 &&
                       (double)_normalPointBinIndices[endIdx] * _savedDecimatedSampleRate / _savedFrequencyN > maxFreq)
                    endIdx--;
            }

            if (startIdx > endIdx)
                return;

            var visibleCount = endIdx - startIdx + 1;
            const int maxRenderPoints = 1000;

            if (visibleCount <= maxRenderPoints)
            {
                // 可见点不多时直接全部渲染
                for (var i = startIdx; i <= endIdx; i++)
                {
                    var frequency = (double)_normalPointBinIndices[i] * _savedDecimatedSampleRate / _savedFrequencyN;
                    normalSeries.Points.Add(new ScatterPoint(frequency, _normalPointAmplitudes[i]));
                }
            }
            else
            {
                // 使用 MinMax 采样保留峰值特征
                var sampledIndices = NormalUtils.MinMaxSampled(
                    _normalPointAmplitudes, maxRenderPoints, startIdx, endIdx);

                foreach (var idx in sampledIndices)
                {
                    var frequency = (double)_normalPointBinIndices[idx] * _savedDecimatedSampleRate / _savedFrequencyN;
                    normalSeries.Points.Add(new ScatterPoint(frequency, _normalPointAmplitudes[idx]));
                }
            }
        }

        /// <summary>
        /// 按信号周期分段，直接计算指定频率索引处的单频点 DFT 幅值（单边谱归一化），无需零填充。
        /// 舍弃最后一段不完整的数据。N = analysisPeriodLength，bin 精确对齐。
        /// </summary>
        /// <param name="dataset">原始信号</param>
        /// <param name="analysisPeriodLength">每段周期的采样点数（即 DFT 点数 N）</param>
        /// <param name="analysisFreqIndex">目标频率的 bin 索引 k，满足 f = k * fs / N</param>
        /// <returns>各段的归一化幅值数组</returns>
        private static float[] ComputeSegmentAmplitude(DiscreteSignal dataset, int analysisPeriodLength, int analysisFreqIndex)
        {
            var amplitude = new float[dataset.Length / analysisPeriodLength];
            var normFactor = 2f / analysisPeriodLength; // 单边谱归一化：A = 2 * |X| / N

            // 预计算系数（所有段共用）
            var cosCoeff = Math.Cos(2.0 * Math.PI * analysisFreqIndex / analysisPeriodLength);
            var sinCoeff = Math.Sin(2.0 * Math.PI * analysisFreqIndex / analysisPeriodLength);

            //舍弃最后一段
            for (var i = 0; (i + 1) * analysisPeriodLength <= dataset.Length; i++)
            {
                var offset = i * analysisPeriodLength;
                float re = 0, im = 0;

                // 直接 DFT，使用递推避免每样本计算三角函数
                // X[k] = Σ x[n] * exp(-j·2π·k·n/N)
                float cosN = 1f, sinN = 0f; // cos(0)=1, sin(0)=0，递推 cos/sin(n·θ)
                for (var n = 0; n < analysisPeriodLength; n++)
                {
                    var sample = dataset[offset + n];
                    re += sample * cosN;
                    im -= sample * sinN;

                    // 递推旋转：cos((n+1)θ) = cos(nθ)cosθ - sin(nθ)sinθ
                    //           sin((n+1)θ) = sin(nθ)cosθ + cos(nθ)sinθ
                    var nextCos = cosN * (float)cosCoeff - sinN * (float)sinCoeff;
                    var nextSin = sinN * (float)cosCoeff + cosN * (float)sinCoeff;
                    cosN = nextCos;
                    sinN = nextSin;
                }

                amplitude[i] = (float)Math.Sqrt(re * re + im * im) * normFactor;
            }
            return amplitude;
        }

        public void SetEmptyPlot(string title, string reason)
        {
            var plotModel = new PlotModel
            {
                Title = title,
                Subtitle = reason,
                TitleFontSize = 16,
                TitleFontWeight = FontWeights.Bold
            };
            var xAxis = new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "X轴",
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot,
                Minimum = 0,
                Maximum = 10
            };
            plotModel.Axes.Add(xAxis);

            // 添加Y轴（纵轴）
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Y轴",
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot,
                Minimum = 0,
                Maximum = 10
            };
            plotModel.Axes.Add(yAxis);
            PlotModel = plotModel;
        }
        
        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }

}