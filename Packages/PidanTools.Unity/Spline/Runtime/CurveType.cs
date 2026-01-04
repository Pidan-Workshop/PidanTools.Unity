namespace CurveUtility
{
    /// <summary>
    /// 曲线类型枚举
    /// </summary>
    public enum CurveType
    {
        CatmullRom,  // Catmull-Rom样条（经过所有控制点，自动平滑）
        Bezier       // 贝塞尔曲线（经过首尾点，中间点作为控制点）
    }
}