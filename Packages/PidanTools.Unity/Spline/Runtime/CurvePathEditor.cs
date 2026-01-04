#if UNITY_EDITOR

using UnityEngine;
using UnityEditor;

namespace CurveUtility
{
    /// <summary>
    /// MonoBehaviour组件：在Scene视图中绘制曲线Gizmo
    /// 支持Catmull-Rom和Bezier两种曲线类型
    /// 使用Handles API提供更清晰的视觉效果
    /// </summary>
    public partial class CurvePath
    {
        [Header("预览设置（仅编辑器）")]
        [SerializeField]
        [Tooltip("预览图片（用于Scene视图中模拟移动）")]
        private Texture2D _previewIcon;

        [SerializeField]
        [Tooltip("预览图片大小（Scene视图中显示的尺寸）")]
        [Range(0.1f, 5f)]
        private float _previewIconSize = 1f;

        /// <summary>
        /// 获取预览图标
        /// </summary>
        public Texture2D PreviewIcon => _previewIcon;

        /// <summary>
        /// 获取预览图标大小
        /// </summary>
        public float PreviewIconSize => _previewIconSize;

        [Header("Gizmo设置")]
        [SerializeField]
        [Tooltip("是否显示Gizmo")]
        private bool _showGizmos = true;

        [SerializeField]
        [Tooltip("起点颜色")]
        private Color _startPointColor = Color.green;

        [SerializeField]
        [Tooltip("终点颜色")]
        private Color _endPointColor = Color.red;

        [SerializeField]
        [Tooltip("控制点颜色")]
        private Color _controlPointColor = Color.yellow;

        [SerializeField]
        [Tooltip("控制点半径")]
        private float _pointRadius = 0.2f;

        [SerializeField]
        [Tooltip("直线段颜色")]
        private Color _lineColor = Color.yellow;

        [SerializeField]
        [Tooltip("平滑曲线颜色")]
        private Color _curveColor = Color.green;

        [SerializeField]
        [Tooltip("曲线线宽（仅在Editor Scene视图中有效）")]
        [Range(1f, 10f)]
        private float _curveLineWidth = 3f;

        [SerializeField]
        [Tooltip("显示控制点的坐标轴")]
        private bool _showPointAxes = false;

        [SerializeField]
        [Tooltip("显示控制点直线段")]
        private bool _showControlLines = true;

        /// <summary>
        /// 使用Handles API绘制
        /// </summary>
        void DrawWithHandles(bool selected)
        {
            int pointCount = PathData.Points.Count;

            // 1. 绘制控制点
            for (int i = 0; i < pointCount; i++)
            {
                Vector3 point = PathData.Points[i];
                Color pointColor;
                float size;

                if (i == 0)
                {
                    pointColor = _startPointColor;
                    size = _pointRadius * 1.2f;
                }
                else if (i == pointCount - 1)
                {
                    pointColor = _endPointColor;
                    size = _pointRadius * 1.2f;
                }
                else
                {
                    pointColor = _controlPointColor;
                    size = _pointRadius * 0.8f;
                }

                Handles.color = pointColor;
                DrawPointHandle(point, size);

                // 绘制点的序号标签
                if (selected)
                {
                    Handles.Label(point + Vector3.up * (size + 0.1f), i.ToString(),
                        new GUIStyle() { normal = new GUIStyleState() { textColor = Color.white } });
                }
            }

            if (PathData.Points.Count < 2)
                return;

            // 2. 绘制控制点之间的直线段（可选）
            if (_showControlLines)
            {
                Handles.color = _lineColor;
                for (int i = 0; i < PathData.Points.Count - 1; i++)
                {
                    Handles.DrawDottedLine(PathData.Points[i], PathData.Points[i + 1], 3f);
                }
            }

            // 3. 绘制平滑曲线
            if (PathData.Points.Count >= 2)
            {
                Handles.color = _curveColor;

                Vector3[] curvePoints = new Vector3[_curveSamples];
                for (int i = 0; i < _curveSamples; i++)
                {
                    float t = i / (float)(_curveSamples - 1);
                    curvePoints[i] = GetPointOnCurveByType(t);
                }

                // 使用 Handles.DrawAAPolyLine 绘制抗锯齿折线（更清晰）
                Handles.DrawAAPolyLine(_curveLineWidth, curvePoints);
            }
        }

        /// <summary>
        /// 根据样式绘制单个控制点
        /// </summary>
        void DrawPointHandle(Vector3 position, float size)
        {
            Handles.DrawSolidDisc(position, Camera.current.transform.forward, size);
        }

        /// <summary>
        /// 使用传统Gizmos绘制（后备方案）
        /// </summary>
        void DrawWithGizmos()
        {
            int pointCount = PathData.Points.Count;

            // 绘制控制点
            for (int i = 0; i < pointCount; i++)
            {
                Vector3 point = PathData.Points[i];

                if (i == 0)
                {
                    Gizmos.color = _startPointColor;
                    Gizmos.DrawSphere(point, _pointRadius * 1.2f);
                }
                else if (i == pointCount - 1)
                {
                    Gizmos.color = _endPointColor;
                    Gizmos.DrawSphere(point, _pointRadius * 1.2f);
                }
                else
                {
                    Gizmos.color = _controlPointColor;
                    Gizmos.DrawSphere(point, _pointRadius * 0.8f);
                }
            }

            if (PathData.Points.Count < 2)
                return;

            // 绘制控制线
            if (_showControlLines)
            {
                Gizmos.color = _lineColor;
                for (int i = 0; i < PathData.Points.Count - 1; i++)
                {
                    Gizmos.DrawLine(PathData.Points[i], PathData.Points[i + 1]);
                }
            }

            // 绘制曲线
            if (PathData.Points.Count >= 2)
            {
                Vector3[] curvePoints = new Vector3[_curveSamples];
                for (int i = 0; i < _curveSamples; i++)
                {
                    float t = i / (float)(_curveSamples - 1);
                    curvePoints[i] = GetPointOnCurveByType(t);
                }

                Gizmos.color = _curveColor;
                for (int i = 0; i < curvePoints.Length - 1; i++)
                {
                    Gizmos.DrawLine(curvePoints[i], curvePoints[i + 1]);
                }
            }
        }

        /// <summary>
        /// 绘制选中时的Gizmo（高亮显示，带序号标签）
        /// </summary>
        void OnDrawGizmosSelected()
        {
            if (!_showGizmos || PathData == null || PathData.Points.Count == 0)
                return;

            DrawWithHandles(true);

            // 绘制高亮外圈
            int pointCount = PathData.Points.Count;
            for (int i = 0; i < pointCount; i++)
            {
                Vector3 point = PathData.Points[i];
                Handles.color = new Color(1, 1, 1, 0.3f);
                Handles.DrawWireDisc(point, Camera.current.transform.forward, _pointRadius * 1.5f);
            }
        }
    }
}

#endif