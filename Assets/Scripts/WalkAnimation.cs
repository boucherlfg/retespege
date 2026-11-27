using UnityEngine;

/// <summary>
/// Reusable procedural walk animation: wobbles the visual's Z rotation while moving and
/// flips the sprite to face the direction of horizontal movement.
/// Works on any entity - velocity is measured from the transform's movement, so it doesn't
/// depend on A*, rigidbodies or any particular movement script.
/// </summary>
public class WalkAnimation : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Transform that gets rotated. Defaults to the SpriteRenderer's transform.")]
    [SerializeField] private Transform visual;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Wobble")]
    [Tooltip("Maximum Z rotation in degrees (each side).")]
    [SerializeField] private float amplitude = 8f;
    [Tooltip("Full wobble cycles per second.")]
    [SerializeField] private float frequency = 3f;
    [Tooltip("Speed (units/sec) at which the wobble reaches full amplitude. 0 = always full amplitude.")]
    [SerializeField] private float fullAmplitudeSpeed = 3f;
    [Tooltip("How fast (degrees/sec) the rotation settles back to 0 when stopping.")]
    [SerializeField] private float settleSpeed = 120f;

    [Header("Facing")]
    [Tooltip("Tick if the source sprite faces left instead of right.")]
    [SerializeField] private bool spriteFacesLeft;
    [Tooltip("Minimum horizontal speed required to change facing (avoids flickering).")]
    [SerializeField] private float flipDeadZone = 0.05f;

    [Header("Movement detection")]
    [Tooltip("Speed (units/sec) below which the entity counts as standing still.")]
    [SerializeField] private float minMoveSpeed = 0.05f;

    private Vector3 lastPosition;
    private float phase;
    private float angle;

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

    private void OnEnable()
    {
        lastPosition = transform.position;
    }

    // LateUpdate so movement scripts (e.g. AIPath) have already moved the entity this frame.
    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 velocity = (transform.position - lastPosition) / dt;
        lastPosition = transform.position;

        float speed = velocity.magnitude;
        bool moving = speed > minMoveSpeed;

        // Flip to face horizontal movement.
        if (spriteRenderer && Mathf.Abs(velocity.x) > flipDeadZone)
            spriteRenderer.flipX = (velocity.x < 0f) != spriteFacesLeft;

        // Z-rotation oscillation.
        if (moving)
        {
            float strength = fullAmplitudeSpeed > 0f ? Mathf.Clamp01(speed / fullAmplitudeSpeed) : 1f;
            phase += dt * frequency * Mathf.PI * 2f;
            angle = Mathf.Sin(phase) * amplitude * strength;
        }
        else
        {
            phase = 0f;
            angle = Mathf.MoveTowards(angle, 0f, settleSpeed * dt);
        }

        if (visual)
            visual.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
