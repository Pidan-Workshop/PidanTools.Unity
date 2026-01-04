using UnityEngine;
using UnityEditor;
using Unity.Mathematics;
using Unity.Collections;
using Unity.Jobs;

namespace CurveUtility
{
    /// <summary>
    /// CurvePathEditor的自定义Inspector编辑器
    /// 实现Scene视图中的交互编辑功能
    /// </summary>
    [CustomEditor(typeof(CurvePath))]
    public class CurvePathEditorInspector : UnityEditor.Editor
    {
        private CurvePath curveEditor;
        private Transform transform;
        private int selectedPointIndex = -1;

        // Preview animation state
        private float previewProgress = 0f;
        private double lastEditorTime = 0;
        private bool isPreviewPlaying = false; // 动画是否正在播放

        // SerializedProperty for Gizmo settings
        private SerializedProperty propShowGizmos;
        private SerializedProperty propStartPointColor;
        private SerializedProperty propEndPointColor;
        private SerializedProperty propControlPointColor;
        private SerializedProperty propPointRadius;
        private SerializedProperty propShowControlLines;
        private SerializedProperty propLineColor;
        private SerializedProperty propCurveColor;
        private SerializedProperty propCurveLineWidth;
        private SerializedProperty propShowPointAxes;
        private SerializedProperty propPathData;
        private SerializedProperty propCurveSamples;

        // Preview properties
        private SerializedProperty propPreviewIcon;
        private SerializedProperty propPreviewIconSize;

        private bool _showPreviewSprite = false;

        // Job缓存
        private Vector3[] cachedCurvePoints;
        private int cachedSampleCount = -1;
        private int cachedPointsHash = -1;

