using System;
using UnityEngine;

/// <summary>
/// Reusable procedural hit reaction: flashes the sprite a colour, shakes it (Z rotation) and, if the
/// visual is a child object, knocks it back briefly. Call <see cref="Play"/> on anything that gets hit.
/// Runs after WalkAnimation, so the shake is added on top of the walk wobble.
/// </summary>
[DefaultExecutionOrder(100)]
public class HitAnimation : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Transform that gets shaken. Defaults to the SpriteRenderer's transform.")]
    [SerializeField] private Transform visual;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Timing")]
    [SerializeField] private float duration = 0.3f;

    [Header("Flash")]
    [SerializeField] private Color flashColor = new(1f, 0.35f, 0.35f, 1f);
    [Tooltip("Fraction of the duration the flash holds at full colour before fading.")]
    [Range(0f, 1f)] [SerializeField] private float flashHold = 0.25f;

    [Header("Shake")]
    [Tooltip("Z rotation in degrees at the start of the hit.")]
    [SerializeField] private float shakeDegrees = 14f;
    [Tooltip("Shake oscillations per second.")]
    [SerializeField] private float shakeFrequency = 18f;

    [Header("Knockback")]
    [Tooltip("Distance in units pushed away from the hit. Only used when the visual is a child object.")]
    [SerializeField] private float knockbackDistance = 0.15f;

    /// <summary>Raised when the animation has fully finished.</summary>
    public event Action OnFinished;

    public bool IsPlaying { get; private set; }

    private Color baseColor = Color.white;
    private Vector3 baseLocalPosition;
    private Vector2 pushDirection = Vector2.zero;
    private float time;

    private void Reset()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer) visual = spriteRenderer.transform;
    }

    private void Awake()
    {
        if (!spriteRenderer) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (!visual && spriteRenderer) visual = spriteRenderer.transform;
    }

    /// <summary>Play the reaction. <paramref name="hitDirection"/> is the direction the blow travels (knockback direction); zero = no knockback.</summary>
    public void Play(Vector2 hitDirection = default)
    {
        if (!visual || !spriteRenderer) return;

        if (!IsPlaying)
        {
            baseColor = spriteRenderer.color;
            baseLocalPosition = visual.localPosition;
        }

        pushDirection = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : Vector2.zero;
        time = 0f;
        IsPlaying = true;
    }

    /// <summary>Play the reaction for a hit coming from a world position (pushes away from it).</summary>
    public void PlayFrom(Vector2 attackerWorldPosition) => Play((Vector2)transform.position - attackerWorldPosition);

    private void LateUpdate()
    {
        if (!IsPlaying) return;

        time += Time.deltaTime;
        var t = Mathf.Clamp01(time / Mathf.Max(duration, 0.0001f));
        var decay = 1f - t;

        // Flash: hold, then fade back to the original colour.
        var fade = t <= flashHold ? 0f : (t - flashHold) / Mathf.Max(1f - flashHold, 0.0001f);
        spriteRenderer.color = Color.Lerp(flashColor, baseColor, fade);

        // Shake: decaying oscillation added to whatever rotation other animations set this frame.
        VisualRotationBlend.Add(visual, Quaternion.Euler(0f, 0f, Mathf.Sin(time * shakeFrequency * Mathf.PI * 2f) * shakeDegrees * decay));

        // Knockback: quick push then ease back.
        if (visual != transform)
            visual.localPosition = baseLocalPosition + (Vector3)(pushDirection * (knockbackDistance * Mathf.Sin(t * Mathf.PI)));

        if (t >= 1f)
            Finish();
    }

    private void Finish()
    {
        Restore();
        OnFinished?.Invoke();
    }

    private void Restore()
    {
        IsPlaying = false;
        if (spriteRenderer) spriteRenderer.color = baseColor;
        if (visual && visual != transform) visual.localPosition = baseLocalPosition;
    }

    private void OnDisable()
    {
        if (IsPlaying)
        {
            if (visual) VisualRotationBlend.Release(visual);
            Restore();
        }
    }

    [ContextMenu("Test: Hit From Left")]
    private void TestFromLeft() => Play(Vector2.right);

    [ContextMenu("Test: Hit From Right")]
    private void TestFromRight() => Play(Vector2.left);
}
