using System;
using UnityEngine;

/// <summary>
/// Reusable procedural attack animation: wind-up, quick strike toward a direction, recovery.
/// Leans the visual (Z rotation), stretches it along the strike, and - only if the visual is a child
/// object - also lunges it forward. Call <see cref="Play"/> from any attack logic and use
/// <see cref="OnImpact"/> as the moment to apply damage.
/// Runs after WalkAnimation, so the lean is added on top of the walk wobble.
/// </summary>
[DefaultExecutionOrder(100)]
public class AttackAnimation : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Transform that gets animated. Defaults to the SpriteRenderer's transform.")]
    [SerializeField] private Transform visual;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Timing (seconds)")]
    [SerializeField] private float windUpTime = 0.12f;
    [SerializeField] private float strikeTime = 0.06f;
    [SerializeField] private float recoveryTime = 0.18f;

    [Header("Motion")]
    [Tooltip("Z rotation in degrees at the strike, leaning toward the target side.")]
    [SerializeField] private float leanDegrees = 20f;
    [Tooltip("How far the wind-up pulls back, relative to the strike (0-1).")]
    [SerializeField] private float windUpPullback = 0.35f;
    [Tooltip("Scale stretch at the strike (0.2 = 20% longer along X, shorter along Y).")]
    [SerializeField] private float stretch = 0.2f;
    [Tooltip("Lunge distance in units at the strike. Only used when the visual is a child object.")]
    [SerializeField] private float lungeDistance = 0.25f;

    [Header("Facing")]
    [SerializeField] private bool faceTarget = true;
    [Tooltip("Tick if the source sprite faces left instead of right.")]
    [SerializeField] private bool spriteFacesLeft;

    /// <summary>Raised once, at the peak of the strike. Apply damage here.</summary>
    public event Action OnImpact;
    /// <summary>Raised when the animation has fully finished.</summary>
    public event Action OnFinished;

    public bool IsPlaying { get; private set; }
    public float Duration => windUpTime + strikeTime + recoveryTime;

    private Vector3 baseScale;
    private Vector3 baseLocalPosition;
    private Vector2 direction = Vector2.right;
    private float time;
    private bool impacted;

    private void Reset()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer) visual = spriteRenderer.transform;
    }

    private void Awake()
    {
        if (!spriteRenderer) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (!visual && spriteRenderer) visual = spriteRenderer.transform;
        if (visual) baseScale = visual.localScale;
    }

    /// <summary>Play the attack toward a direction (world space; only the x sign and angle matter in 2D).</summary>
    public void Play(Vector2 towards)
    {
        if (!visual) return;

        direction = towards.sqrMagnitude > 0.0001f ? towards.normalized : Vector2.right;
        if (faceTarget && spriteRenderer && Mathf.Abs(direction.x) > 0.01f)
            spriteRenderer.flipX = (direction.x < 0f) != spriteFacesLeft;

        if (!IsPlaying)
        {
            baseScale = visual.localScale;
            baseLocalPosition = visual.localPosition;
        }

        time = 0f;
        impacted = false;
        IsPlaying = true;
    }

    /// <summary>Play the attack toward a world position.</summary>
    public void PlayAt(Vector2 worldTarget) => Play(worldTarget - (Vector2)transform.position);

    private void LateUpdate()
    {
        if (!IsPlaying) return;

        time += Time.deltaTime;
        var strikeStart = windUpTime;
        var strikeEnd = windUpTime + strikeTime;

        // curve: 0 -> -pullback (wind-up) -> 1 (strike) -> 0 (recovery)
        float curve;
        if (time < strikeStart)
            curve = -windUpPullback * Smooth(time / Mathf.Max(windUpTime, 0.0001f));
        else if (time < strikeEnd)
            curve = Mathf.Lerp(-windUpPullback, 1f, Smooth((time - strikeStart) / Mathf.Max(strikeTime, 0.0001f)));
        else
            curve = Mathf.Lerp(1f, 0f, Smooth((time - strikeEnd) / Mathf.Max(recoveryTime, 0.0001f)));

        if (!impacted && time >= strikeEnd)
        {
            impacted = true;
            OnImpact?.Invoke();
        }

        var side = direction.x < 0f ? 1f : -1f; // lean toward the target side
        VisualRotationBlend.Add(visual, Quaternion.Euler(0f, 0f, side * leanDegrees * curve));

        var along = Mathf.Max(curve, 0f);
        visual.localScale = new Vector3(baseScale.x * (1f + stretch * curve), baseScale.y * (1f - stretch * 0.5f * along), baseScale.z);

        if (visual != transform)
            visual.localPosition = baseLocalPosition + (Vector3)(direction * (lungeDistance * curve));

        if (time >= Duration)
            Finish();
    }

    private void Finish()
    {
        IsPlaying = false;
        visual.localScale = baseScale;
        if (visual != transform) visual.localPosition = baseLocalPosition;
        OnFinished?.Invoke();
    }

    private void OnDisable()
    {
        if (IsPlaying && visual)
        {
            VisualRotationBlend.Release(visual);
            IsPlaying = false;
            visual.localScale = baseScale;
            if (visual != transform) visual.localPosition = baseLocalPosition;
        }
    }

    private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

    [ContextMenu("Test: Attack Right")]
    private void TestRight() => Play(Vector2.right);

    [ContextMenu("Test: Attack Left")]
    private void TestLeft() => Play(Vector2.left);
}
