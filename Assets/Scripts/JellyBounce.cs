using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class JellyBounce : MonoBehaviour
{
    [Header("Spring-Damper Settings")]
    [Tooltip("Higher values make the jelly snap back faster.")]
    public float stiffness = 140f;

    [Tooltip("Lower values make the ball jiggle longer after impacts.")]
    public float damping = 7.5f;

    [Header("Deformation Intensity")]
    [Tooltip("How much the ball squashes on landing or wall bounce.")]
    public float impactSquash = 0.085f;

    [Tooltip("How much the ball stretches vertically when jumping.")]
    public float jumpStretch = 0.32f;

    [Tooltip("How much the upper jelly wobbles from movement acceleration.")]
    public float inertiaWobble = 0.025f;

    [Tooltip("Maximum squash/stretch ratio to prevent mesh inversion.")]
    [Range(0.1f, 0.6f)]
    public float maxDeformation = 0.42f;

    private MeshFilter meshFilter;
    private Mesh runtimeMesh;
    private Vector3[] baseVertices;
    private Vector3[] deformedVertices;
    private Rigidbody rb;

    // 1D spring for volume-preserving squash/stretch along deformAxisWorld
    private Vector3 deformAxisWorld = Vector3.up;
    private float squashValue;
    private float squashVelocity;

    // 3D spring for secondary jelly wobble (shear/lag from acceleration)
    private Vector3 wobbleOffset;
    private Vector3 wobbleVelocity;
    private Vector3 previousLinearVelocity;

    void Start()
    {
        meshFilter = GetComponent<MeshFilter>();
        rb = GetComponent<Rigidbody>();

        if (meshFilter != null && meshFilter.sharedMesh != null)
        {
            runtimeMesh = Instantiate(meshFilter.sharedMesh);
            runtimeMesh.name = meshFilter.sharedMesh.name + " (JellyRuntime)";
            runtimeMesh.MarkDynamic();
            meshFilter.mesh = runtimeMesh;

            baseVertices = runtimeMesh.vertices;
            deformedVertices = new Vector3[baseVertices.Length];
        }

        if (rb != null)
        {
            previousLinearVelocity = rb.linearVelocity;
        }
    }

    void OnDestroy()
    {
        if (runtimeMesh != null)
        {
            Destroy(runtimeMesh);
        }
    }

    public void ApplyImpulseDeformation(Vector3 worldAxis, float amount)
    {
        if (worldAxis.sqrMagnitude < 0.0001f)
            return;

        deformAxisWorld = worldAxis.normalized;
        squashVelocity += amount * 18f;
        squashValue = Mathf.Clamp(squashValue + amount * 0.5f, -maxDeformation, maxDeformation);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.contactCount == 0)
            return;

        Vector3 normal = collision.GetContact(0).normal;
        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < 0.4f)
            return;

        float squashAmount = Mathf.Clamp(impactSpeed * impactSquash, 0.05f, maxDeformation);
        // Negative squash along contact normal flattens against the surface and bulges sideways
        ApplyImpulseDeformation(normal, -squashAmount);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        // Drive inertia wobble from Rigidbody acceleration
        if (rb != null)
        {
            Vector3 currentVel = rb.linearVelocity;
            Vector3 accel = (currentVel - previousLinearVelocity) / Mathf.Max(dt, 0.0001f);
            previousLinearVelocity = currentVel;

            // Clamp extreme collision spikes so wobble stays smooth
            accel = Vector3.ClampMagnitude(accel, 40f);
            wobbleVelocity -= accel * inertiaWobble;
        }

        // Integrate 1D squash/stretch damped spring
        float squashForce = -stiffness * squashValue - damping * squashVelocity;
        squashVelocity += squashForce * dt;
        squashValue = Mathf.Clamp(squashValue + squashVelocity * dt, -maxDeformation, maxDeformation);

        // Integrate 3D inertia wobble damped spring
        Vector3 wobbleForce = -stiffness * wobbleOffset - damping * wobbleVelocity;
        wobbleVelocity += wobbleForce * dt;
        wobbleOffset = Vector3.ClampMagnitude(wobbleOffset + wobbleVelocity * dt, maxDeformation * 0.7f);
    }

    void LateUpdate()
    {
        if (runtimeMesh == null || baseVertices == null)
            return;

        // Skip mesh rebuild when nearly at rest
        if (Mathf.Abs(squashValue) < 0.0005f && wobbleOffset.sqrMagnitude < 0.000001f)
            return;

        // Transform world-space deformation axis and wobble into current rotated local space
        Vector3 localAxis = transform.InverseTransformDirection(deformAxisWorld).normalized;
        Vector3 localWobble = transform.InverseTransformDirection(wobbleOffset);
        Vector3 localUp = transform.InverseTransformDirection(Vector3.up).normalized;

        // Volume-preserving squash & stretch factors: parallel * perp^2 = 1
        float parallelScale = Mathf.Clamp(1f + squashValue, 1f - maxDeformation, 1f + maxDeformation);
        float perpScale = 1f / Mathf.Sqrt(parallelScale);

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 v = baseVertices[i];

            // Decompose vertex into parallel and perpendicular components along impact/jump axis
            float along = Vector3.Dot(v, localAxis);
            Vector3 parallel = localAxis * along;
            Vector3 perp = v - parallel;

            Vector3 result = parallel * parallelScale + perp * perpScale;

            // Apply secondary jelly wobble stronger toward the top half of the sphere
            float heightFactor = Mathf.Clamp01(Vector3.Dot(v, localUp) + 0.5f);
            result += localWobble * heightFactor;

            deformedVertices[i] = result;
        }

        runtimeMesh.vertices = deformedVertices;
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
    }
}
