using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace CurveUtility
{
     /// <summary>
    /// 存储曲线路径的控制点数据（世界坐标系）
    /// 作为纯C#类，每个CurvePath组件拥有独立的数据实例
    /// </summary>
    [System.Serializable]
    public class CurvePathData
    {
        [SerializeField]
        [Tooltip("曲线类型")]
        public CurveType CurveType = CurveType.CatmullRom;

        [SerializeField]
        [Tooltip("沿曲线移动的速度（单位/秒）")]
        [Range(0.1f, 50f)]
        public float Speed = 5f;

        [SerializeField]
        public List<Vector3> Points = new List<Vector3>();

        //[SerializeField]
        //public SpeedCurve SpeedCurve = SpeedCurve.Linear;

        //[SerializeField]
        //public AnimationCurve SpeedCurve = AnimationCurve.Linear(0, 1, 1, 1);

        

        /// <summary>
        /// 添加控制点到路径末尾
        /// </summary>
        /// <param name="worldPoint">世界坐标系中的点位置</param>
        public void AddPoint(Vector3 worldPoint)
        {
            Points.Add(worldPoint);
        }

        /// <summary>
        /// 移除指定索引的控制点
        /// </summary>
        /// <param name="index">控制点索引</param>
        public void RemovePoint(int index)
        {
            if (index >= 0 && index < Points.Count)
            {
                Points.RemoveAt(index);
            }
        }

        /// <summary>
        /// 清空所有控制点
        /// </summary>
        public void Clear()
        {
            Points.Clear();
        }
    }
}
