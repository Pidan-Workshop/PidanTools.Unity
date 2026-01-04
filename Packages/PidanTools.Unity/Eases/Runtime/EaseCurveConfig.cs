using System.Collections.Generic;
using PidanTools.Unity.Eases.Runtime;
using UnityEngine;

public static class EaseCurveConfig
{
    private static Dictionary<Ease, AnimationCurve> _easeCurves = new();

    public static AnimationCurve GetCurve(Ease ease)
    {
        if (!_easeCurves.TryGetValue(ease, out AnimationCurve curve))
        {
            curve = EaseFunctions.CreateCurve(ease);
            _easeCurves.Add(ease, curve);
        }

        return curve;
    }
}