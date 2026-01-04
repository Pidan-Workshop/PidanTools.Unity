namespace PidanTools.Unity.Eases.Runtime
{
    public enum Ease
    {
        Linear,              // 线性速度曲线

        // Quad (二次方) - 温和的加速/减速
        InQuad,          // 二次方缓入
        OutQuad,         // 二次方缓出
        InOutQuad,       // 二次方缓入缓出

        // Cubic (三次方) - 中等的加速/减速
        InCubic,         // 三次方缓入
        OutCubic,        // 三次方缓出
        InOutCubic,      // 三次方缓入缓出

        // Quart (四次方) - 较强的加速/减速
        InQuart,         // 四次方缓入
        OutQuart,        // 四次方缓出
        InOutQuart,      // 四次方缓入缓出

        // Quint (五次方) - 很强的加速/减速
        InQuint,         // 五次方缓入
        OutQuint,        // 五次方缓出
        InOutQuint,      // 五次方缓入缓出

        // Sine (正弦) - 平滑的加速/减速
        InSine,          // 正弦缓入
        OutSine,         // 正弦缓出
        InOutSine,       // 正弦缓入缓出

        // Expo (指数) - 非常强的加速/减速
        InExpo,          // 指数缓入
        OutExpo,         // 指数缓出
        InOutExpo,       // 指数缓入缓出

        // Circ (圆形) - 快速的加速/减速
        InCirc,          // 圆形缓入
        OutCirc,         // 圆形缓出
        InOutCirc,       // 圆形缓入缓出

        // Back (回退) - 超出后回弹
        InBack,          // 回退缓入
        OutBack,         // 回退缓出
        InOutBack,       // 回退缓入缓出

        // Elastic (弹性) - 弹簧效果
        InElastic,       // 弹性缓入
        OutElastic,      // 弹性缓出
        InOutElastic,    // 弹性缓入缓出

        // Bounce (弹跳) - 弹跳效果
        InBounce,        // 弹跳缓入
        OutBounce,       // 弹跳缓出
        InOutBounce      // 弹跳缓入缓出
    }
}