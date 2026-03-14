using UnityEngine;

[DisallowMultipleComponent]
public class CarVisualFollower : MonoBehaviour
{
    [System.Serializable]
    private class Wheel
    {
        public string name;
        public Transform mount;
        public Transform visual;
        [Min(0f)] public float radius = 0.35f;
        [Min(0f)] public float suspensionTravel = 0.5f;

        [HideInInspector] public Vector3 mountLocalPosition;
        [HideInInspector] public Vector3 visualLocalPosition;
        [HideInInspector] public Quaternion visualLocalRotation;
        [HideInInspector] public Vector3 currentWorldPosition;
        [HideInInspector] public float suspensionOffset;
    }

    [Header("References")]
    [SerializeField] private Rigidbody targetBody;
    [SerializeField] private Transform bodyRoot;
    [SerializeField] private Transform upReference;

    [Header("Follow")]
    [SerializeField, Min(0f)] private float bodyPositionSharpness = 18f;
    [SerializeField, Min(0f)] private float bodyRotationSharpness = 18f;
    [SerializeField, Min(0f)] private float velocitySmoothing = 12f;
    [SerializeField, Min(0.01f)] private float minSpeedForForward = 0.15f;
    [SerializeField] private Vector3 worldOffset;

    [Header("Grounding")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField, Min(0f)] private float rayStartOffset = 0.5f;
    [SerializeField, Min(0f)] private float extraWheelDrop = 0.1f;
    [SerializeField] private bool alignBodyToGround = true;

    [Header("Wheels")]
    [SerializeField] private Wheel frontLeft = new Wheel { name = "Front Left" };
    [SerializeField] private Wheel frontRight = new Wheel { name = "Front Right" };
    [SerializeField] private Wheel rearLeft = new Wheel { name = "Rear Left" };
    [SerializeField] private Wheel rearRight = new Wheel { name = "Rear Right" };

    private Vector3 smoothedVelocity;
    private Transform cachedBodyRoot;
    private Vector3 bodyLocalRestPosition;
    private Quaternion bodyLocalRestRotation;
    private Vector3 bodyWorldRestOffset;
    private Quaternion bodyWorldRestRotationOffset;
    private Vector3 averageWheelLocalPosition;

    private void Reset()
    {
        targetBody = GetComponentInParent<Rigidbody>();
        if (bodyRoot == null)
        {
            bodyRoot = transform;
        }

        CacheRestPose();
    }

    private void Awake()
    {
        if (bodyRoot == null)
        {
            bodyRoot = transform;
        }

        CacheRestPose();
        SnapToTarget();
    }

    private void OnValidate()
    {
        if (bodyRoot == null)
        {
            bodyRoot = transform;
        }

        if (cachedBodyRoot != bodyRoot)
        {
            CacheRestPose();
        }
    }

    private void LateUpdate()
    {
        if (targetBody == null || bodyRoot == null)
        {
            return;
        }

        float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
        float velocityLerp = 1f - Mathf.Exp(-velocitySmoothing * deltaTime);
        smoothedVelocity = Vector3.Lerp(smoothedVelocity, targetBody.linearVelocity, velocityLerp);

        Vector3 basePosition = targetBody.position + worldOffset;
        Vector3 baseUp = GetBaseUp();
        Vector3 baseForward = GetBaseForward(baseUp);
        Quaternion baseRotation = Quaternion.LookRotation(baseForward, baseUp);

        if (!HasFullWheelSetup())
        {
            ApplyFallbackPose(basePosition, baseRotation, deltaTime);
            return;
        }

        SolveWheelPose(basePosition, baseRotation, baseUp, deltaTime);
    }

    private void ApplyFallbackPose(Vector3 basePosition, Quaternion baseRotation, float deltaTime)
    {
        float positionLerp = 1f - Mathf.Exp(-bodyPositionSharpness * deltaTime);
        float rotationLerp = 1f - Mathf.Exp(-bodyRotationSharpness * deltaTime);

        if (bodyRoot == transform || bodyRoot.IsChildOf(transform))
        {
            transform.position = Vector3.Lerp(transform.position, basePosition, positionLerp);
            transform.rotation = Quaternion.Slerp(transform.rotation, baseRotation, rotationLerp);
            if (bodyRoot != transform)
            {
                bodyRoot.localPosition = bodyLocalRestPosition;
                bodyRoot.localRotation = bodyLocalRestRotation;
            }

            return;
        }

        bodyRoot.SetPositionAndRotation(
            Vector3.Lerp(bodyRoot.position, basePosition + (baseRotation * bodyWorldRestOffset), positionLerp),
            Quaternion.Slerp(bodyRoot.rotation, baseRotation * bodyWorldRestRotationOffset, rotationLerp));
    }

