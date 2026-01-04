using Unity.Collections;
using Unity.Mathematics;
using Unity.Jobs;
using UnityEngine;

namespace CurveUtility
{
    public partial class CurvePath : MonoBehaviour
    {
        [Tooltip("曲线路径数据")]
        [SerializeField]
        private CurvePathData _pathData;

        [Tooltip("曲线采样点数量（越大越平滑）")]
        [Range(10, 500)]
        [SerializeField]
        private int _curveSamples = 50;

        public CurvePathData PathData => _pathData;

        public int Count => PathData?.Points.Count ?? 0;

        public int CurveSamples => _curveSamples;


        public void SetStartPoint(Vector3 point)
        {
            if (PathData == null || PathData.Points.Count == 0)
                return;

            PathData.Points[0] = point;
        }

        public void SetEndPoint(Vector3 point)
        {
            if (PathData == null || PathData.Points.Count == 0)
                return;

            PathData.Points[^1] = point;
        }

        public void SetStartAndEndPoint(Vector3 startPoint, Vector3 endPoint)
        {
            if (PathData == null || PathData.Points.Count == 0)
                return;

            PathData.Points[0] = startPoint;
            PathData.Points[^1] = endPoint;
        }

        /// <summary>
        /// 获取缓存的NativeArray（自动更新）
        /// 注意：返回的是只读引用，不要Dispose它
        /// </summary>
        public NativeArray<float3> GetPointsArray()
        {
            var pointsArray = new NativeArray<float3>(Count, Allocator.Temp);
            for (int i = 0; i < Count; i++)
            {
                pointsArray[i] = PathData.Points[i];
            }
            return pointsArray;
        }


        /// <summary>
        /// 获取Catmull-Rom曲线上指定参数t的点
        /// </summary>
        /// <param name="t">全局参数 [0, 1]</param>
        /// <returns>世界坐标系中的点</returns>
        public float3 GetPointOnCatmullRomCurve(float t)
        {
            if (PathData == null || PathData.Points.Count == 0)
                return Vector3.zero;
            
            var array = GetPointsArray();
            var point = CurveFunctions.GetPointOnCatmullRomCurve(t, array);
            array.Dispose();
            return point;
        }

        /// <summary>
        /// 获取Bezier曲线上指定参数t的点
        /// </summary>
        /// <param name="t">全局参数 [0, 1]</param>
        /// <returns>世界坐标系中的点</returns>
        public float3 GetPointOnBezierCurve(float t)
        {
            if (PathData == null || PathData.Points.Count == 0)
                return float3.zero;

            var array = GetPointsArray();
            var point = CurveFunctions.GetPointOnBezierCurve(t, array);
            array.Dispose();
            return point;
        }

        /// <summary>
        /// 根据曲线类型获取曲线上的点
        /// </summary>
        /// <param name="t">全局参数 [0, 1]</param>
        /// <returns>世界坐标系中的点</returns>
        public float3 GetPointOnCurveByType(float t)
        {
            if (PathData == null)
                return Vector3.zero;

            switch (PathData.CurveType)
            {
                case CurveType.Bezier:
                    return GetPointOnBezierCurve(t);
                case CurveType.CatmullRom:
                default:
                    return GetPointOnCatmullRomCurve(t);
            }
        }

        /// <summary>
        /// 使用Job系统采样曲线（异步）
        /// </summary>
        /// <param name="sampleCount">采样点数量，如果为-1则使用_curveSamples</param>
        /// <returns>JobHandle和采样结果的NativeArray（需要手动Dispose）</returns>
        public (JobHandle handle, NativeArray<float3> results) SampleCurveAsync(int sampleCount = -1)
        {
            if (PathData == null || PathData.Points.Count < 2)
            {
                var emptyResults = new NativeArray<float3>(0, Allocator.TempJob);
                return (default, emptyResults);
            }

            int samples = sampleCount > 0 ? sampleCount : _curveSamples;
            
            var controlPoints = new NativeArray<float3>(PathData.Points.Count, Allocator.TempJob);
            for (int i = 0; i < PathData.Points.Count; i++)
            {
                controlPoints[i] = PathData.Points[i];
            }

            var results = new NativeArray<float3>(samples, Allocator.TempJob);

            var job = new SingleCurveSampleJob
            {
                ControlPoints = controlPoints,
                CurveType = PathData.CurveType,
                SampleCount = samples,
                Results = results
            };

            var handle = job.Schedule(samples, 32);
            
            // 注意：controlPoints需要在Job完成后释放
            handle = controlPoints.Dispose(handle);

            return (handle, results);
        }

        /// <summary>
        /// 使用Job系统采样曲线（同步，立即完成）
        /// </summary>
        /// <param name="sampleCount">采样点数量，如果为-1则使用_curveSamples</param>
        /// <returns>采样结果的NativeArray（需要手动Dispose）</returns>
        public NativeArray<float3> SampleCurveSync(int sampleCount = -1)
        {
            var (handle, results) = SampleCurveAsync(sampleCount);
            handle.Complete();
            return results;
        }

        /// <summary>
        /// 使用Job系统采样曲线并转换为List（同步）
        /// </summary>
        /// <param name="sampleCount">采样点数量，如果为-1则使用_curveSamples</param>
        /// <returns>采样结果的Vector3列表</returns>
        public System.Collections.Generic.List<Vector3> SampleCurveToList(int sampleCount = -1)
        {
            var results = SampleCurveSync(sampleCount);
            var list = new System.Collections.Generic.List<Vector3>(results.Length);
            
            for (int i = 0; i < results.Length; i++)
            {
                list.Add(results[i]);
            }
            
            results.Dispose();
            return list;
        }
    }
}