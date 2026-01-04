using UnityEngine;
using UnityEditor;

namespace CurveUtility
{
    /// <summary>
    /// CurvePathGroup的自定义Inspector编辑器
    /// 提供添加子路径和Scene视图绘制功能
    /// </summary>
    [CustomEditor(typeof(CurvePathGroup))]
    public class CurvePathGroupInspector : UnityEditor.Editor
    {
        private CurvePathGroup curvePathGroup;
        private CurvePath selectedCurvePath;
        
        // 预览动画状态
        private bool isPreviewPlaying = false;
        private float[] previewProgresses; // 每条曲线的进度
        private double lastEditorTime = 0;

        void OnEnable()
        {
            curvePathGroup = (CurvePathGroup)target;
            lastEditorTime = EditorApplication.timeSinceStartup;
            
            // 注册Scene视图回调
            SceneView.duringSceneGui += OnSceneGUICallback;
            EditorApplication.update += OnEditorUpdate;
        }

        void OnDisable()
        {
            // 取消注册Scene视图回调
            SceneView.duringSceneGui -= OnSceneGUICallback;
            EditorApplication.update -= OnEditorUpdate;
        }

        /// <summary>
        /// Editor Update - 更新所有曲线的预览动画
        /// </summary>
        void OnEditorUpdate()
        {
            if (curvePathGroup == null || !isPreviewPlaying)
                return;

            var curvePaths = curvePathGroup.GetCurvePaths();
            if (curvePaths == null || curvePaths.Count == 0)
                return;

            // 初始化进度数组
            if (previewProgresses == null || previewProgresses.Length != curvePaths.Count)
            {
                previewProgresses = new float[curvePaths.Count];
            }

            // 计算时间增量
            double currentTime = EditorApplication.timeSinceStartup;
            float deltaTime = (float)(currentTime - lastEditorTime);
            lastEditorTime = currentTime;

            // 更新每条曲线的进度
            for (int i = 0; i < curvePaths.Count; i++)
            {
                var curvePath = curvePaths[i];
                if (curvePath == null || curvePath.PathData == null || curvePath.PathData.Points.Count < 2)
                    continue;

                // 计算曲线长度
                float length = CalculateCurveLength(curvePath);
                if (length <= 0) continue;

                // 根据速度更新进度
                float speed = curvePath.PathData.Speed;
                float progressDelta = (speed * deltaTime) / length;
                previewProgresses[i] += progressDelta;

                // 循环播放
                if (previewProgresses[i] > 1f)
                    previewProgresses[i] -= Mathf.Floor(previewProgresses[i]);
            }

            // 重绘Scene视图
            SceneView.RepaintAll();
        }

        /// <summary>
        /// 计算曲线总长度（近似）
        /// </summary>
        float CalculateCurveLength(CurvePath curvePath)
        {
            if (curvePath.PathData == null || curvePath.PathData.Points.Count < 2)
                return 0f;

            float length = 0f;
            int samples = 100;
            Vector3 prevPoint = curvePath.GetPointOnCurveByType(0);

            for (int i = 1; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector3 currentPoint = curvePath.GetPointOnCurveByType(t);
                length += Vector3.Distance(prevPoint, currentPoint);
                prevPoint = currentPoint;
            }

            return length;
        }