        void OnEnable()
        {
            curveEditor = (CurvePath)target;
            transform = curveEditor.transform;

            // Initialize SerializedProperties
            propShowGizmos = serializedObject.FindProperty("_showGizmos");
            propStartPointColor = serializedObject.FindProperty("_startPointColor");
            propEndPointColor = serializedObject.FindProperty("_endPointColor");
            propControlPointColor = serializedObject.FindProperty("_controlPointColor");
            propPointRadius = serializedObject.FindProperty("_pointRadius");
            propShowControlLines = serializedObject.FindProperty("_showControlLines");
            propLineColor = serializedObject.FindProperty("_lineColor");
            propCurveColor = serializedObject.FindProperty("_curveColor");
            propCurveLineWidth = serializedObject.FindProperty("_curveLineWidth");
            propShowPointAxes = serializedObject.FindProperty("_showPointAxes");
            propPathData = serializedObject.FindProperty("_pathData");
            propCurveSamples = serializedObject.FindProperty("_curveSamples");

            // Initialize preview properties
            propPreviewIcon = serializedObject.FindProperty("_previewIcon");
            propPreviewIconSize = serializedObject.FindProperty("_previewIconSize");

            // Initialize editor time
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
        /// 获取或更新缓存的曲线点（使用Job系统）
        /// </summary>
        private Vector3[] GetOrUpdateCachedCurvePoints(int sampleCount)
        {
            if (curveEditor == null || curveEditor.PathData == null || curveEditor.PathData.Points.Count < 2)
                return new Vector3[0];

            // 计算当前路径数据的哈希值
            int currentHash = GetPathDataHash();

            // 检查是否需要更新缓存
            bool needsUpdate = cachedCurvePoints == null ||
                              cachedSampleCount != sampleCount ||
                              cachedPointsHash != currentHash;

            if (needsUpdate)
            {
                // 使用Job系统计算曲线点
                var results = curveEditor.SampleCurveSync(sampleCount);

                // 转换为Vector3数组
                cachedCurvePoints = new Vector3[results.Length];
                for (int i = 0; i < results.Length; i++)
                {
                    cachedCurvePoints[i] = results[i];
                }

                // 释放NativeArray
                results.Dispose();

                // 更新缓存信息
                cachedSampleCount = sampleCount;
                cachedPointsHash = currentHash;
            }

            return cachedCurvePoints;
        }

        /// <summary>
        /// 计算路径数据的哈希值用于缓存验证
        /// </summary>
        private int GetPathDataHash()
        {
            if (curveEditor.PathData == null || curveEditor.PathData.Points.Count == 0)
                return 0;

            unchecked
            {
                int hash = 17;
                hash = hash * 31 + curveEditor.PathData.CurveType.GetHashCode();
                hash = hash * 31 + curveEditor.PathData.Points.Count;

                // 对所有点的哈希
                foreach (var point in curveEditor.PathData.Points)
                {
                    hash = hash * 31 + point.GetHashCode();
                }

                return hash;
            }
        }

        /// <summary>
        /// Editor Update - 用于更新预览动画
        /// </summary>
        void OnEditorUpdate()
        {
            if (curveEditor == null || !isPreviewPlaying || curveEditor.PathData == null || curveEditor.PathData.Points.Count < 2)
                return;

            // 计算时间增量
            double currentTime = EditorApplication.timeSinceStartup;
            float deltaTime = (float)(currentTime - lastEditorTime);
            lastEditorTime = currentTime;

            // 计算曲线总长度（近似）
            float totalLength = CalculateCurveLength();
            if (totalLength <= 0) return;

            // 根据速度更新进度
            float speed = curveEditor.PathData.Speed;
            float progressDelta = (speed * deltaTime) / totalLength;
            previewProgress += progressDelta;

            // 循环播放
            if (previewProgress > 1f)
                previewProgress -= Mathf.Floor(previewProgress);

            // 重绘Scene视图
            SceneView.RepaintAll();
        }

        /// <summary>
        /// 计算曲线总长度（近似）
        /// </summary>
        float CalculateCurveLength()
        {
            if (curveEditor.PathData == null || curveEditor.PathData.Points.Count < 2)
                return 0f;

            float length = 0f;
            int samples = 100;
            Vector3 prevPoint = curveEditor.GetPointOnCurveByType(0);

            for (int i = 1; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector3 currentPoint = curveEditor.GetPointOnCurveByType(t);
                length += Vector3.Distance(prevPoint, currentPoint);
                prevPoint = currentPoint;
            }

            return length;
        }

        /// <summary>
        /// Scene视图GUI处理
        /// </summary>
        void OnSceneGUICallback(SceneView sceneView)
        {
            if (curveEditor == null || curveEditor.PathData == null)
                return;
            CurvePathData pathData = curveEditor.PathData;
            Event e = Event.current;

            // Ctrl + 左键: 添加新控制点（Raycast到场景）
            if (e.type == EventType.MouseDown && e.button == 0 && e.control && !e.shift)
            {
                Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                RaycastHit hit;

                Vector3 worldPoint;
                if (Physics.Raycast(ray, out hit))
                {
                    worldPoint = hit.point;
                }
                else
                {
                    // 如果没有碰撞物体，在射线距离摄像机10单位处添加点
                    worldPoint = ray.GetPoint(10f);
                }

                Undo.RecordObject(curveEditor, "Add Point");
                pathData.AddPoint(worldPoint);
                EditorUtility.SetDirty(curveEditor);
                
                // 清除缓存，强制重新计算
                cachedPointsHash = -1;
                e.Use();
            }

            // Shift + 左键: 删除最近的控制点
            if (e.type == EventType.MouseDown && e.button == 0 && e.shift && !e.control)
            {
                int nearestIndex = FindNearestPoint(e.mousePosition);
                if (nearestIndex >= 0)
                {
                    Undo.RecordObject(curveEditor, "Remove Point");
                    pathData.RemovePoint(nearestIndex);
                    EditorUtility.SetDirty(curveEditor);
                    
                    // 清除缓存，强制重新计算
                    cachedPointsHash = -1;
                    e.Use();
                }
            }

            // 绘制平滑曲线（使用Job系统优化性能）
            if (pathData.Points.Count >= 2 && propShowGizmos.boolValue)
            {
                int sampleCount = propCurveSamples.intValue;
                Vector3[] curvePoints = GetOrUpdateCachedCurvePoints(sampleCount);

                // 使用Handles.DrawAAPolyLine绘制抗锯齿平滑曲线
                Handles.color = propCurveColor.colorValue;
                Handles.DrawAAPolyLine(propCurveLineWidth.floatValue, curvePoints);

                // 绘制控制点直线段（虚线，可选）
                if (propShowControlLines.boolValue)
                {
                    Color lineColor = propLineColor.colorValue;
                    Handles.color = new Color(lineColor.r, lineColor.g, lineColor.b, 0.5f);
                    for (int i = 0; i < pathData.Points.Count - 1; i++)
                    {
                        Handles.DrawDottedLine(pathData.Points[i], pathData.Points[i + 1], 4f);
                    }
                }
            }

            // 绘制并处理每个控制点的Position Handle
            Handles.color = Color.white;
            for (int i = 0; i < pathData.Points.Count; i++)
            {
                Vector3 worldPos = pathData.Points[i];

                // 显示点的索引标签
                Handles.Label(worldPos + Vector3.up * 0.3f, $"P{i}", EditorStyles.boldLabel);

                EditorGUI.BeginChangeCheck();

                // 绘制Position Handle
                if (propShowPointAxes.boolValue)
                {
                    Vector3 newWorldPos = Handles.PositionHandle(worldPos, Quaternion.identity);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(curveEditor, "Move Point");
                        pathData.Points[i] = newWorldPos;
                        EditorUtility.SetDirty(curveEditor);
                        
                        // 清除缓存，强制重新计算
                        cachedPointsHash = -1;
                    }
                }
                
                // 绘制可点击的按钮来选择点
                float handleSize = HandleUtility.GetHandleSize(worldPos) * 0.15f;
                if (Handles.Button(worldPos, Quaternion.identity, handleSize, handleSize, Handles.SphereHandleCap))
                {
                    selectedPointIndex = i;
                    Repaint();
                }
            }

            // 绘制预览图片（如果启用）
            if (propPreviewIcon.objectReferenceValue != null && pathData.Points.Count >= 2)
            {
                Vector3 previewPosition = curveEditor.GetPointOnCurveByType(previewProgress);
                
                // 计算朝向（切线方向）
                float tangentDelta = 0.01f;
                float t1 = Mathf.Max(0, previewProgress - tangentDelta);
                float t2 = Mathf.Min(1, previewProgress + tangentDelta);
                Vector3 tangent = math.normalize(curveEditor.GetPointOnCurveByType(t2) - curveEditor.GetPointOnCurveByType(t1));
                Quaternion rotation = tangent != Vector3.zero ? Quaternion.LookRotation(tangent) : Quaternion.identity;

                // 绘制图片图标
                Texture2D icon = propPreviewIcon.objectReferenceValue as Texture2D;
                float iconSize = propPreviewIconSize.floatValue;
                
                // 使用Handles.Label绘制图片（居中对齐）
                GUIStyle iconStyle = new GUIStyle();
                iconStyle.fixedWidth = iconSize * 64;
                iconStyle.fixedHeight = iconSize * 64;
                iconStyle.normal.background = icon;
                iconStyle.alignment = TextAnchor.MiddleCenter; // 设置为居中对齐
                
                Handles.Label(previewPosition, GUIContent.none, iconStyle);

                // 绘制方向指示器
                Handles.color = Color.cyan;
                Handles.ArrowHandleCap(0, previewPosition, rotation, iconSize * 1.5f, EventType.Repaint);

                // 显示进度信息
                Handles.Label(previewPosition + Vector3.up * (iconSize + 0.5f), 
                    $"进度: {previewProgress:F2}\n速度: {pathData.Speed:F1} u/s", 
                    EditorStyles.whiteBoldLabel);
            }

            // 在Scene视图显示操作提示
            Handles.BeginGUI();
            GUILayout.BeginVertical("box");
            GUILayout.Label("曲线编辑快捷键:", EditorStyles.boldLabel);
            GUILayout.Label("Ctrl + 左键: 添加控制点");
            GUILayout.Label("Shift + 左键: 删除控制点");
            GUILayout.Label("拖拽手柄: 移动控制点");
            

            GUILayout.Space(5);
                string statusText = "预览: ";
                if (propPreviewIcon.objectReferenceValue == null)
                    statusText += "未设置图片";
                else if (isPreviewPlaying)
                    statusText += "▶ 播放中";
                else
                    statusText += "⏸ 已暂停";
                    
                GUILayout.Label(statusText, EditorStyles.miniLabel);
                
                // 显示性能信息
                if (cachedCurvePoints != null)
                {
                    GUILayout.Space(3);
                    GUILayout.Label($"⚡ Job系统已缓存 {cachedCurvePoints.Length} 个采样点", EditorStyles.miniLabel);
                }

            GUILayout.EndVertical();
            Handles.EndGUI();

            // 重绘Scene视图
            SceneView.RepaintAll();
        }

