using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace CurveUtility
{
    /// <summary>
    /// 曲线计算的全局静态方法集合
    /// 提供Catmull-Rom和Bezier曲线的各种插值算法
    /// </summary>
    public static class CurveFunctions
    {
        #region Catmull-Rom Curve

        /// <summary>
        /// Catmull-Rom曲线单点插值
        /// </summary>
        /// <param name="t">局部插值参数 [0, 1]（在两个点之间）</param>
        /// <param name="p0">前一个控制点</param>
        /// <param name="p1">起始控制点</param>
        /// <param name="p2">结束控制点</param>
        /// <param name="p3">后一个控制点</param>
        /// <returns>插值后的点</returns>
        public static float3 GetCatmullRomPoint(float t, float3 p0, float3 p1, float3 p2, float3 p3)
        {
            float t2 = t * t;
            float t3 = t2 * t;

            // 标准Catmull-Rom基函数
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        /// <summary>
        /// 获取Catmull-Rom曲线上指定参数t的点
        /// Catmull-Rom曲线经过所有控制点，提供平滑连接
        /// </summary>
        /// <param name="t">全局参数 [0, 1]</param>
        /// <param name="points">控制点列表</param>
        /// <returns>曲线上的点</returns>
        public static Vector3 GetPointOnCatmullRomCurve(float t, NativeArray<float3> points)
        {
            if (points == null || points.Length == 0)
                return Vector3.zero;

            if (points.Length == 1)
                return points[0];

            if (points.Length == 2)
                return math.lerp(points[0], points[1], t);

            t = math.clamp(t, 0f, 1f);
            int pointCount = points.Length;
            // 计算全局t在哪两个控制点之间
            float scaledT = t * (pointCount - 1);
            int p1Index = (int)math.floor(scaledT);
            int p2Index = p1Index + 1;

            // 边界处理
            if (p2Index >= pointCount)
            {
                p1Index = pointCount - 2;
                p2Index = pointCount - 1;
                scaledT = pointCount - 1;
            }

            float localT = scaledT - p1Index;

            // 获取4个控制点（处理边界重复）
            int p0Index = math.max(0, p1Index - 1);
            int p3Index = math.min(pointCount - 1, p2Index + 1);

            float3 p0 = points[p0Index];
            float3 p1 = points[p1Index];
            float3 p2 = points[p2Index];
            float3 p3 = points[p3Index];

            // 边界情况：首尾点重复以保证曲线经过端点
            if (p1Index == 0) p0 = p1;
            if (p2Index == pointCount - 1) p3 = p2;

            return GetCatmullRomPoint(localT, p0, p1, p2, p3);
        }

        #endregion

        #region Bezier Curve

        /// <summary>
        /// 二次贝塞尔插值（1个控制点）
        /// </summary>
        /// <param name="t">插值参数 [0, 1]</param>
        /// <param name="p0">起点</param>
        /// <param name="p1">控制点</param>
        /// <param name="p2">终点</param>
        /// <returns>插值后的点</returns>
        public static float3 GetQuadraticBezierPoint(float t, float3 p0, float3 p1, float3 p2)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;

            float3 p = uu * p0;       // (1-t)^2 * P0
            p += 2 * u * t * p1;       // 2(1-t) * t * P1
            p += tt * p2;              // t^2 * P2

            return p;
        }

        /// <summary>
        /// 三次贝塞尔插值计算单个点
        /// </summary>
        /// <param name="t">插值参数 [0, 1]</param>
        /// <param name="p0">起点</param>
        /// <param name="p1">控制点1</param>
        /// <param name="p2">控制点2</param>
        /// <param name="p3">终点</param>
        /// <returns>插值后的点</returns>
        public static float3 GetCubicBezierPoint(float t, float3 p0, float3 p1, float3 p2, float3 p3)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            float3 p = uuu * p0; // (1-t)^3 * P0
            p += 3 * uu * t * p1; // 3(1-t)^2 * t * P1
            p += 3 * u * tt * p2; // 3(1-t) * t^2 * P2
            p += ttt * p3;        // t^3 * P3

            return p;
        }

        /// <summary>
        /// De Casteljau算法：递归计算任意阶贝塞尔曲线上的点
        /// 适用于5个或更多控制点的情况
        /// </summary>
        /// <param name="t">插值参数 [0, 1]</param>
        /// <param name="points">所有控制点</param>
        /// <returns>曲线上的点</returns>
        public static float3 GetDeCasteljauPoint(float t, NativeArray<float3> points)
        {
            // 创建临时数组避免修改原始数据
            NativeArray<float3> tempPoints = new NativeArray<float3>(points.Length, Allocator.Temp);
            for (int i = 0; i < points.Length; i++)
            {
                tempPoints[i] = points[i];
            }

            // 递归插值直到只剩一个点
            int n = tempPoints.Length;
            for (int level = 1; level < n; level++)
            {
                for (int i = 0; i < n - level; i++)
                {
                    tempPoints[i] = math.lerp(tempPoints[i], tempPoints[i + 1], t);
                }
            }

            var result = tempPoints[0];
            tempPoints.Dispose();
            return result;
        }

        /// <summary>
        /// 获取Bezier曲线上指定参数t的点
        /// 标准Bezier：曲线只经过首尾两个端点，中间所有点都是控制点（不穿过）
        /// 2点：线性插值
        /// 3点：二次贝塞尔（1个控制点）
        /// 4点：三次贝塞尔（2个控制点）
        /// 5+点：使用De Casteljau算法计算任意阶贝塞尔曲线
        /// </summary>
        /// <param name="t">全局参数 [0, 1]</param>
        /// <param name="points">控制点列表</param>
        /// <returns>曲线上的点</returns>
        public static float3 GetPointOnBezierCurve(float t, NativeArray<float3> points)
        {
            if (points == null || points.Length == 0)
                return float3.zero;

            if (points.Length == 1)
                return points[0];

            t = math.clamp(t, 0f, 1f);
            int pointCount = points.Length;
            // 2个点：直接线性插值
            if (pointCount == 2)
            {
                return math.lerp(points[0], points[1], t);
            }

            // 3个点：二次贝塞尔（起点 + 1控制点 + 终点）
            if (pointCount == 3)
            {
                return GetQuadraticBezierPoint(t, points[0], points[1], points[2]);
            }

            // 4个点：三次贝塞尔（起点 + 2控制点 + 终点）
            if (pointCount == 4)
            {
                return GetCubicBezierPoint(t, points[0], points[1], points[2], points[3]);
            }

            // 5个或更多点：使用De Casteljau算法计算高阶贝塞尔曲线
            // 所有中间点都是控制点，曲线只经过首尾两点
            return GetDeCasteljauPoint(t, points);
        }

        #endregion
    }
}