using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(PonyoMovement2D), typeof(Rigidbody2D), typeof(Collider2D))]
public sealed class Level2IntroController : MonoBehaviour
{
    public enum IntroPhase { Underwater, WaterExit, Landing, Run }

    [SerializeField] private Level2IntroSettings settings = new();
    [SerializeField] private Transform waterSpawnPoint;
    [SerializeField] private Transform waterSurfacePoint;
    [SerializeField] private Transform landingPoint;
    [SerializeField] private Transform cameraTarget;
    [SerializeField] private CameraFollow2D[] cameras;
    [SerializeField] private Animator animator;
    [SerializeField] private ParticleSystem bubbles;
    [SerializeField] private ParticleSystem splash;
    [SerializeField] private ParticleSystem droplets;
    [SerializeField] private ParticleSystem foamRing;
    [SerializeField] private ParticleSystem residualDroplets;
    [SerializeField] private LayerMask groundMask = ~(1 << 2);

    private PonyoMovement2D movement;
    private Rigidbody2D body;
    private Collider2D playerCollider;
    private float elapsed;
    private float halfHeight;
    private bool savedSimulated, savedMovementEnabled, savedComponentEnabled, savedRootMotion;
    private Vector3 initialCameraTarget;
    private Vector3 start, landing;
    private Vector3 resumeVelocity;

    public bool IsPlaying { get; private set; }
    public bool HasStarted { get; private set; }
    public bool HasCompleted { get; private set; }
    public bool HasSurfaced { get; private set; }
    public IntroPhase Phase { get; private set; }
    public float Elapsed => elapsed;
    public float TotalDuration => settings.underwaterDuration + settings.jumpDuration + settings.landingDuration + settings.runBlendDuration;
    public Transform WaterSpawnPoint => waterSpawnPoint;
    public Transform WaterSurfacePoint => waterSurfacePoint;
    public Transform LandingPoint => landingPoint;

    private void Start()
    {
        HasStarted = true;
        if (!settings.playOnStart) return;
        if (waterSpawnPoint == null || waterSurfacePoint == null || landingPoint == null)
        { Debug.LogError("Level 2 intro requires WaterSpawnPoint, WaterSurfacePoint and LandingPoint.", this); return; }
        movement = GetComponent<PonyoMovement2D>();
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        halfHeight = playerCollider.bounds.extents.y;
        initialCameraTarget = transform.position;
        start = waterSpawnPoint.position;
        landing = landingPoint.position;
        savedSimulated = body.simulated;
        savedMovementEnabled = movement.MovementEnabled;
        savedComponentEnabled = movement.enabled;
        movement.SetMovementEnabled(false);
        movement.enabled = false;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0;
        body.simulated = false;
        if (animator != null) { savedRootMotion = animator.applyRootMotion; animator.applyRootMotion = false; }
        IsPlaying = true;
        SetPosition(start);
        SetPhase(IntroPhase.Underwater);
        UpdateCameraTarget();
        if (cameras != null)
            foreach (var follow in cameras) if (follow != null) follow.SetTemporaryTarget(cameraTarget);
        if (bubbles != null)
        { bubbles.transform.position = waterSurfacePoint.position - Vector3.up * .14f; bubbles.Play(true); }
    }

    private void Update()
    {
        if (!IsPlaying) return;
        elapsed = Mathf.Min(TotalDuration, elapsed + Time.deltaTime);
        float flightStart = settings.underwaterDuration;
        float touchDown = flightStart + settings.jumpDuration;
        float runStart = touchDown + settings.landingDuration;
        Vector3 position;
        if (elapsed < flightStart) position = start;
        else if (elapsed < touchDown)
        {
            if (Phase != IntroPhase.WaterExit) SetPhase(IntroPhase.WaterExit);
            float t = Mathf.Clamp01((elapsed - flightStart) / settings.jumpDuration);
            position = Vector3.Lerp(start, landing, Mathf.SmoothStep(0, 1, t));
            // Parabolic vertical arc; eased horizontal progress stops naturally at touchdown.
            position.y = Mathf.Lerp(start.y, landing.y, t) + 4f * settings.jumpHeight * t * (1f - t);
        }
        else
        {
            if (Phase == IntroPhase.WaterExit || Phase == IntroPhase.Underwater) SetPhase(IntroPhase.Landing);
            position = landing;
            if (elapsed >= runStart)
            {
                if (Phase != IntroPhase.Run) SetPhase(IntroPhase.Run);
                float u = Mathf.Clamp01((elapsed - runStart) / settings.runBlendDuration);
                // Integral of smoothstep: horizontal speed starts at zero and ends at RunSpeed.
                position.x += movement.RunSpeed * settings.runBlendDuration * (u*u*u - .5f*u*u*u*u);
                position.y = GroundedCentre(position.x, landing.y);
                float slope = (GroundedCentre(position.x + .02f, position.y) - position.y) / .02f;
                resumeVelocity = new Vector3(movement.RunSpeed, slope * movement.RunSpeed, 0);
            }
        }
        SetPosition(position);
        if (!HasSurfaced && elapsed >= flightStart && position.y + halfHeight >= waterSurfacePoint.position.y)
            Surface();
        UpdateCameraTarget();
        if (elapsed >= TotalDuration) Complete();
    }

