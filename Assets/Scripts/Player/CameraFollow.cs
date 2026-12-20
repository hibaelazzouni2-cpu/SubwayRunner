using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class CameraFollow : MonoBehaviour
{
    private const float MinimumHorizontalFov = 46f;
    private const float CameraRadius = 0.31f;
    private const float SurfacePadding = 0.08f;
    private const float RecoverySpeed = 5f;

    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 3.05f, -5.5f);
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 0.38f, 5.4f);
    [SerializeField, Min(0.01f)] private float smoothTime = 0.16f;
    [SerializeField, Range(0f, 1f)] private float laneFollow = 0.72f;

    private Vector2 followPosition;
    private Vector2 followVelocity;
    private Camera view;
    private float verticalFov;
    private float viewAspect;
    private float boomLength;
    private float deathFocus;
    private float flightFocus;
    private RunnerController runner;
    private readonly RaycastHit[] obstructionHits = new RaycastHit[24];

    private void Awake()
    {
        if (target == null)
        {
            Debug.LogError("Assign the player as the camera target in the Inspector.", this);
            enabled = false;
            return;
        }

        view = GetComponent<Camera>();
        runner = target.GetComponent<RunnerController>();
        verticalFov = view.fieldOfView;
        followPosition = GetFollowPosition(target.position);
        boomLength = offset.magnitude;
        FrameTrack(target.position, 0f);
    }

    private void LateUpdate()
    {
        Vector3 position = target.position;
        followPosition = Vector2.SmoothDamp(followPosition, GetFollowPosition(position),
            ref followVelocity, smoothTime, Mathf.Infinity, Time.deltaTime);
        FrameTrack(position, Time.deltaTime);
    }

    private Vector2 GetFollowPosition(Vector3 position)
    {
        return new Vector2(position.x * laneFollow, position.y);
    }

    private void FrameTrack(Vector3 targetPosition, float deltaTime)
    {
        float aspect = view.aspect;
        if (!Mathf.Approximately(aspect, viewAspect))
        {
            viewAspect = aspect;
            view.fieldOfView = Mathf.Max(verticalFov, Camera.HorizontalToVerticalFieldOfView(MinimumHorizontalFov, aspect));
        }

        // A fixed trailing distance keeps Jake the same size as the run speeds up.
        Vector3 anchor = new Vector3(followPosition.x, followPosition.y, targetPosition.z);
        Vector3 lead = new Vector3(anchor.x * 0.65f, anchor.y, anchor.z) + lookOffset;
        bool flying = runner != null && runner.IsJetpacking;
        flightFocus = Mathf.MoveTowards(flightFocus, flying ? 1f : 0f, deltaTime * 4f);
        lead = Vector3.Lerp(lead, new Vector3(anchor.x, anchor.y + .09f, anchor.z + 2f), flightFocus);
        Vector3 focus = targetPosition + Vector3.up * 0.18f;
        bool dead = runner != null && runner.IsDead;
        deathFocus = Mathf.MoveTowards(deathFocus, dead ? 1f : 0f, deltaTime * 5f);
        float inward = targetPosition.x > 0.5f ? -1f : 1f;
        Vector3 captureBoom = new Vector3(3.55f * inward, 1.05f, .95f);
        Vector3 boom = Vector3.Lerp(anchor + offset - focus, captureBoom, deathFocus);
        float desiredDistance = boom.magnitude;
        Vector3 direction = boom / Mathf.Max(0.01f, desiredDistance);
        if (flying)
        {
            // Keep the elevated view steady while crossing the overhead railway fixtures.
            boomLength = desiredDistance;
        }
        else
        {
            float clearance = FindClearance(focus, direction, desiredDistance);
            boomLength = Mathf.Min(clearance, Mathf.MoveTowards(boomLength, desiredDistance, RecoverySpeed * deltaTime));
        }
        Vector3 cameraPosition = focus + direction * boomLength;

        float obstructionFocus = Mathf.InverseLerp(desiredDistance, desiredDistance * 0.5f, boomLength);
        Vector3 aim = Vector3.Lerp(lead, focus + new Vector3(0f, -.23f, -.27f), Mathf.Max(deathFocus, obstructionFocus));
        transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(aim - cameraPosition, Vector3.up));
    }

    private float FindClearance(Vector3 focus, Vector3 direction, float distance)
    {
        int count = Physics.SphereCastNonAlloc(focus, CameraRadius, direction, obstructionHits,
            distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float closest = distance;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = obstructionHits[i];
            if (!hit.collider.transform.IsChildOf(target))
            {
                closest = Mathf.Min(closest, Mathf.Max(0.06f, hit.distance - SurfacePadding));
            }
        }

        return closest;
    }
}