        /// <summary>
        /// 自定义Inspector界面
        /// </summary>
        public override void OnInspectorGUI()
        {
            // 绘制默认Inspector
            DrawDefaultInspector();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("CurvePath Management", EditorStyles.boldLabel);

            // 添加CurvePath按钮
            if (GUILayout.Button("Add New CurvePath", GUILayout.Height(30)))
            {
                AddNewCurvePath();
            }

            // 显示当前子路径数量
            var curvePaths = curvePathGroup.GetCurvePaths();
            EditorGUILayout.HelpBox($"Current CurvePath Count: {curvePaths.Count}", MessageType.Info);

            // 显示当前选中的曲线
            if (selectedCurvePath != null)
            {
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Selected Curve:", EditorStyles.boldLabel);
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.ObjectField(selectedCurvePath, typeof(CurvePath), true);
                EditorGUI.EndDisabledGroup();
                
                if (GUILayout.Button("Focus Selected in Hierarchy"))
                {
                    Selection.activeGameObject = selectedCurvePath.gameObject;
                    EditorGUIUtility.PingObject(selectedCurvePath.gameObject);
                }
            }

            // 预览动画控制
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Preview All Curves", EditorStyles.boldLabel);
            
            if (curvePaths.Count == 0)
            {
                EditorGUILayout.HelpBox("No CurvePaths to preview", MessageType.Info);
            }
            else
            {
                int validCurves = 0;
                foreach (var cp in curvePaths)
                {
                    if (cp != null && cp.PathData != null && cp.PathData.Points.Count >= 2)
                        validCurves++;
                }

                EditorGUILayout.HelpBox($"Valid curves for preview: {validCurves}/{curvePaths.Count}", MessageType.Info);

                if (validCurves > 0)
                {
                    EditorGUILayout.BeginHorizontal();
                    
                    // 播放/暂停按钮
                    if (GUILayout.Button(isPreviewPlaying ? "⏸ Pause Preview" : "▶ Play Preview", GUILayout.Height(30)))
                    {
                        isPreviewPlaying = !isPreviewPlaying;
                        if (isPreviewPlaying)
                        {
                            lastEditorTime = EditorApplication.timeSinceStartup;
                            // 初始化进度数组
                            if (previewProgresses == null || previewProgresses.Length != curvePaths.Count)
                            {
                                previewProgresses = new float[curvePaths.Count];
                            }
                        }
                        SceneView.RepaintAll();
                    }
                    
                    // 停止按钮
                    if (GUILayout.Button("⏹ Stop", GUILayout.Height(30)))
                    {
                        isPreviewPlaying = false;
                        previewProgresses = new float[curvePaths.Count];
                        SceneView.RepaintAll();
                    }
                    
                    EditorGUILayout.EndHorizontal();

                    if (isPreviewPlaying)
                    {
                        EditorGUILayout.HelpBox("Preview animation is running in Scene view", MessageType.Info);
                    }
                }
            }
        }

        /// <summary>
        /// 添加新的CurvePath子对象
        /// </summary>
        private void AddNewCurvePath()
        {
            Undo.RecordObject(curvePathGroup, "Add CurvePath");

            // 创建新的子GameObject
            GameObject newCurvePathObj = new GameObject($"CurvePath_{curvePathGroup.GetCurvePaths().Count + 1}");
            Undo.RegisterCreatedObjectUndo(newCurvePathObj, "Add CurvePath");

            // 设置父对象
            newCurvePathObj.transform.SetParent(curvePathGroup.transform);
            newCurvePathObj.transform.localPosition = Vector3.zero;
            newCurvePathObj.transform.localRotation = Quaternion.identity;
            newCurvePathObj.transform.localScale = Vector3.one;

            // 添加CurvePath组件
            CurvePath curvePath = newCurvePathObj.AddComponent<CurvePath>();

            // CurvePathData是普通C#类，会在CurvePath组件中自动序列化
            // 不需要手动创建或保存为资源文件

            // 将新创建的CurvePath添加到列表
            curvePathGroup.AddCurvePath(curvePath);

            EditorUtility.SetDirty(curvePathGroup);
            Selection.activeGameObject = newCurvePathObj;

            Debug.Log($"Added new CurvePath: {newCurvePathObj.name}");
        }

