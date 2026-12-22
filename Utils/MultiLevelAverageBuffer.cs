using System;
using System.Collections.Generic;

namespace CurrentDataProcessing.Utils
{
    public sealed class MultiLevelAverageBuffer : MultiLevelSamplingBuffer
    {
        private readonly double[][] _sumLevels;

        protected override int PointsPerBucket => 1;

        public MultiLevelAverageBuffer(IReadOnlyList<float> data)
            : base(data)
        {
            if (Count < 2) return;

            var levelCount = FloorLog2(Count);
            if (levelCount <= 0) return;

            _sumLevels = new double[levelCount][];
            for (var k = 0; k < levelCount; k++)
            {
                var blockCount = (Count + (1 << (k + 1)) - 1) >> (k + 1);
                var sums = new double[blockCount];

                if (k == 0)
                {
                    for (var b = 0; b < blockCount; b++)
                    {
                        var firstIndex = b << 1;
                        var secondIndex = firstIndex + 1;
                        sums[b] = Data[firstIndex];
                        if (secondIndex < Count)
                            sums[b] += Data[secondIndex];
                    }
                }
                else
                {
                    var previous = _sumLevels[k - 1];
                    for (var b = 0; b < blockCount; b++)
                    {
                        var firstChild = b << 1;
                        var secondChild = firstChild + 1;
                        sums[b] = previous[firstChild];
                        if (secondChild < previous.Length)
                            sums[b] += previous[secondChild];
                    }
                }

                _sumLevels[k] = sums;
            }
        }

        protected override void SampleBucket(int start, int end, List<SampledPoint> result)
        {
            var total = 0.0;
            var sampleCount = 0;
            var index = start;

            while (index <= end)
            {
                var level = GetAlignedBlockLevel(index, end);
                var blockSize = 1 << level;
                if (level == 0 || _sumLevels == null)
                {
                    total += Data[index];
                }
                else
                {
                    total += _sumLevels[level - 1][index >> level];
                }

                sampleCount += Math.Min(blockSize, Count - index);
                index += blockSize;
            }

            var representativeIndex = start + (end - start) / 2;
            result.Add(new SampledPoint(representativeIndex, (float)(total / sampleCount)));
        }
    }
}
