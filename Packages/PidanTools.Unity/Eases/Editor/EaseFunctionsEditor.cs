using UnityEngine;
using UnityEditor;
using PidanTools.Unity.Eases.Runtime;

namespace PidanTools.Unity.Eases.Editor
{
    /// <summary>
    /// Editor专用的Ease函数工具类，用于生成高质量的AnimationCurve
    /// </summary>
    public static class EaseFunctionsEditor
    {
        private const int CurveSampleCount = 50;
        
        /// <summary>
        /// 使用AnimationUtility创建更精确的AnimationCurve（Editor专用）
        /// </summary>
        public static AnimationCurve CreateCurveWithAnimationUtility(Ease ease)
        {
            Keyframe[] keyframes = new Keyframe[CurveSampleCount];
            
            for (int i = 0; i < CurveSampleCount; i++)
            {
                float t = i / (float)(CurveSampleCount - 1);
                float value = EaseFunctions.EvaluateEase(ease, t);
                keyframes[i] = new Keyframe(t, value);
            }
            
            AnimationCurve curve = new AnimationCurve(keyframes);
            
            // 使用AnimationUtility设置所有关键帧为Linear模式
            for (int i = 0; i < curve.keys.Length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            
            return curve;
        }
    }
}
