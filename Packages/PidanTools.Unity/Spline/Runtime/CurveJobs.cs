using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace CurveUtility
{
    /// <summary>
    /// 单条曲线采样Job - 用于单条曲线的高性能计算
    /// </summary>
    [BurstCompile]
    public struct SingleCurveSampleJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float3> ControlPoints;
        [ReadOnly] public CurveType CurveType;
        [ReadOnly] public int SampleCount;
        
        [WriteOnly] public NativeArray<float3> Results;

        public void Execute(int index)
        {
            if (ControlPoints.Length < 2 || SampleCount < 2)
                return;

            float t = index / (float)(SampleCount - 1);
            
            if (CurveType == CurveType.CatmullRom)
            {
                Results[index] = GetPointOnCatmullRomCurve(t);
            }
            else // Bezier
            {
                Results[index] = GetPointOnBezierCurve(t);
            }
        }

        private float3 GetPointOnCatmullRomCurve(float t)
        {
            if (ControlPoints.Length == 1)
                return ControlPoints[0];

            if (ControlPoints.Length == 2)
                return math.lerp(ControlPoints[0], ControlPoints[1], t);

            t = math.clamp(t, 0f, 1f);
            int pointCount = ControlPoints.Length;
            
            float scaledT = t * (pointCount - 1);
            int p1Index = (int)math.floor(scaledT);
            int p2Index = p1Index + 1;

            if (p2Index >= pointCount)
            {
                p1Index = pointCount - 2;
                p2Index = pointCount - 1;
                scaledT = pointCount - 1;
            }

            float localT = scaledT - p1Index;

            int p0Index = math.max(0, p1Index - 1);
            int p3Index = math.min(pointCount - 1, p2Index + 1);

            float3 p0 = ControlPoints[p0Index];
            float3 p1 = ControlPoints[p1Index];
            float3 p2 = ControlPoints[p2Index];
            float3 p3 = ControlPoints[p3Index];

            if (p1Index == 0) p0 = p1;
            if (p2Index == pointCount - 1) p3 = p2;

            return GetCatmullRomPoint(localT, p0, p1, p2, p3);
        }

        private float3 GetCatmullRomPoint(float t, float3 p0, float3 p1, float3 p2, float3 p3)
        {
            float t2 = t * t;
            float t3 = t2 * t;

            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        private float3 GetPointOnBezierCurve(float t)
        {
            if (ControlPoints.Length == 1)
                return ControlPoints[0];

            t = math.clamp(t, 0f, 1f);
            int pointCount = ControlPoints.Length;

            if (pointCount == 2)
            {
                return math.lerp(ControlPoints[0], ControlPoints[1], t);
            }

            if (pointCount == 3)
            {
                return GetQuadraticBezierPoint(t, ControlPoints[0], ControlPoints[1], ControlPoints[2]);
            }

            if (pointCount == 4)
            {
                return GetCubicBezierPoint(t, ControlPoints[0], ControlPoints[1], ControlPoints[2], ControlPoints[3]);
            }

            return GetDeCasteljauPoint(t);
        }

        private float3 GetQuadraticBezierPoint(float t, float3 p0, float3 p1, float3 p2)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;

            float3 p = uu * p0;
            p += 2 * u * t * p1;
            p += tt * p2;

            return p;
        }

        private float3 GetCubicBezierPoint(float t, float3 p0, float3 p1, float3 p2, float3 p3)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            float3 p = uuu * p0;
            p += 3 * uu * t * p1;
            p += 3 * u * tt * p2;
            p += ttt * p3;

            return p;
        }

        private float3 GetDeCasteljauPoint(float t)
        {
            int n = ControlPoints.Length;
            NativeArray<float3> tempPoints = new NativeArray<float3>(n, Allocator.Temp);
            
            for (int i = 0; i < n; i++)
            {
                tempPoints[i] = ControlPoints[i];
            }

            for (int level = 1; level < n; level++)
            {
                for (int i = 0; i < n - level; i++)
                {
                    tempPoints[i] = math.lerp(tempPoints[i], tempPoints[i + 1], t);
                }
            }

            float3 result = tempPoints[0];
            tempPoints.Dispose();
            return result;
        }
    }

    /// <summary>
    /// 多条曲线并行采样Job - 用于批量处理多条曲线
    /// </summary>
    [BurstCompile]
    public struct MultiCurveSampleJob : IJobParallelFor
    {
        /// <summary>
        /// 所有曲线的控制点扁平化存储
        /// </summary>
        [ReadOnly] public NativeArray<float3> AllControlPoints;
        
        /// <summary>
        /// 每条曲线的输入描述符：x = 起始索引, y = 点数量
        /// </summary>
        [ReadOnly] public NativeArray<int2> InputDescriptors;
        
        /// <summary>
        /// 每条曲线的输出描述符：x = 起始索引, y = 采样数量
        /// </summary>
        [ReadOnly] public NativeArray<int2> OutputDescriptors;
        
        /// <summary>
        /// 每条曲线的类型
        /// </summary>
        [ReadOnly] public NativeArray<CurveType> CurveTypes;

        /// <summary>
        /// 所有曲线的采样结果扁平化存储
        /// </summary>
        [NativeDisableParallelForRestriction]
        [WriteOnly] public NativeArray<float3> Results;

        /// <summary>
        /// Execute方法：index代表第几条曲线
        /// </summary>
        public void Execute(int curveIndex)
        {
            int2 inputInfo = InputDescriptors[curveIndex];
            int2 outputInfo = OutputDescriptors[curveIndex];

            int inputStart = inputInfo.x;
            int inputCount = inputInfo.y;
            int outputStart = outputInfo.x;
            int outputCount = outputInfo.y;

            if (inputCount < 2 || outputCount < 2)
                return;

            CurveType curveType = CurveTypes[curveIndex];

            // 为每个采样点计算位置
            for (int i = 0; i < outputCount; i++)
            {
                float t = i / (float)(outputCount - 1);
                
                if (curveType == CurveType.CatmullRom)
                {
                    Results[outputStart + i] = GetPointOnCatmullRomCurve(t, inputStart, inputCount);
                }
                else // Bezier
                {
                    Results[outputStart + i] = GetPointOnBezierCurve(t, inputStart, inputCount);
                }
            }
        }

        private float3 GetPointOnCatmullRomCurve(float t, int startIndex, int count)
        {
            if (count == 1)
                return AllControlPoints[startIndex];

            if (count == 2)
                return math.lerp(AllControlPoints[startIndex], AllControlPoints[startIndex + 1], t);

            t = math.clamp(t, 0f, 1f);
            
            float scaledT = t * (count - 1);
            int p1Index = (int)math.floor(scaledT);
            int p2Index = p1Index + 1;

            if (p2Index >= count)
            {
                p1Index = count - 2;
                p2Index = count - 1;
                scaledT = count - 1;
            }

            float localT = scaledT - p1Index;

            int p0Index = math.max(0, p1Index - 1);
            int p3Index = math.min(count - 1, p2Index + 1);

            float3 p0 = AllControlPoints[startIndex + p0Index];
            float3 p1 = AllControlPoints[startIndex + p1Index];
            float3 p2 = AllControlPoints[startIndex + p2Index];
            float3 p3 = AllControlPoints[startIndex + p3Index];

            if (p1Index == 0) p0 = p1;
            if (p2Index == count - 1) p3 = p2;

            return GetCatmullRomPoint(localT, p0, p1, p2, p3);
        }

        private float3 GetCatmullRomPoint(float t, float3 p0, float3 p1, float3 p2, float3 p3)
        {
            float t2 = t * t;
            float t3 = t2 * t;

            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        private float3 GetPointOnBezierCurve(float t, int startIndex, int count)
        {
            if (count == 1)
                return AllControlPoints[startIndex];

            t = math.clamp(t, 0f, 1f);

            if (count == 2)
            {
                return math.lerp(AllControlPoints[startIndex], AllControlPoints[startIndex + 1], t);
            }

            if (count == 3)
            {
                return GetQuadraticBezierPoint(t, 
                    AllControlPoints[startIndex], 
                    AllControlPoints[startIndex + 1], 
                    AllControlPoints[startIndex + 2]);
            }

            if (count == 4)
            {
                return GetCubicBezierPoint(t,
                    AllControlPoints[startIndex],
                    AllControlPoints[startIndex + 1],
                    AllControlPoints[startIndex + 2],
                    AllControlPoints[startIndex + 3]);
            }

            return GetDeCasteljauPoint(t, startIndex, count);
        }

        private float3 GetQuadraticBezierPoint(float t, float3 p0, float3 p1, float3 p2)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;

            float3 p = uu * p0;
            p += 2 * u * t * p1;
            p += tt * p2;

            return p;
        }

        private float3 GetCubicBezierPoint(float t, float3 p0, float3 p1, float3 p2, float3 p3)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            float3 p = uuu * p0;
            p += 3 * uu * t * p1;
            p += 3 * u * tt * p2;
            p += ttt * p3;

            return p;
        }

        private float3 GetDeCasteljauPoint(float t, int startIndex, int count)
        {
            NativeArray<float3> tempPoints = new NativeArray<float3>(count, Allocator.Temp);
            
            for (int i = 0; i < count; i++)
            {
                tempPoints[i] = AllControlPoints[startIndex + i];
            }

            for (int level = 1; level < count; level++)
            {
                for (int i = 0; i < count - level; i++)
                {
                    tempPoints[i] = math.lerp(tempPoints[i], tempPoints[i + 1], t);
                }
            }

            float3 result = tempPoints[0];
            tempPoints.Dispose();
            return result;
        }
    }
}