        /// <summary>
        /// 查找鼠标位置最近的控制点索引
        /// </summary>
        /// <param name="mousePosition">鼠标屏幕坐标</param>
        /// <returns>最近点的索引，如果没有点返回-1</returns>
        int FindNearestPoint(Vector2 mousePosition)
        {
            if (curveEditor.PathData == null || curveEditor.PathData.Points.Count == 0)
                return -1;

            float minDistance = float.MaxValue;
            int nearestIndex = -1;

            for (int i = 0; i < curveEditor.PathData.Points.Count; i++)
            {
                Vector2 screenPos = HandleUtility.WorldToGUIPoint(curveEditor.PathData.Points[i]);
                float distance = Vector2.Distance(mousePosition, screenPos);

                if (distance < minDistance && distance < 50f) // 50像素范围内
                {
                    minDistance = distance;
                    nearestIndex = i;
                }
            }

            return nearestIndex;
        }

        /// <summary>
        /// 自定义Inspector UI
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // 绘制基本属性
            EditorGUILayout.PropertyField(propPathData, new GUIContent("曲线路径数据"));
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(propCurveSamples, new GUIContent("曲线采样点数量"));
            if (GUILayout.Button("🔄", GUILayout.Width(30)))
            {
                cachedPointsHash = -1; // 强制刷新缓存
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
            
            // 显示Job系统性能信息
            if (cachedCurvePoints != null)
            {
                EditorGUILayout.HelpBox($"⚡ Job系统缓存: {cachedCurvePoints.Length} 个采样点已缓存，编辑时自动更新", MessageType.Info);
            }

            // 预览设置
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("实时预览设置（仅编辑器）", EditorStyles.boldLabel);
            
           // EditorGUILayout.PropertyField(propEnablePreview, new GUIContent("启用预览动画"));
            
            //if (propEnablePreview.boolValue)
            //{
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(propPreviewIcon, new GUIContent("预览图片"));
                EditorGUILayout.PropertyField(propPreviewIconSize, new GUIContent("图片大小"));
                
                if (curveEditor.PathData != null)
                {
                    // 通过 SerializedProperty 编辑嵌套的 speed 字段
                    SerializedProperty speedProp = propPathData.FindPropertyRelative("speed");
                    if (speedProp != null)
                    {
                        EditorGUILayout.PropertyField(speedProp, new GUIContent("移动速度 (单位/秒)"));
                    }
                }
                
                if (propPreviewIcon.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox("请设置预览图片以查看动画效果", MessageType.Info);
                }
                else if (curveEditor.PathData == null || curveEditor.PathData.Points.Count < 2)
                {
                    EditorGUILayout.HelpBox("需要至少2个控制点才能预览动画", MessageType.Warning);
                }
                else
                {
                    EditorGUILayout.HelpBox(isPreviewPlaying ? "预览动画正在Scene视图中运行" : "点击播放按钮开始预览", MessageType.Info);
                    
                    // 动画控制按钮
                    EditorGUILayout.BeginHorizontal();
                    
                    // 播放/暂停按钮
                    if (GUILayout.Button(isPreviewPlaying ? "⏸ 暂停" : "▶ 播放", GUILayout.Height(30)))
                    {
                        isPreviewPlaying = !isPreviewPlaying;
                        if (isPreviewPlaying)
                        {
                            lastEditorTime = EditorApplication.timeSinceStartup;
                        }
                        SceneView.RepaintAll();
                    }
                    
                    // 停止按钮
                    if (GUILayout.Button("⏹ 停止", GUILayout.Height(30)))
                    {
                        isPreviewPlaying = false;
                        previewProgress = 0f;
                        SceneView.RepaintAll();
                    }
                    
                    EditorGUILayout.EndHorizontal();
                    
                    // 显示当前进度
                    EditorGUILayout.Space();
        
        
                }
                EditorGUI.indentLevel--;
            //}

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Gizmo显示设置", EditorStyles.boldLabel);

            // Gizmo显示设置
            EditorGUILayout.PropertyField(propStartPointColor, new GUIContent("起点颜色"));
            EditorGUILayout.PropertyField(propEndPointColor, new GUIContent("终点颜色"));
            EditorGUILayout.PropertyField(propControlPointColor, new GUIContent("控制点颜色"));
            EditorGUILayout.PropertyField(propPointRadius, new GUIContent("控制点半径"));
            EditorGUILayout.PropertyField(propLineColor, new GUIContent("直线段颜色"));
            EditorGUILayout.PropertyField(propCurveColor, new GUIContent("平滑曲线颜色"));
            EditorGUILayout.PropertyField(propCurveLineWidth, new GUIContent("曲线线宽"));
            EditorGUILayout.Space();

            // 快速切换按钮
            //EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(propShowGizmos.boolValue ? "隐藏曲线" : "显示曲线"))
            {
                propShowGizmos.boolValue = !propShowGizmos.boolValue;
                serializedObject.ApplyModifiedProperties();
                SceneView.RepaintAll();
            }
            if (GUILayout.Button(propShowPointAxes.boolValue ? "隐藏坐标控制" : "显示坐标控制"))
            {
                propShowPointAxes.boolValue = !propShowPointAxes.boolValue;
                serializedObject.ApplyModifiedProperties();
                SceneView.RepaintAll();
            }
            if (GUILayout.Button(propShowControlLines.boolValue ? "隐藏控制线" : "显示控制线"))
            {
                propShowControlLines.boolValue = !propShowControlLines.boolValue;
                serializedObject.ApplyModifiedProperties();
                SceneView.RepaintAll();
            }
           
            //EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("在Scene视图中编辑曲线:\n" +
                                   "• Ctrl + 左键添加点\n" +
                                   "• Shift + 左键删除点\n" +
                                   "• 拖拽手柄移动点", MessageType.Info);

            // 显示路径信息
            if (curveEditor.PathData != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("路径信息", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"控制点数量: {curveEditor.PathData.Points.Count}");

                if (selectedPointIndex >= 0 && selectedPointIndex < curveEditor.PathData.Points.Count)
                {
                    EditorGUILayout.LabelField($"选中点: P{selectedPointIndex}");
                    EditorGUILayout.LabelField($"局部坐标: {curveEditor.PathData.Points[selectedPointIndex]}");
                }

                // 添加清空按钮
                EditorGUILayout.Space();
                if (GUILayout.Button("清空所有控制点"))
                {
                    if (EditorUtility.DisplayDialog("确认清空", "确定要清空所有控制点吗？此操作可以撤销。", "确定", "取消"))
                    {
                        Undo.RecordObject(curveEditor, "Clear All Points");
                        curveEditor.PathData.Clear();
                        EditorUtility.SetDirty(curveEditor);
                        selectedPointIndex = -1;
                        
                        // 清除缓存
                        cachedPointsHash = -1;
                        cachedCurvePoints = null;
                    }
                }
            }
            else
            {
                EditorGUILayout.HelpBox("请分配一个CurvePath资源", MessageType.Warning);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
