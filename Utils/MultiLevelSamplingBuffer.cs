using System;
using System.Collections.Generic;

namespace CurrentDataProcessing.Utils
{
    public enum MultiLevelSamplingMode
    {
        MinMax,
        Average
    }

    public struct SampledPoint
    {
        public SampledPoint(int index, float value)
        {
            Index = index;
            Value = value;
        }

        public int Index { get; private set; }
        public float Value { get; private set; }
    }

    public abstract class MultiLevelSamplingBuffer
    {
        protected readonly IReadOnlyList<float> Data;
        protected readonly int Count;

        protected abstract int PointsPerBucket { get; }

        protected MultiLevelSamplingBuffer(IReadOnlyList<float> data)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Count = data.Count;
        }

        public List<SampledPoint> Sample(int startIndex, int endIndex, int targetPoints)
        {
            var result = new List<SampledPoint>(targetPoints > 0 ? targetPoints : 0);
            if (Count == 0 || targetPoints <= 0) return result;

            if (startIndex < 0) startIndex = 0;
            if (endIndex >= Count) endIndex = Count - 1;
            if (startIndex > endIndex) return result;

            var pointCount = endIndex - startIndex + 1;
            if (pointCount <= targetPoints)
            {
                for (var i = startIndex; i <= endIndex; i++)
                    result.Add(new SampledPoint(i, Data[i]));
                return result;
            }

            if (targetPoints == 1 && PointsPerBucket > 1)
            {
                var middleIndex = startIndex + (pointCount - 1) / 2;
                result.Add(new SampledPoint(middleIndex, Data[middleIndex]));
                return result;
            }

            var bucketCount = Math.Max(1, targetPoints / PointsPerBucket);
            var bucketSize = (double)pointCount / bucketCount;

            for (var b = 0; b < bucketCount; b++)
            {
                var bucketStart = startIndex + (int)Math.Floor(b * bucketSize);
                var bucketEnd = b == bucketCount - 1
                    ? endIndex
                    : startIndex + (int)Math.Floor((b + 1) * bucketSize) - 1;

                if (bucketStart > endIndex) break;
                if (bucketEnd > endIndex) bucketEnd = endIndex;
                if (bucketEnd < bucketStart) bucketEnd = bucketStart;

                SampleBucket(bucketStart, bucketEnd, result);
            }

            return result;
        }

        protected abstract void SampleBucket(int start, int end, List<SampledPoint> result);

        protected static int GetAlignedBlockLevel(int start, int end)
        {
            var remaining = end - start + 1;
            var align = start == 0 ? 31 : TrailingZeroCount(start);
            var maxBySize = FloorLog2(remaining);
            return align < maxBySize ? align : maxBySize;
        }

        protected static int FloorLog2(int value)
        {
            var log = 0;
            while (value > 1)
            {
                value >>= 1;
                log++;
            }
            return log;
        }

        private static int TrailingZeroCount(int value)
        {
            var count = 0;
            while ((value & 1) == 0)
            {
                value >>= 1;
                count++;
            }
            return count;
        }
    }
}