    private void SolveWheelPose(Vector3 basePosition, Quaternion baseRotation, Vector3 baseUp, float deltaTime)
    {
        UpdateWheelPosition(frontLeft, basePosition, baseRotation);
        UpdateWheelPosition(frontRight, basePosition, baseRotation);
        UpdateWheelPosition(rearLeft, basePosition, baseRotation);
        UpdateWheelPosition(rearRight, basePosition, baseRotation);

        Vector3 frontCenter = (frontLeft.currentWorldPosition + frontRight.currentWorldPosition) * 0.5f;
        Vector3 rearCenter = (rearLeft.currentWorldPosition + rearRight.currentWorldPosition) * 0.5f;
        Vector3 leftCenter = (frontLeft.currentWorldPosition + rearLeft.currentWorldPosition) * 0.5f;
        Vector3 rightCenter = (frontRight.currentWorldPosition + rearRight.currentWorldPosition) * 0.5f;

        Vector3 suspensionUp = baseUp;
        if (alignBodyToGround)
        {
            Vector3 across = rightCenter - leftCenter;
            Vector3 along = frontCenter - rearCenter;
            Vector3 groundNormal = Vector3.Cross(across, along).normalized;
            if (groundNormal.sqrMagnitude > 0.0001f)
            {
                if (Vector3.Dot(groundNormal, baseUp) < 0f)
                {
                    groundNormal = -groundNormal;
                }

                suspensionUp = groundNormal;
            }
        }

        Vector3 bodyForward = Vector3.ProjectOnPlane(frontCenter - rearCenter, suspensionUp).normalized;
        if (bodyForward.sqrMagnitude < 0.0001f)
        {
            bodyForward = GetBaseForward(suspensionUp);
        }

        Quaternion targetRotation = Quaternion.LookRotation(bodyForward, suspensionUp);
        Vector3 targetPosition = GetAverageWheelWorldPosition() - (targetRotation * averageWheelLocalPosition);

        float positionLerp = 1f - Mathf.Exp(-bodyPositionSharpness * deltaTime);
        float rotationLerp = 1f - Mathf.Exp(-bodyRotationSharpness * deltaTime);

        if (bodyRoot == transform || bodyRoot.IsChildOf(transform))
        {
            transform.position = Vector3.Lerp(transform.position, targetPosition, positionLerp);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationLerp);
            if (bodyRoot != transform)
            {
                bodyRoot.localPosition = bodyLocalRestPosition;
                bodyRoot.localRotation = bodyLocalRestRotation;
            }
        }
        else
        {
            bodyRoot.SetPositionAndRotation(
                Vector3.Lerp(bodyRoot.position, targetPosition + (targetRotation * bodyWorldRestOffset), positionLerp),
                Quaternion.Slerp(bodyRoot.rotation, targetRotation * bodyWorldRestRotationOffset, rotationLerp));
        }

