using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lets several procedural animations (attack, hit, ...) add Z-rotation on top of a transform without
/// accumulating. Works whether or not another script (e.g. WalkAnimation) resets the rotation each frame.
/// </summary>
public static class VisualRotationBlend
{
    private class State
    {
        public int frame = -1;
        public Quaternion baseRotation;
        public Quaternion extra = Quaternion.identity;
        public Quaternion lastFinal;
        public Quaternion lastExtra = Quaternion.identity;
    }

    private static readonly Dictionary<Transform, State> States = new();

    /// <summary>Adds <paramref name="extra"/> on top of the transform's current rotation for this frame.</summary>
    public static void Add(Transform target, Quaternion extra)
    {
        if (!States.TryGetValue(target, out var s))
            States[target] = s = new State();

        if (s.frame != Time.frameCount)
        {
            // New frame: figure out the un-animated rotation.
            var current = target.localRotation;
            s.baseRotation = Quaternion.Angle(current, s.lastFinal) < 0.001f
                ? current * Quaternion.Inverse(s.lastExtra) // nobody reset it: undo what we added last frame
                : current;                                  // something (e.g. WalkAnimation) set it fresh
            s.extra = Quaternion.identity;
            s.frame = Time.frameCount;
        }

        s.extra *= extra;
        var final = s.baseRotation * s.extra;
        target.localRotation = final;
        s.lastFinal = final;
        s.lastExtra = s.extra;
    }

    /// <summary>Call when an animation stops contributing, so nothing stale remains.</summary>
    public static void Release(Transform target)
    {
        if (target == null || !States.TryGetValue(target, out var s)) return;
        if (s.frame >= 0 && Quaternion.Angle(target.localRotation, s.lastFinal) < 0.001f)
            target.localRotation = target.localRotation * Quaternion.Inverse(s.lastExtra);
        States.Remove(target);
    }
}
