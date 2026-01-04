using UnityEngine;
using System.Collections.Generic;
using Unity.Jobs;
using Unity.Collections;
using Unity.Mathematics;

namespace CurveUtility
{
    /// <summary>
    /// MonoBehaviour组件：管理多个CurvePath组件的集合
    /// 便于在场景中组织和管理多条曲线路径
    /// </summary>  
    public class CurvePathGroup : MonoBehaviour
    {
        [SerializeField]
        private GameObject _curvePathPrefab;

        /// <summary>
        /// 曲线路径列表
        /// </summary>
        [SerializeField]
        private List<CurvePath> _curvePaths = new List<CurvePath>();

        /// <summary>
        /// 曲线间隔时间
        /// </summary>
        [SerializeField]
        private float _interval = 2f;

        /// <summary>
        /// 获取所有曲线路径
        /// </summary>
        /// <returns>曲线路径列表</returns>
        public List<CurvePath> GetCurvePaths()
        {
            return _curvePaths;
        }

        /// <summary>
        /// 添加曲线路径到列表
        /// </summary>
        /// <param name="curvePath">要添加的曲线路径</param>
        public void AddCurvePath(CurvePath curvePath)
        {
            if (curvePath != null && !_curvePaths.Contains(curvePath))
            {
                _curvePaths.Add(curvePath);
            }
        }

        /// <summary>
        /// 从列表中移除曲线路径
        /// </summary>
        /// <param name="curvePath">要移除的曲线路径</param>
        public void RemoveCurvePath(CurvePath curvePath)
        {
            _curvePaths.Remove(curvePath);
        }

        /// <summary>
        /// 使用Job系统批量采样所有曲线（异步）
        /// </summary>
        /// <returns>JobHandle、采样结果数组和每条曲线的描述符（需要手动Dispose）</returns>
        public (JobHandle handle, NativeArray<float3> results, NativeArray<int2> descriptors) SampleAllCurvesAsync()
        {
            if (_curvePaths == null || _curvePaths.Count == 0)
            {
                var emptyResults = new NativeArray<float3>(0, Allocator.TempJob);
                var emptyDescriptors = new NativeArray<int2>(0, Allocator.TempJob);
                return (default, emptyResults, emptyDescriptors);
            }

            int curveCount = _curvePaths.Count;
            int totalInputPoints = 0;
            int totalOutputPoints = 0;

            // 计算总点数
            for (int i = 0; i < curveCount; i++)
            {
                var path = _curvePaths[i];
                if (path != null && path.PathData != null)
                {
                    totalInputPoints += path.Count;
                    totalOutputPoints += path.CurveSamples;
                }
            }

            // 准备输入数据
            var allControlPoints = new NativeArray<float3>(totalInputPoints, Allocator.TempJob);
            var inputDescriptors = new NativeArray<int2>(curveCount, Allocator.TempJob);
            var outputDescriptors = new NativeArray<int2>(curveCount, Allocator.TempJob);
            var curveTypes = new NativeArray<CurveType>(curveCount, Allocator.TempJob);

            int currentInputIndex = 0;
            int currentOutputIndex = 0;

            for (int i = 0; i < curveCount; i++)
            {
                var path = _curvePaths[i];
                if (path == null || path.PathData == null) continue;

                // 输入描述符：起始索引和点数
                inputDescriptors[i] = new int2(currentInputIndex, path.Count);
                
                // 填充控制点
                for (int j = 0; j < path.Count; j++)
                {
                    allControlPoints[currentInputIndex + j] = path.PathData.Points[j];
                }
                currentInputIndex += path.Count;

                // 输出描述符：起始索引和采样数
                outputDescriptors[i] = new int2(currentOutputIndex, path.CurveSamples);
                currentOutputIndex += path.CurveSamples;

                // 曲线类型
                curveTypes[i] = path.PathData.CurveType;
            }

            // 准备输出数组
            var results = new NativeArray<float3>(totalOutputPoints, Allocator.TempJob);

            // 创建并调度Job
            var job = new MultiCurveSampleJob
            {
                AllControlPoints = allControlPoints,
                InputDescriptors = inputDescriptors,
                OutputDescriptors = outputDescriptors,
                CurveTypes = curveTypes,
                Results = results
            };

            var handle = job.Schedule(curveCount, 1);

            // 释放临时数据
            handle = allControlPoints.Dispose(handle);
            handle = inputDescriptors.Dispose(handle);
            handle = curveTypes.Dispose(handle);

            return (handle, results, outputDescriptors);
        }

        /// <summary>
        /// 使用Job系统批量采样所有曲线（同步）
        /// </summary>
        /// <returns>采样结果数组和每条曲线的描述符（需要手动Dispose）</returns>
        public (NativeArray<float3> results, NativeArray<int2> descriptors) SampleAllCurvesSync()
        {
            var (handle, results, descriptors) = SampleAllCurvesAsync();
            handle.Complete();
            return (results, descriptors);
        }

        /// <summary>
        /// 使用Job系统批量采样所有曲线并转换为List数组（同步）
        /// </summary>
        /// <returns>每条曲线的采样点列表数组</returns>
        public List<Vector3>[] SampleAllCurvesToLists()
        {
            var (results, descriptors) = SampleAllCurvesSync();
            
            var lists = new List<Vector3>[_curvePaths.Count];
            
            for (int i = 0; i < descriptors.Length; i++)
            {
                int2 desc = descriptors[i];
                int start = desc.x;
                int count = desc.y;

                lists[i] = new List<Vector3>(count);
                for (int j = 0; j < count; j++)
                {
                    lists[i].Add(results[start + j]);
                }
            }

            results.Dispose();
            descriptors.Dispose();

            return lists;
        }

        /// <summary>
        /// 获取指定索引曲线的采样结果
        /// </summary>
        /// <param name="curveIndex">曲线索引</param>
        /// <param name="allResults">所有曲线的采样结果</param>
        /// <param name="descriptors">描述符数组</param>
        /// <returns>该曲线的采样点列表</returns>
        public List<Vector3> GetCurveSamples(int curveIndex, NativeArray<float3> allResults, NativeArray<int2> descriptors)
        {
            if (curveIndex < 0 || curveIndex >= descriptors.Length)
                return new List<Vector3>();

            int2 desc = descriptors[curveIndex];
            int start = desc.x;
            int count = desc.y;

            var list = new List<Vector3>(count);
            for (int i = 0; i < count; i++)
            {
            list.Add(allResults[start + i]);
            }

            return list;
        }
    }
}
