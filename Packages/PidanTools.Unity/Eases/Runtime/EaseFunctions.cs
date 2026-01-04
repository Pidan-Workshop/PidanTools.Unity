using UnityEngine;

namespace PidanTools.Unity.Eases.Runtime
{
    /// <summary>
    /// 提供各种Ease缓动函数，用于生成AnimationCurve
    /// 参考自Robert Penner的经典缓动函数
    /// </summary>
    public static class EaseFunctions
    {
        private const int CurveSampleCount = 50; // AnimationCurve采样点数量

        /// <summary>
        /// 根据Ease枚举创建对应的AnimationCurve
        /// </summary>
        public static AnimationCurve CreateCurve(Ease ease)
        {
            Keyframe[] keyframes = new Keyframe[CurveSampleCount];

            for (int i = 0; i < CurveSampleCount; i++)
            {
                float t = i / (float)(CurveSampleCount - 1);
                float value = EvaluateEase(ease, t);
                keyframes[i] = new Keyframe(t, value);
            }

            AnimationCurve curve = new AnimationCurve(keyframes);

            // 设置所有关键帧为Linear模式，避免自动平滑导致曲线失真
            for (int i = 0; i < curve.keys.Length; i++)
            {
                // 手动设置切线为线性模式
                Keyframe key = curve.keys[i];

                // 计算线性切线
                if (i > 0)
                {
                    float dx = curve.keys[i].time - curve.keys[i - 1].time;
                    float dy = curve.keys[i].value - curve.keys[i - 1].value;
                    key.inTangent = dy / dx;
                }

                if (i < curve.keys.Length - 1)
                {
                    float dx = curve.keys[i + 1].time - curve.keys[i].time;
                    float dy = curve.keys[i + 1].value - curve.keys[i].value;
                    key.outTangent = dy / dx;
                }

                curve.MoveKey(i, key);
            }

            return curve;
        }