    private float GroundedCentre(float x, float fallback)
    {
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, fallback + 2f), Vector2.down, 5f, groundMask);
        return hit.collider != null ? hit.point.y + halfHeight + .01f : fallback;
    }

    private void SetPosition(Vector3 position)
    {
        body.position = position;
        transform.position = position;
        if (residualDroplets != null) residualDroplets.transform.position = position;
    }

    private void Surface()
    {
        HasSurfaced = true;
        StopEmission(bubbles);
        foreach (var effect in new[] { splash, droplets, foamRing })
            if (effect != null)
            {
                effect.transform.position = waterSurfacePoint.position + (effect == foamRing ? Vector3.up * .05f : Vector3.zero);
                effect.Play(true);
            }
        if (residualDroplets != null) residualDroplets.Play(true);
    }

    private void SetPhase(IntroPhase phase)
    {
        Phase = phase;
        if (phase == IntroPhase.Landing) StopEmission(residualDroplets);
        if (animator == null || animator.runtimeAnimatorController == null) return;
        int state = Animator.StringToHash("Base Layer." + phase);
        if (animator.HasState(0, state)) animator.CrossFadeInFixedTime(state, .04f, 0);
    }

    private void UpdateCameraTarget()
    {
        if (cameraTarget == null) return;
        float t = Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(.01f, TotalDuration));
        // Never follow the underwater dip or the arc's apex. At handback this
        // proxy and the real player coincide, preserving both camera offsets.
        cameraTarget.position = new Vector3(transform.position.x,
            Mathf.Lerp(initialCameraTarget.y, transform.position.y, t), transform.position.z);
        if (elapsed < settings.underwaterDuration + settings.jumpDuration)
            cameraTarget.position = new Vector3(transform.position.x, Mathf.Lerp(initialCameraTarget.y, landing.y, t), transform.position.z);
    }

    private void Complete()
    {
        HasCompleted = true;
        RestoreControl();
        body.linearVelocity = resumeVelocity;
        movement.ResumeAfterIntro();
    }

    public void CancelIntro()
    {
        if (!IsPlaying) return;
        SetPhase(IntroPhase.Run);
        RestoreControl();
        foreach (var effect in new[] { bubbles, splash, droplets, foamRing, residualDroplets })
            if (effect != null) effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void RestoreControl()
    {
        IsPlaying = false;
        Physics2D.SyncTransforms();
        body.simulated = savedSimulated;
        movement.enabled = savedComponentEnabled;
        movement.SetMovementEnabled(savedMovementEnabled);
        movement.ResetForRespawn();
        if (animator != null) animator.applyRootMotion = savedRootMotion;
        if (cameras != null) foreach (var follow in cameras) if (follow != null) follow.SetTemporaryTarget(null);
        StopEmission(bubbles); StopEmission(residualDroplets);
    }

    private static void StopEmission(ParticleSystem effect)
    { if (effect != null) effect.Stop(true, ParticleSystemStopBehavior.StopEmitting); }

    private void OnDisable() => CancelIntro();

    private void OnValidate()
    {
        settings.underwaterDuration = Mathf.Max(.01f, settings.underwaterDuration);
        settings.jumpDuration = Mathf.Max(.01f, settings.jumpDuration);
        settings.landingDuration = Mathf.Max(0, settings.landingDuration);
        settings.runBlendDuration = Mathf.Max(.01f, settings.runBlendDuration);
        settings.jumpHeight = Mathf.Max(0, settings.jumpHeight);
    }

    private void OnDrawGizmosSelected()
    {
        if (waterSpawnPoint == null || landingPoint == null) return;
        Gizmos.color = Color.cyan;
        Vector3 previous = waterSpawnPoint.position;
        for (int i = 1; i <= 30; i++)
        {
            float t = i / 30f;
            Vector3 p = Vector3.Lerp(waterSpawnPoint.position, landingPoint.position, Mathf.SmoothStep(0, 1, t));
            p.y = Mathf.Lerp(waterSpawnPoint.position.y, landingPoint.position.y, t) + 4 * settings.jumpHeight * t * (1-t);
            Gizmos.DrawLine(previous, p); previous = p;
        }
    }
}
