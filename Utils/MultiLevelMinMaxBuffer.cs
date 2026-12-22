using System;
using System.Collections.Generic;

namespace CurrentDataProcessing.Utils
{
    /// <summary>
    /// 多级最值索引缓冲：数据加载后预建 2 的幂次对齐块的 min/max 索引金字塔。
    /// 任意 [start, end] 区间的最值查询只需 O(log n) 次比较，配合分桶采样后整张图
    /// （约 1000 个目标点）
    /// </summary>
    public sealed class MultiLevelMinMaxBuffer : MultiLevelSamplingBuffer
    {
        /// <summary>
        /// _minLevels[k] / _maxLevels[k]：块大小为 (1 &lt;&lt; (k + 1)) 的块内最小值/最大值索引。
        /// 块大小为 1 的 level 0 直接使用原始数据，不占用缓冲空间。
        /// </summary>
        private readonly int[][] _minLevels;
        private readonly int[][] _maxLevels;

        protected override int PointsPerBucket => 2;

        public MultiLevelMinMaxBuffer(IReadOnlyList<float> data)
            : base(data)
        {
            if (Count < 2) return;

            var levelCount = FloorLog2(Count);
            if (levelCount <= 0) return;

            _minLevels = new int[levelCount][];
            _maxLevels = new int[levelCount][];

            for (var k = 0; k < levelCount; k++)
            {
                var blockSize = 1 << (k + 1);
                var blockCount = (Count + blockSize - 1) >> (k + 1);
                var minArr = new int[blockCount];
                var maxArr = new int[blockCount];

                if (k == 0)
                {
                    for (var b = 0; b < blockCount; b++)
                    {
                        var i0 = b << 1;
                        var i1 = i0 + 1;
                        if (i1 >= Count)
                        {
                            minArr[b] = i0;
                            maxArr[b] = i0;
                            continue;
                        }

                        var v0 = Data[i0];
                        var v1 = Data[i1];
                        if (v1 < v0)
                        {
                            minArr[b] = i1;
                            maxArr[b] = i0;
                        }
                        else if (v1 > v0)
                        {
                            minArr[b] = i0;
                            maxArr[b] = i1;
                        }
                        else
                        {
                            // 相等时保留靠前索引，与 MinMaxSampled 行为一致
                            minArr[b] = i0;
                            maxArr[b] = i0;
                        }
                    }
                }
                else
                {
                    var prevMin = _minLevels[k - 1];
                    var prevMax = _maxLevels[k - 1];
                    for (var b = 0; b < blockCount; b++)
                    {
                        var c0 = b << 1;
                        var c1 = c0 + 1;
                        if (c1 >= prevMin.Length)
                        {
                            minArr[b] = prevMin[c0];
                            maxArr[b] = prevMax[c0];
                            continue;
                        }

                        var m0 = prevMin[c0];
                        var m1 = prevMin[c1];
                        minArr[b] = Data[m1] < Data[m0] ? m1 : m0;

                        var x0 = prevMax[c0];
                        var x1 = prevMax[c1];
                        maxArr[b] = Data[x1] > Data[x0] ? x1 : x0;
                    }
                }

                _minLevels[k] = minArr;
                _maxLevels[k] = maxArr;
            }
        }

        /// <summary>
        /// 在 [startIndex, endIndex] 可见范围内按最值分桶采样，返回按时间升序排列的点。
        /// 结果点数不超过 targetPoints（约为 targetPoints 个）。
        /// </summary>
        protected override void SampleBucket(int start, int end, List<SampledPoint> result)
        {
            GetMinMaxIndices(start, end, out var minIndex, out var maxIndex);
            if (minIndex < 0) return;

            if (minIndex == maxIndex)
                result.Add(new SampledPoint(minIndex, Data[minIndex]));
            else if (minIndex < maxIndex)
            {
                result.Add(new SampledPoint(minIndex, Data[minIndex]));
                result.Add(new SampledPoint(maxIndex, Data[maxIndex]));
            }
            else
            {
                result.Add(new SampledPoint(maxIndex, Data[maxIndex]));
                result.Add(new SampledPoint(minIndex, Data[minIndex]));
            }
        }

        /// <summary>
        /// 查询 [start, end] 内的最小值与最大值索引（相等时取靠前索引）。
        /// 将区间拆成最多 O(log n) 个 2 的幂次对齐块后直接读取预计算最值。
        /// </summary>
        private void GetMinMaxIndices(int start, int end, out int minIndex, out int maxIndex)
        {
            minIndex = -1;
            maxIndex = -1;
            var minValue = 0f;
            var maxValue = 0f;

            var i = start;
            while (i <= end)
            {
                var k = GetAlignedBlockLevel(i, end);

                int blockMin;
                int blockMax;
                if (k == 0 || _minLevels == null)
                {
                    blockMin = i;
                    blockMax = i;
                }
                else
                {
                    var blockIndex = i >> k;
                    blockMin = _minLevels[k - 1][blockIndex];
                    blockMax = _maxLevels[k - 1][blockIndex];
                }

                var minCandidate = Data[blockMin];
                var maxCandidate = Data[blockMax];

                if (minIndex < 0)
                {
                    minValue = minCandidate;
                    minIndex = blockMin;
                    maxValue = maxCandidate;
                    maxIndex = blockMax;
                }
                else
                {
                    if (minCandidate < minValue)
                    {
                        minValue = minCandidate;
                        minIndex = blockMin;
                    }
                    if (maxCandidate > maxValue)
                    {
                        maxValue = maxCandidate;
                        maxIndex = blockMax;
                    }
                }

                i += 1 << k;
            }
        }
    }
}
