using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NWaves.Transforms;

namespace CurrentDataProcessing.Utils
{
    public static class NormalUtils
    {
        public static List<int> MinMaxSampled<T>(IReadOnlyList<T> data, int targetPoints, int startIndex, int endIndex) where T : IComparable<T>
        {
            var dataCount = endIndex - startIndex + 1;
            var bucketCount = targetPoints / 2;
            var bucketSize = (double)dataCount / bucketCount;
            var sampledIndices = new List<int>();
            
            // 处理每个桶
            for (var bucketIndex = 0; bucketIndex < bucketCount; bucketIndex++)
            {
                var bucketStart = startIndex + (int)Math.Floor(bucketIndex * bucketSize);
                var bucketEnd = bucketIndex == bucketCount - 1 ? 
                    endIndex : (int)Math.Floor(bucketStart + bucketSize - 1);
                
                if (bucketStart > bucketEnd) continue;
                
                // 找到桶内的最小值和最大值
                var minIndex = bucketStart;
                var maxIndex = bucketStart;
                var minValue = data[bucketStart];
                var maxValue = data[bucketStart];
                
                for (var i = bucketStart + 1; i <= bucketEnd; i++)
                {
                    var value = data[i];
                    if (value.CompareTo(minValue) < 0)
                    {
                        minValue = value;
                        minIndex = i;
                    }
                    if (value.CompareTo(maxValue) > 0)
                    {
                        maxValue = value;
                        maxIndex = i;
                    }
                }
                
                // 添加最小值和最大值索引（避免重复）
                if (minIndex == maxIndex)
                {
                    sampledIndices.Add(minIndex);
                }
                else
                {
                    // 按时间顺序添加（索引小的先添加）
                    if (minIndex < maxIndex)
                    {
                        sampledIndices.Add(minIndex);
                        sampledIndices.Add(maxIndex);
                    }
                    else
                    {
                        sampledIndices.Add(maxIndex);
                        sampledIndices.Add(minIndex);
                    }
                }
            }
            return sampledIndices;
        }

        public static List<int> DrawLttbSampled(IReadOnlyList<int> data, int targetPoints, int startIndex, int endIndex)
        {
            var n = endIndex - startIndex + 1;
            
            // 包含第一个点
            var sampledIndices = new List<int>(targetPoints) { startIndex };

            // 计算桶的大小
            var bucketSize = (double)(n - 2) / (targetPoints - 2);
            
            // 处理中间的点
            for (var i = 1; i < targetPoints - 2; i++)
            {
                // 计算当前桶的范围
                var bucketStart = (int)Math.Floor(startIndex + i * bucketSize) + 1;
                var bucketEnd = (int)Math.Floor(startIndex + (i + 1) * bucketSize) + 1;
                if (bucketEnd > n) bucketEnd = n;
                
                // 计算下一个桶的范围
                var nextBucketStart = (int)Math.Floor(startIndex + (i + 1) * bucketSize) + 1;
                var nextBucketEnd = (int)Math.Floor(startIndex + (i + 2) * bucketSize) + 1;
                if (nextBucketEnd > n) nextBucketEnd = n;
                
                // 计算下一个桶的平均值
                var sum = 0.0;
                for (var j = nextBucketStart; j < nextBucketEnd; j++)
                {
                    sum += data[j];
                }
                var nextBucketAvg = sum / (nextBucketEnd - nextBucketStart);
                
                // 获取前一个已采样点
                var prevIndex = sampledIndices[sampledIndices.Count - 1];
                double prevValue = data[prevIndex];
                
                // 在当前桶中寻找最大三角形面积的点
                var maxAreaIndex = bucketStart;
                var maxArea = -1.0;
                
                for (var j = bucketStart; j < bucketEnd; j++)
                {
                    // 计算三角形面积（使用叉积的绝对值）
                    var area = Math.Abs(
                        (bucketStart - nextBucketStart) * (data[j] - nextBucketAvg) -
                        (prevValue - nextBucketAvg) * (j - nextBucketStart)
                    ) * 0.5;

                    if (!(area > maxArea)) continue;
                    maxArea = area;
                    maxAreaIndex = j;
                }
                sampledIndices.Add(maxAreaIndex);
            }
            
            // 包含最后一个点
            sampledIndices.Add(endIndex);
            
            return sampledIndices;
        }
        
        public static float[] ComputeWelchSpectrum(float[] data,int fs,int nFft,float[] window,int nOverlap)
        {
            //它会不会改变意图？
            if (data == null || data.Length == 0 || window == null || window.Length < nFft || nOverlap >= nFft)
                throw new ArgumentOutOfRangeException();
            //数据减平均值去直流
            var mean = data.Average();
            var centeredData = new float[data.Length];
            for (var i = 0; i < data.Length; i++)
            {
                centeredData[i] = data[i] - mean;
            }
            
            var step = nFft - nOverlap;  // 每段移动的步长
            var numSegments = (data.Length - nOverlap) / step; // 块数
            if (numSegments == 0) throw new ArgumentOutOfRangeException(nameof(numSegments));
            var windowEnergy = 0f;
            for (var i = 0; i < nFft; i++)
            {
                windowEnergy += window[i] * window[i];
            }
            
            var re = new float[nFft / 2 + 1];
            var im = new float[nFft / 2 + 1];
            var powerSum = new float[nFft / 2 + 1];
            var fft = new RealFft(nFft);
            for (var seg = 0; seg < numSegments; seg++)
            {
                var start = seg * step;
            
                //加窗
                for (var i = 0; i < nFft; i++)
                {
                    centeredData[start + i] *= window[i];
                }
            
                fft.Direct(centeredData, re, im);
            
                // 5.4 计算功率谱密度并累加
                for (var k = 0; k <= nFft / 2; k++)
                {
                    // 计算幅度平方
                    var magnitudeSquared = re[k] * re[k] + im[k] * im[k];
                
                    // 计算功率谱密度
                    // 公式: PSD = (|X|^2) / (fs * windowEnergy)
                    var psd = magnitudeSquared / (fs * windowEnergy);
                
                    // 对于单边谱，除0频率和Nyquist频率外，其他频率分量乘以2
                    if (k > 0 && k < nFft / 2)
                    {
                        psd *= 2;
                    }
                
                    powerSum[k] += psd;
                }
            }
            var result = new float[nFft / 2 + 1];
            for (var k = 0; k <= nFft / 2; k++)
            {
                result[k] = powerSum[k] / numSegments;
            }
        
            return result;
        }

        /// <summary>
        /// 确保文件夹存在，不存在则创建，返回文件夹路径。
        /// </summary>
        public static string EnsureFolder(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
            return path;
        }
    }
}