        UpdateWheelVisual(frontLeft, targetRotation, deltaTime);
        UpdateWheelVisual(frontRight, targetRotation, deltaTime);
        UpdateWheelVisual(rearLeft, targetRotation, deltaTime);
        UpdateWheelVisual(rearRight, targetRotation, deltaTime);
    }

    private void UpdateWheelPosition(Wheel wheel, Vector3 basePosition, Quaternion baseRotation)
    {
        Vector3 up = baseRotation * Vector3.up;
        Vector3 mountWorld = basePosition + (baseRotation * wheel.mountLocalPosition);
        Vector3 rayOrigin = mountWorld + (up * rayStartOffset);
        float rayDistance = rayStartOffset + wheel.suspensionTravel + wheel.radius + extraWheelDrop;

        if (Physics.Raycast(rayOrigin, -up, out RaycastHit hit, rayDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            wheel.currentWorldPosition = hit.point + (up * wheel.radius);
            wheel.suspensionOffset = Vector3.Dot(wheel.currentWorldPosition - mountWorld, up);
            return;
        }

        wheel.currentWorldPosition = mountWorld - (up * (wheel.suspensionTravel + extraWheelDrop));
        wheel.suspensionOffset = Vector3.Dot(wheel.currentWorldPosition - mountWorld, up);
    }

    private void UpdateWheelVisual(Wheel wheel, Quaternion bodyRotation, float deltaTime)
    {
        if (wheel.visual == null)
        {
            return;
        }

        float positionLerp = 1f - Mathf.Exp(-bodyPositionSharpness * deltaTime);
        float rotationLerp = 1f - Mathf.Exp(-bodyRotationSharpness * deltaTime);
        Quaternion targetRotation = bodyRotation * wheel.visualLocalRotation;

        if (wheel.visual.IsChildOf(bodyRoot))
        {
            Vector3 bodySpacePosition = wheel.visualLocalPosition + new Vector3(0f, wheel.suspensionOffset, 0f);
            Vector3 worldWheelPosition = bodyRoot.TransformPoint(bodySpacePosition);
            Quaternion worldWheelRotation = bodyRotation * wheel.visualLocalRotation;

            if (wheel.visual.parent != null)
            {
                Vector3 localWheelPosition = wheel.visual.parent.InverseTransformPoint(worldWheelPosition);
                Quaternion localWheelRotation = Quaternion.Inverse(wheel.visual.parent.rotation) * worldWheelRotation;
                wheel.visual.localPosition = Vector3.Lerp(wheel.visual.localPosition, localWheelPosition, positionLerp);
                wheel.visual.localRotation = Quaternion.Slerp(wheel.visual.localRotation, localWheelRotation, rotationLerp);
            }
            else
            {
                wheel.visual.SetPositionAndRotation(
                    Vector3.Lerp(wheel.visual.position, worldWheelPosition, positionLerp),
                    Quaternion.Slerp(wheel.visual.rotation, worldWheelRotation, rotationLerp));
            }

            return;
        }

        wheel.visual.SetPositionAndRotation(
            Vector3.Lerp(wheel.visual.position, wheel.currentWorldPosition, positionLerp),
            Quaternion.Slerp(wheel.visual.rotation, targetRotation, rotationLerp));
    }

    private void SnapToTarget()
    {
        if (targetBody == null || bodyRoot == null)
        {
            return;
        }

        smoothedVelocity = targetBody.linearVelocity;
        Vector3 basePosition = targetBody.position + worldOffset;
        Vector3 baseUp = GetBaseUp();
        Vector3 baseForward = GetBaseForward(baseUp);
        Quaternion baseRotation = Quaternion.LookRotation(baseForward, baseUp);

        ApplyFallbackPose(basePosition, baseRotation, 1f);
    }

    private void CacheRestPose()
    {
        cachedBodyRoot = bodyRoot;
        averageWheelLocalPosition = Vector3.zero;

        if (bodyRoot == null)
        {
            return;
        }

        bodyLocalRestPosition = bodyRoot.localPosition;
        bodyLocalRestRotation = bodyRoot.localRotation;
        bodyWorldRestOffset = bodyRoot.position - transform.position;
        bodyWorldRestRotationOffset = Quaternion.Inverse(transform.rotation) * bodyRoot.rotation;

        CacheWheel(frontLeft);
        CacheWheel(frontRight);
        CacheWheel(rearLeft);
        CacheWheel(rearRight);

        int wheelCount = 0;
        AccumulateAverage(frontLeft, ref wheelCount);
        AccumulateAverage(frontRight, ref wheelCount);
        AccumulateAverage(rearLeft, ref wheelCount);
        AccumulateAverage(rearRight, ref wheelCount);

        if (wheelCount > 0)
        {
            averageWheelLocalPosition /= wheelCount;
        }
    }

    private void CacheWheel(Wheel wheel)
    {
        if (wheel.mount == null)
        {
            return;
        }

        wheel.mountLocalPosition = bodyRoot.InverseTransformPoint(wheel.mount.position);

        if (wheel.visual != null)
        {
            wheel.visualLocalPosition = bodyRoot.InverseTransformPoint(wheel.visual.position);
            wheel.visualLocalRotation = Quaternion.Inverse(bodyRoot.rotation) * wheel.visual.rotation;
        }
    }

    private void AccumulateAverage(Wheel wheel, ref int wheelCount)
    {
        if (wheel.mount == null)
        {
            return;
        }

        averageWheelLocalPosition += wheel.mountLocalPosition;
        wheelCount++;
    }

    private bool HasFullWheelSetup()
    {
        return frontLeft.mount != null &&
               frontRight.mount != null &&
               rearLeft.mount != null &&
               rearRight.mount != null;
    }

    private Vector3 GetAverageWheelWorldPosition()
    {
        return (frontLeft.currentWorldPosition +
                frontRight.currentWorldPosition +
                rearLeft.currentWorldPosition +
                rearRight.currentWorldPosition) * 0.25f;
    }

    private Vector3 GetBaseUp()
    {
        if (upReference != null)
        {
            return upReference.up;
        }

        return Vector3.up;
    }

    private Vector3 GetBaseForward(Vector3 up)
    {
        Vector3 forward = smoothedVelocity.sqrMagnitude >= (minSpeedForForward * minSpeedForForward)
            ? Vector3.ProjectOnPlane(smoothedVelocity, up).normalized
            : Vector3.ProjectOnPlane(targetBody.transform.forward, up).normalized;

        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.ProjectOnPlane(transform.forward, up).normalized;
        }

        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.forward;
        }

        return forward;
    }
}