        /// <summary>
        /// Scene视图GUI处理 - 绘制所有子CurvePath的曲线
        /// </summary>
        void OnSceneGUICallback(SceneView sceneView)
        {
            if (curvePathGroup == null)
                return;

            var curvePaths = curvePathGroup.GetCurvePaths();
            if (curvePaths == null || curvePaths.Count == 0)
                return;

            Event e = Event.current;

            // 初始化进度数组
            if (previewProgresses == null || previewProgresses.Length != curvePaths.Count)
            {
                previewProgresses = new float[curvePaths.Count];
            }

            // 遍历所有子CurvePath并绘制曲线
            for (int i = 0; i < curvePaths.Count; i++)
            {
                var curvePath = curvePaths[i];
                if (curvePath == null || curvePath.PathData == null)
                    continue;

                var pathData = curvePath.PathData;
                if (pathData.Points.Count < 2)
                    continue;

                // 绘制平滑曲线
                int sampleCount = curvePath.CurveSamples;
                Vector3[] curvePoints = new Vector3[sampleCount];

                for (int j = 0; j < sampleCount; j++)
                {
                    float t = j / (float)(sampleCount - 1);
                    curvePoints[j] = curvePath.GetPointOnCurveByType(t);
                }

                // 使用Handles绘制平滑曲线（不同颜色以区分不同路径）
                Color curveColor = GetCurveColorForIndex(i);
                
                // 如果是选中的曲线，使用更亮的颜色和更粗的线条
                if (curvePath == selectedCurvePath)
                {
                    Handles.color = Color.white;
                    Handles.DrawAAPolyLine(5f, curvePoints);
                }
                
                Handles.color = curveColor;
                Handles.DrawAAPolyLine(3f, curvePoints);

                // 检测点击选择曲线
                if (e.type == EventType.MouseDown && e.button == 0 && !e.control && !e.shift && !e.alt)
                {
                    if (IsPointNearCurve(e.mousePosition, curvePoints, 10f))
                    {
                        selectedCurvePath = curvePath;
                        // 在Hierarchy中选中对应的GameObject
                        Selection.activeGameObject = curvePath.gameObject;
                        EditorGUIUtility.PingObject(curvePath.gameObject);
                        Repaint();
                        e.Use();
                    }
                }

                // 绘制曲线标签
                Vector3 labelPos = curvePoints[curvePoints.Length / 2];
                Handles.Label(labelPos, $"Curve {i}", EditorStyles.whiteBoldLabel);

                // 如果预览播放中，绘制预览图标
                if (isPreviewPlaying && pathData.Points.Count >= 2)
                {
                    float progress = previewProgresses[i];
                    Vector3 previewPosition = curvePath.GetPointOnCurveByType(progress);

                    // 计算朝向（切线方向）
                    float tangentDelta = 0.01f;
                    float t1 = Mathf.Max(0, progress - tangentDelta);
                    float t2 = Mathf.Min(1, progress + tangentDelta);
                    Vector3 tangent = ((Vector3)curvePath.GetPointOnCurveByType(t2) - (Vector3)curvePath.GetPointOnCurveByType(t1)).normalized;
                    Quaternion rotation = tangent != Vector3.zero ? Quaternion.LookRotation(tangent) : Quaternion.identity;

                    // 获取预览图标和大小
                    Texture2D previewIcon = curvePath.PreviewIcon;
                    float iconSize = curvePath.PreviewIconSize;

                    if (previewIcon != null)
                    {
                        // 使用Handles.Label绘制图片（居中对齐）
                        GUIStyle iconStyle = new GUIStyle();
                        iconStyle.fixedWidth = iconSize * 64;
                        iconStyle.fixedHeight = iconSize * 64;
                        iconStyle.normal.background = previewIcon;
                        iconStyle.alignment = TextAnchor.MiddleCenter;
                        Handles.Label(previewPosition, GUIContent.none, iconStyle);
                    }
                    else
                    {
                        // 绘制球体表示预览位置
                        Handles.color = curveColor;
                        Handles.SphereHandleCap(0, previewPosition, Quaternion.identity, 0.3f * iconSize, EventType.Repaint);
                    }

                    // 绘制方向箭头
                    Handles.color = Color.cyan;
                    Handles.ArrowHandleCap(0, previewPosition, rotation, 0.8f * iconSize, EventType.Repaint);

                    // 显示进度信息
                    Handles.Label(previewPosition + Vector3.up * (iconSize + 0.5f), 
                        $"C{i}: {progress:F2}", 
                        EditorStyles.whiteBoldLabel);
                }
            }

            // 在Scene视图显示操作提示
            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(10, 10, 250, 150));
            GUILayout.BeginVertical("box");
            GUILayout.Label("CurvePathGroup Controls:", EditorStyles.boldLabel);
            GUILayout.Label("• Click on curve to select");
            GUILayout.Label($"• Selected: {(selectedCurvePath != null ? selectedCurvePath.name : "None")}");
            
            GUILayout.Space(5);
            string statusText = isPreviewPlaying ? "▶ Preview Playing" : "⏸ Preview Paused";
            GUILayout.Label(statusText, EditorStyles.miniLabel);
            
            GUILayout.EndVertical();
            GUILayout.EndArea();
            Handles.EndGUI();
        }

        /// <summary>
        /// 检查鼠标位置是否靠近曲线
        /// </summary>
        bool IsPointNearCurve(Vector2 mousePosition, Vector3[] curvePoints, float threshold)
        {
            for (int i = 0; i < curvePoints.Length - 1; i++)
            {
                Vector2 p1 = HandleUtility.WorldToGUIPoint(curvePoints[i]);
                Vector2 p2 = HandleUtility.WorldToGUIPoint(curvePoints[i + 1]);

                float distance = HandleUtility.DistancePointToLineSegment(mousePosition, p1, p2);
                if (distance < threshold)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// 根据索引获取不同的曲线颜色（用于区分多条路径）
        /// </summary>
        private Color GetCurveColorForIndex(int index)
        {
            Color[] colors = new Color[]
            {
                Color.green,
                Color.cyan,
                Color.yellow,
                Color.magenta,
                new Color(1f, 0.5f, 0f), // Orange
                new Color(0.5f, 0f, 1f), // Purple
                new Color(0f, 1f, 0.5f), // Mint
                new Color(1f, 0f, 0.5f)  // Pink
            };

            return colors[index % colors.Length];
        }
    }
}