        /// <summary>
        /// 计算指定Ease类型在参数t处的值
        /// </summary>
        public static float EvaluateEase(Ease curveType, float t)
        {
            t = Mathf.Clamp01(t);

            switch (curveType)
            {
                case Ease.Linear:
                    return t;

                // Quad (二次方)
                case Ease.InQuad:
                    return t * t;
                case Ease.OutQuad:
                    return t * (2 - t);
                case Ease.InOutQuad:
                    return t < 0.5f ? 2 * t * t : -1 + (4 - 2 * t) * t;

                // Cubic (三次方)
                case Ease.InCubic:
                    return t * t * t;
                case Ease.OutCubic:
                    return (--t) * t * t + 1;
                case Ease.InOutCubic:
                    return t < 0.5f ? 4 * t * t * t : (t - 1) * (2 * t - 2) * (2 * t - 2) + 1;

                // Quart (四次方)
                case Ease.InQuart:
                    return t * t * t * t;
                case Ease.OutQuart:
                    return 1 - (--t) * t * t * t;
                case Ease.InOutQuart:
                    return t < 0.5f ? 8 * t * t * t * t : 1 - 8 * (--t) * t * t * t;

                // Quint (五次方)
                case Ease.InQuint:
                    return t * t * t * t * t;
                case Ease.OutQuint:
                    return 1 + (--t) * t * t * t * t;
                case Ease.InOutQuint:
                    return t < 0.5f ? 16 * t * t * t * t * t : 1 + 16 * (--t) * t * t * t * t;

                // Sine (正弦)
                case Ease.InSine:
                    return 1 - Mathf.Cos(t * Mathf.PI * 0.5f);
                case Ease.OutSine:
                    return Mathf.Sin(t * Mathf.PI * 0.5f);
                case Ease.InOutSine:
                    return 0.5f * (1 - Mathf.Cos(t * Mathf.PI));

                // Expo (指数)
                case Ease.InExpo:
                    return t == 0 ? 0 : Mathf.Pow(2, 10 * (t - 1));
                case Ease.OutExpo:
                    return t == 1 ? 1 : 1 - Mathf.Pow(2, -10 * t);
                case Ease.InOutExpo:
                    if (t == 0) return 0;
                    if (t == 1) return 1;
                    return t < 0.5f
                        ? 0.5f * Mathf.Pow(2, 20 * t - 10)
                        : 1 - 0.5f * Mathf.Pow(2, -20 * t + 10);

                // Circ (圆形)
                case Ease.InCirc:
                    return 1 - Mathf.Sqrt(1 - t * t);
                case Ease.OutCirc:
                    return Mathf.Sqrt(1 - (--t) * t);
                case Ease.InOutCirc:
                    return t < 0.5f
                        ? 0.5f * (1 - Mathf.Sqrt(1 - 4 * t * t))
                        : 0.5f * (Mathf.Sqrt(1 - 4 * (t - 1) * (t - 1)) + 1);

                // Back (回退)
                case Ease.InBack:
                    {
                        const float c1 = 1.70158f;
                        const float c3 = c1 + 1;
                        return c3 * t * t * t - c1 * t * t;
                    }
                case Ease.OutBack:
                    {
                        const float c1 = 1.70158f;
                        const float c3 = c1 + 1;
                        return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
                    }
                case Ease.InOutBack:
                    {
                        const float c1 = 1.70158f;
                        const float c2 = c1 * 1.525f;
                        return t < 0.5f
                            ? (Mathf.Pow(2 * t, 2) * ((c2 + 1) * 2 * t - c2)) / 2
                            : (Mathf.Pow(2 * t - 2, 2) * ((c2 + 1) * (t * 2 - 2) + c2) + 2) / 2;
                    }

                // Elastic (弹性)
                case Ease.InElastic:
                    {
                        if (t == 0) return 0;
                        if (t == 1) return 1;
                        const float c4 = (2 * Mathf.PI) / 3;
                        return -Mathf.Pow(2, 10 * t - 10) * Mathf.Sin((t * 10 - 10.75f) * c4);
                    }
                case Ease.OutElastic:
                    {
                        if (t == 0) return 0;
                        if (t == 1) return 1;
                        const float c4 = (2 * Mathf.PI) / 3;
                        return Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * c4) + 1;
                    }
                case Ease.InOutElastic:
                    {
                        if (t == 0) return 0;
                        if (t == 1) return 1;
                        const float c5 = (2 * Mathf.PI) / 4.5f;
                        return t < 0.5f
                            ? -(Mathf.Pow(2, 20 * t - 10) * Mathf.Sin((20 * t - 11.125f) * c5)) / 2
                            : Mathf.Pow(2, -20 * t + 10) * Mathf.Sin((20 * t - 11.125f) * c5) / 2 + 1;
                    }

                // Bounce (弹跳)
                case Ease.InBounce:
                    return 1 - EaseOutBounce(1 - t);
                case Ease.OutBounce:
                    return EaseOutBounce(t);
                case Ease.InOutBounce:
                    return t < 0.5f
                        ? (1 - EaseOutBounce(1 - 2 * t)) / 2
                        : (1 + EaseOutBounce(2 * t - 1)) / 2;

                default:
                    return t;
            }
        }

        /// <summary>
        /// EaseOutBounce辅助函数
        /// </summary>
        private static float EaseOutBounce(float t)
        {
            const float n1 = 7.5625f;
            const float d1 = 2.75f;

            if (t < 1 / d1)
            {
                return n1 * t * t;
            }
            else if (t < 2 / d1)
            {
                return n1 * (t -= 1.5f / d1) * t + 0.75f;
            }
            else if (t < 2.5 / d1)
            {
                return n1 * (t -= 2.25f / d1) * t + 0.9375f;
            }
            else
            {
                return n1 * (t -= 2.625f / d1) * t + 0.984375f;
            }
        }
    }
}
