using UnityEngine;

namespace PidanTools.Unity.Eases.Runtime
{
    /// <summary>
    /// SpeedCurve使用示例
    /// 展示如何在代码中使用各种Ease缓动函数
    /// </summary>
    public class EaseExample : MonoBehaviour
    {
        [Header("测试参数")]
        [Range(0f, 1f)]
        [Tooltip("测试参数t (0到1)")]
        public float testT = 0.5f;

        [Tooltip("要测试的曲线类型")]
        public Ease curveType = Ease.OutBounce;

        [Header("运行时测试")]
        [Tooltip("自动播放测试")]
        public bool autoPlay = false;

        [Range(0.1f, 5f)]
        [Tooltip("播放速度")]
        public float playSpeed = 1f;

        [Header("可视化")]
        [Tooltip("显示当前值")]
        public bool showDebugValue = true;

        [Tooltip("测试对象（可选）")]
        public Transform testObject;

        [Tooltip("移动范围")]
        public float moveRange = 5f;

        private float currentT = 0f;
        private AnimationCurve cachedCurve;
        private Ease cachedCurveType;

        void Start()
        {
            // 缓存AnimationCurve避免重复创建
            cachedCurve = EaseFunctions.CreateCurve(curveType);
            cachedCurveType = curveType;
        }

        void Update()
        {
            // 如果曲线类型改变，重新生成
            if (cachedCurveType != curveType)
            {
                cachedCurve = EaseFunctions.CreateCurve(curveType);
                cachedCurveType = curveType;
                Debug.Log($"[SpeedCurve] 切换到: {curveType}");
            }

            // 自动播放模式
            if (autoPlay)
            {
                currentT += Time.deltaTime * playSpeed;
                if (currentT > 1f)
                {
                    currentT = 0f;
                }
                testT = currentT;
            }

            // 计算当前Ease值
            float easedValue = cachedCurve.Evaluate(testT);

            // 显示调试信息
            if (showDebugValue)
            {
                Debug.Log($"[SpeedCurve] t={testT:F3}, {curveType}={easedValue:F3}");
            }

            // 应用到测试对象
            if (testObject != null)
            {
                Vector3 startPos = transform.position - Vector3.right * moveRange * 0.5f;
                Vector3 endPos = transform.position + Vector3.right * moveRange * 0.5f;
                testObject.position = Vector3.Lerp(startPos, endPos, easedValue);
            }
        }

        void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;

            // 绘制移动范围
            if (testObject != null)
            {
                Vector3 startPos = transform.position - Vector3.right * moveRange * 0.5f;
                Vector3 endPos = transform.position + Vector3.right * moveRange * 0.5f;

                Gizmos.color = Color.gray;
                Gizmos.DrawLine(startPos, endPos);

                Gizmos.color = Color.green;
                Gizmos.DrawSphere(startPos, 0.1f);

                Gizmos.color = Color.red;
                Gizmos.DrawSphere(endPos, 0.1f);
            }
        }

        /// <summary>
        /// 示例：比较所有Ease类型
        /// </summary>
        [ContextMenu("Compare All Ease Types")]
        private void CompareAllEaseTypes()
        {
            Debug.Log("=== Speed Curve Comparison at t=0.5 ===");

            foreach (Ease type in System.Enum.GetValues(typeof(Ease)))
            {
                float value = EaseFunctions.EvaluateEase(type, 0.5f);
                Debug.Log($"{type,-20} : {value:F4}");
            }
        }

        /// <summary>
        /// 示例：测试边界值
        /// </summary>
        [ContextMenu("Test Boundary Values")]
        private void TestBoundaryValues()
        {
            Debug.Log($"=== Testing {curveType} Boundaries ===");

            float[] testPoints = { 0f, 0.25f, 0.5f, 0.75f, 1f };

            foreach (float t in testPoints)
            {
                float value = EaseFunctions.EvaluateEase(curveType, t);
                Debug.Log($"t={t:F2} -> value={value:F4}");
            }
        }
    }
}