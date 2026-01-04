using UnityEngine;
using Unity.Jobs;
using Unity.Collections;
using Unity.Mathematics;
using System.Collections.Generic;

namespace CurveUtility
{
    /// <summary>
    /// 曲线Job系统使用示例
    /// </summary>
    public class CurveJobExample : MonoBehaviour
    {
        [Header("单条曲线测试")]
        [SerializeField] private CurvePath singleCurve;
        
        [Header("多条曲线测试")]
        [SerializeField] private CurvePathGroup curveGroup;

        [Header("可视化")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private Color singleCurveColor = Color.green;
        [SerializeField] private Color multiCurveColor = Color.cyan;

        private List<Vector3> cachedSingleCurvePoints;
        private List<Vector3>[] cachedMultiCurvePoints;

        private void Start()
        {
            TestSingleCurveJob();
            TestMultiCurveJob();
        }

        /// <summary>
        /// 测试单条曲线Job - 异步版本
        /// </summary>
        public void TestSingleCurveJobAsync()
        {
            if (singleCurve == null) return;

            Debug.Log("开始异步采样单条曲线...");
            var (handle, results) = singleCurve.SampleCurveAsync();

            // 在其他线程完成Job
            handle.Complete();

            // 使用结果
            Debug.Log($"单条曲线采样完成，共{results.Length}个点");
            
            // 转换为Vector3列表用于后续使用
            cachedSingleCurvePoints = new List<Vector3>(results.Length);
            for (int i = 0; i < results.Length; i++)
            {
                cachedSingleCurvePoints.Add(results[i]);
            }

            // 记得释放NativeArray
            results.Dispose();
        }

        /// <summary>
        /// 测试单条曲线Job - 同步版本（更简单）
        /// </summary>
        public void TestSingleCurveJob()
        {
            if (singleCurve == null) return;

            Debug.Log("开始同步采样单条曲线...");
            
            // 直接获取List，无需手动管理NativeArray
            cachedSingleCurvePoints = singleCurve.SampleCurveToList();
            
            Debug.Log($"单条曲线采样完成，共{cachedSingleCurvePoints.Count}个点");
        }

        /// <summary>
        /// 测试多条曲线并行Job - 异步版本
        /// </summary>
        public void TestMultiCurveJobAsync()
        {
            if (curveGroup == null) return;

            Debug.Log("开始异步采样多条曲线...");
            var (handle, results, descriptors) = curveGroup.SampleAllCurvesAsync();

            // 完成Job
            handle.Complete();

            int curveCount = descriptors.Length;
            Debug.Log($"多条曲线采样完成，共{curveCount}条曲线");

            // 提取每条曲线的结果
            cachedMultiCurvePoints = new List<Vector3>[curveCount];
            for (int i = 0; i < curveCount; i++)
            {
                cachedMultiCurvePoints[i] = curveGroup.GetCurveSamples(i, results, descriptors);
                Debug.Log($"  曲线{i}: {cachedMultiCurvePoints[i].Count}个采样点");
            }

            // 释放资源
            results.Dispose();
            descriptors.Dispose();
        }

        /// <summary>
        /// 测试多条曲线并行Job - 同步版本（更简单）
        /// </summary>
        public void TestMultiCurveJob()
        {
            if (curveGroup == null) return;

            Debug.Log("开始同步采样多条曲线...");
            
            // 直接获取所有曲线的采样结果
            cachedMultiCurvePoints = curveGroup.SampleAllCurvesToLists();
            
            Debug.Log($"多条曲线采样完成，共{cachedMultiCurvePoints.Length}条曲线");
            for (int i = 0; i < cachedMultiCurvePoints.Length; i++)
            {
                Debug.Log($"  曲线{i}: {cachedMultiCurvePoints[i].Count}个采样点");
            }
        }

        /// <summary>
        /// 性能测试：比较单线程 vs Job系统
        /// </summary>
        [ContextMenu("性能测试")]
        public void PerformanceTest()
        {
            if (singleCurve == null) return;

            int iterations = 100;

            // 测试传统方法
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < iterations; i++)
            {
                var points = new List<Vector3>();
                for (int j = 0; j < singleCurve.CurveSamples; j++)
                {
                    float t = j / (float)(singleCurve.CurveSamples - 1);
                    points.Add(singleCurve.GetPointOnCurveByType(t));
                }
            }
            watch.Stop();
            Debug.Log($"传统方法 {iterations} 次: {watch.ElapsedMilliseconds}ms");

            // 测试Job系统
            watch.Restart();
            for (int i = 0; i < iterations; i++)
            {
                var result = singleCurve.SampleCurveSync();
                result.Dispose();
            }
            watch.Stop();
            Debug.Log($"Job系统 {iterations} 次: {watch.ElapsedMilliseconds}ms");
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos) return;

            // 绘制单条曲线
            if (cachedSingleCurvePoints != null && cachedSingleCurvePoints.Count > 1)
            {
                Gizmos.color = singleCurveColor;
                for (int i = 0; i < cachedSingleCurvePoints.Count - 1; i++)
                {
                    Gizmos.DrawLine(cachedSingleCurvePoints[i], cachedSingleCurvePoints[i + 1]);
                }

                // 绘制点
                foreach (var point in cachedSingleCurvePoints)
                {
                    Gizmos.DrawSphere(point, 0.05f);
                }
            }

            // 绘制多条曲线
            if (cachedMultiCurvePoints != null)
            {
                for (int curveIdx = 0; curveIdx < cachedMultiCurvePoints.Length; curveIdx++)
                {
                    var points = cachedMultiCurvePoints[curveIdx];
                    if (points == null || points.Count < 2) continue;

                    // 为每条曲线使用不同颜色
                    Gizmos.color = Color.HSVToRGB((curveIdx * 0.3f) % 1.0f, 0.8f, 0.9f);

                    for (int i = 0; i < points.Count - 1; i++)
                    {
                        Gizmos.DrawLine(points[i], points[i + 1]);
                    }

                    // 绘制点
                    foreach (var point in points)
                    {
                        Gizmos.DrawSphere(point, 0.03f);
                    }
                }
            }
        }
    }
}
