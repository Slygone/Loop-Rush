using Dreamteck.Splines;
using UnityEngine;

[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class Car : MonoBehaviour
{
    [Header("Spline")]
    [SerializeField] private SplineComputer spline;
    [SerializeField] private bool loopForward = true;

    [Header("Rolling")]
    [SerializeField, Min(0.1f)] private float lookAheadDistance = 6f;
    [SerializeField, Min(0f)] private float rollingTorque = 35f;
    [SerializeField, Min(0f)] private float maxSpeed = 22f;
    [SerializeField, Min(0f)] private float steeringSharpness = 8f;
    [SerializeField, Min(0f)] private float angularDamping = 1.5f;
    [SerializeField, Min(0f)] private float lateralGrip = 10f;
    [SerializeField, Min(0f)] private float cornerDriftForce = 6f;
    [SerializeField, Range(0f, 1f)] private float cornerGripLoss = 0.35f;

    [Header("Track")]
    [SerializeField, Min(0f)] private float centerPull = 45f;
    [SerializeField, Min(0f)] private float trackAdhesion = 25f;
    [SerializeField, Min(0f)] private float rideHeight = 0.05f;
    [SerializeField, Min(0.01f)] private float projectionWindow = 0.2f;

    [Header("Variation")]
    [SerializeField, Min(0f)] private float steeringJitter = 3f;
    [SerializeField, Min(0f)] private float torqueVariance = 0.15f;
    [SerializeField, Min(0.01f)] private float jitterFrequency = 1.75f;
    [SerializeField] private float randomSeed = 11.37f;
    private Rigidbody rb;
    private SphereCollider sphereCollider;
    private SplineSample projectedSample;
    private SplineSample targetSample;
    private double currentPercent;
    private bool initialized;

    private void Reset()
    {
        rb = GetComponent<Rigidbody>();
        sphereCollider = GetComponent<SphereCollider>();
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints = RigidbodyConstraints.None;
        sphereCollider.radius = 0.5f;
    }

    private void Awake()
    {
        EnsureReferences();
        ConfigurePhysicsBody();
        SnapToSpline();
    }

    private void OnValidate()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (sphereCollider == null)
        {
            sphereCollider = GetComponent<SphereCollider>();
        }

    }

    private void FixedUpdate()
    {
        if (spline == null)
        {
            return;
        }

        if (!initialized)
        {
            SnapToSpline();
        }

        UpdateSplineSamples();
        ApplyTrackForces();
        ApplyRollingTorque();
        ClampPlanarSpeed();
    }
    private void EnsureReferences()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (sphereCollider == null)
        {
            sphereCollider = GetComponent<SphereCollider>();
        }
    }

    private void ConfigurePhysicsBody()
    {
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints = RigidbodyConstraints.None;
    }

    private void SnapToSpline()
    {
        if (spline == null)
        {
            return;
        }

        projectedSample = spline.Project(transform.position);
        currentPercent = projectedSample.percent;
        targetSample = spline.Evaluate(currentPercent);
        Vector3 trackCenter = GetTrackCenter(projectedSample);
        transform.SetPositionAndRotation(
            trackCenter,
            Quaternion.LookRotation(targetSample.forward, projectedSample.up));
        rb.position = trackCenter;
        rb.rotation = transform.rotation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        initialized = true;
    }

    private void UpdateSplineSamples()
    {
        Vector3 projectionPoint = rb.position - (projectedSample.up * GetSurfaceOffset());
        if (spline.isClosed)
        {
            spline.Project(projectionPoint, ref projectedSample);
        }
        else
        {
            double from = Mathf.Clamp01((float)(currentPercent - projectionWindow));
            double to = Mathf.Clamp01((float)(currentPercent + projectionWindow));

            if (projectionWindow >= 0.5f || from >= to)
            {
                spline.Project(projectionPoint, ref projectedSample);
            }
            else
            {
                spline.Project(projectionPoint, ref projectedSample, from, to);
            }
        }

        currentPercent = projectedSample.percent;
        Spline.Direction direction = loopForward ? Spline.Direction.Forward : Spline.Direction.Backward;
        double targetPercent = spline.Travel(currentPercent, lookAheadDistance, direction);
        targetSample = spline.Evaluate(targetPercent);
    }

    private void ApplyTrackForces()
    {
        Vector3 trackCenter = GetTrackCenter(projectedSample);
        Vector3 centerOffset = trackCenter - rb.position;
        rb.AddForce(centerOffset * centerPull, ForceMode.Acceleration);
        rb.AddForce(-projectedSample.up * trackAdhesion, ForceMode.Acceleration);

        Vector3 planarVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, projectedSample.up);
        float speed01 = Mathf.Clamp01(planarVelocity.magnitude / Mathf.Max(maxSpeed, 0.01f));
        float turnAmount = GetTurnAmount();
        float gripScale = 1f - (Mathf.Abs(turnAmount) * cornerGripLoss * speed01);

        Vector3 tangentVelocity = Vector3.Project(rb.linearVelocity, targetSample.forward);
        Vector3 lateralVelocity = rb.linearVelocity - tangentVelocity;
        rb.AddForce(-lateralVelocity * lateralGrip * gripScale, ForceMode.Acceleration);

        Vector3 driftDirection = Vector3.Cross(projectedSample.up, targetSample.forward).normalized;
        rb.AddForce(driftDirection * turnAmount * cornerDriftForce * speed01, ForceMode.Acceleration);
    }

    private void ApplyRollingTorque()
    {
        Vector3 targetCenter = GetTrackCenter(targetSample);
        Vector3 toTarget = targetCenter - rb.position;
        Vector3 desiredForward = Vector3.ProjectOnPlane(toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : targetSample.forward, projectedSample.up).normalized;

        if (desiredForward.sqrMagnitude < 0.0001f)
        {
            desiredForward = targetSample.forward;
        }

        float speed01 = Mathf.Clamp01(Vector3.ProjectOnPlane(rb.linearVelocity, projectedSample.up).magnitude / Mathf.Max(maxSpeed, 0.01f));
        float jitter = GetNoiseSample(Time.time * jitterFrequency) * steeringJitter * speed01;
        desiredForward = Quaternion.AngleAxis(jitter, projectedSample.up) * desiredForward;

        Vector3 torqueAxis = Vector3.Cross(projectedSample.up, desiredForward).normalized;
        if (torqueAxis.sqrMagnitude > 0.0001f)
        {
            float torqueScale = 1f + (GetNoiseSample((Time.time * jitterFrequency) + 9.1f) * torqueVariance);
            rb.AddTorque(torqueAxis * rollingTorque * torqueScale, ForceMode.Acceleration);
        }

        Vector3 desiredAngularVelocity = torqueAxis * (maxSpeed / Mathf.Max(GetSphereRadius(), 0.001f));
        rb.angularVelocity = Vector3.Lerp(
            rb.angularVelocity,
            desiredAngularVelocity,
            1f - Mathf.Exp(-steeringSharpness * Time.fixedDeltaTime));

        rb.angularVelocity *= Mathf.Clamp01(1f - (angularDamping * Time.fixedDeltaTime));
    }

    private void ClampPlanarSpeed()
    {
        Vector3 upVelocity = Vector3.Project(rb.linearVelocity, projectedSample.up);
        Vector3 planarVelocity = rb.linearVelocity - upVelocity;

        if (planarVelocity.magnitude > maxSpeed)
        {
            planarVelocity = planarVelocity.normalized * maxSpeed;
            rb.linearVelocity = planarVelocity + upVelocity;
        }
    }

    private Vector3 GetTrackCenter(SplineSample sample)
    {
        return sample.position + (sample.up * GetSurfaceOffset());
    }

    private float GetSurfaceOffset()
    {
        return GetSphereRadius() + rideHeight;
    }

    private float GetSphereRadius()
    {
        if (sphereCollider == null)
        {
            return Mathf.Max(rideHeight, 0.5f);
        }

        float maxScale = Mathf.Max(
            Mathf.Abs(transform.lossyScale.x),
            Mathf.Abs(transform.lossyScale.y),
            Mathf.Abs(transform.lossyScale.z));

        return sphereCollider.radius * maxScale;
    }

    private float GetTurnAmount()
    {
        float signedTurn = Vector3.SignedAngle(projectedSample.forward, targetSample.forward, projectedSample.up);
        return Mathf.Clamp(signedTurn / 45f, -1f, 1f);
    }

    private float GetNoiseSample(float timeValue)
    {
        return (Mathf.PerlinNoise(randomSeed, timeValue) - 0.5f) * 2f;
    }
}
