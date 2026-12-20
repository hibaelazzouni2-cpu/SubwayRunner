using UnityEngine;

internal sealed class JetpackFlight
{
    private const float FlightHeight = 9.25f;
    private const float AscendSpeed = 10f;
    private const float DescendSpeed = 8f;
    private const float TunnelExitClearance = 6.5f;
    private static readonly int Jump = Animator.StringToHash("Base Layer.Jump");
    private static readonly int Running = Animator.StringToHash("Base Layer.Running");

    private readonly Transform player;
    private readonly CharacterController body;
    private readonly Animator animator;
    private readonly float cruiseY;
    private readonly RaycastHit[] groundHits = new RaycastHit[16];
    private readonly Collider[] clearanceHits = new Collider[24];
    private Transform back;
    private Transform pack;
    private bool powered;
    private float verticalSpeed;
    private readonly JetpackCoinTrails trails;

    internal bool Active { get; private set; }

    internal JetpackFlight(CharacterController body, Animator animator, Coin coinPrefab, RunnerScore score)
    {
        this.body = body;
        this.animator = animator;
        player = body.transform;
        cruiseY = player.position.y + FlightHeight;
        if (coinPrefab != null && score != null)
        {
            trails = new JetpackCoinTrails(body, coinPrefab, score);
        }
    }

    internal void Launch(float forwardSpeed, Vector3 standingCenter)
    {
        powered = true;
        if (Active)
        {
            return;
        }

        Active = true;
        verticalSpeed = 0f;
        trails?.Begin(player.position.z, cruiseY, forwardSpeed, standingCenter);
        // The track is below the flight path, including during the takeoff boost.
        body.enabled = false;
        back = animator.transform;
        if (animator.isHuman)
        {
            back = animator.GetBoneTransform(HumanBodyBones.UpperChest) ??
                   animator.GetBoneTransform(HumanBodyBones.Chest) ?? back;
        }

        pack = JetpackPowerUp.BuildModel(player, true);
        animator.Play(Jump, 0, .42f);
        animator.Update(0f);
        animator.speed = 0f;
        UpdatePack();
    }

    internal void StartLanding()
    {
        powered = false;
        if (pack != null)
        {
            foreach (ParticleSystem exhaust in pack.GetComponentsInChildren<ParticleSystem>())
            {
                exhaust.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    internal void Move(float x, float distance, float speed, float deltaTime)
    {
        Vector3 previous = player.position;
        Vector3 next = previous;
        next.x = x;
        next.z += distance;
        float targetY = cruiseY;

        if (!powered)
        {
            if (TryGetLandingY(next, out float landingY) && HasClearDescent(next, landingY, speed))
            {
                targetY = landingY;
            }
            else if (TryGetLandingY(new Vector3(previous.x, next.y, next.z), out landingY))
            {
                Vector3 straightAhead = new Vector3(previous.x, next.y, next.z);
                if (HasClearDescent(straightAhead, landingY, speed))
                {
                    next.x = previous.x;
                    targetY = landingY;
                }
            }
        }

        float heightDifference = targetY - next.y;
        float brakingSpeed = Mathf.Sqrt(2f * 22f * Mathf.Abs(heightDifference));
        float speedLimit = heightDifference > 0f ? AscendSpeed : DescendSpeed;
        float targetSpeed = Mathf.Sign(heightDifference) * Mathf.Min(speedLimit, brakingSpeed);
        verticalSpeed = Mathf.MoveTowards(verticalSpeed, targetSpeed, 22f * deltaTime);
        if (targetY == cruiseY && !powered)
        {
            verticalSpeed = Mathf.Max(0f, verticalSpeed);
        }

        float rise = verticalSpeed * deltaTime;
        if (Mathf.Approximately(next.y, targetY) ||
            (Mathf.Sign(rise) == Mathf.Sign(heightDifference) && Mathf.Abs(rise) >= Mathf.Abs(heightDifference)))
        {
            next.y = targetY;
            verticalSpeed = 0f;
        }
        else
        {
            next.y += rise;
        }

        player.position = next;
        if (powered || Mathf.Abs(next.y - cruiseY) <= .60f)
        {
            trails?.Advance(previous, next);
        }
        if (!powered && targetY < cruiseY && next.y <= targetY + .001f)
        {
            Land();
        }
    }

    internal void UpdatePack()
    {
        if (pack == null)
        {
            return;
        }

        // Feed the attachment from the chest position in world units, independent of rig scale.
        pack.SetPositionAndRotation(back.position - player.forward * .23f - player.up * .06f,
            player.rotation * Quaternion.Euler(12f, 0f, 0f));
    }

    private bool TryGetLandingY(Vector3 position, out float y)
    {
        Vector3 origin = new Vector3(position.x, cruiseY + 1f, position.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, FlightHeight + 5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        y = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = groundHits[i];
            if (hit.normal.y > .7f && !IsObstacle(hit.collider) && !IsTunnelShell(hit.collider))
            {
                y = Mathf.Max(y, hit.point.y + body.height * .5f - body.center.y + .035f);
            }
        }
        return !float.IsNegativeInfinity(y) && y < cruiseY;
    }

    private bool HasClearDescent(Vector3 next, float landingY, float forwardSpeed)
    {
        // Reserve a corridor through touchdown and a short run-out after it.
        float remaining = Mathf.Max(0f, player.position.y - landingY) / DescendSpeed;
        float runout = forwardSpeed * (remaining + .47f);
        float halfWidth = body.radius + .10f;
        float top = Mathf.Max(next.y, landingY) + body.height * .5f;
        Vector3 center = new Vector3(next.x, (landingY + top) * .5f, next.z + runout * .5f);
        Vector3 extents = new Vector3(halfWidth, (top - landingY) * .5f + body.height * .5f,
            runout * .5f + halfWidth);
        int count = Physics.OverlapBoxNonAlloc(center, extents, clearanceHits, Quaternion.identity,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (IsObstacle(clearanceHits[i]) || IsTunnelShell(clearanceHits[i]))
            {
                return false;
            }
        }
        if (count == clearanceHits.Length)
        {
            return false;
        }

        // Keep the following camera and the descent outside the exit portal.
        center.z = next.z - TunnelExitClearance * .5f;
        extents.z = TunnelExitClearance * .5f;
        count = Physics.OverlapBoxNonAlloc(center, extents, clearanceHits, Quaternion.identity,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (IsTunnelShell(clearanceHits[i]))
            {
                return false;
            }
        }
        return count < clearanceHits.Length;
    }

    private void Land()
    {
        trails?.Clear();
        Active = false;
        body.enabled = true;
        animator.speed = 1f;
        animator.Play(Running, 0, 0f);
        Object.Destroy(pack.gameObject);
        pack = null;
    }

    private static bool IsTunnelShell(Collider collider) => collider.TryGetComponent<RailwayTunnel>(out _);

    private static bool IsObstacle(Collider collider) =>
        collider.CompareTag("FatalObstacle") || collider.CompareTag("TrainBody") ||
        collider.TryGetComponent<TrainWalkableSurface>(out _);
}
