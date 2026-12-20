using UnityEngine;

[DisallowMultipleComponent]
public sealed class InspectorChase : MonoBehaviour
{
    private const float StartGap = 2f;
    private const float MaxGap = 8f;
    private const float TrailStep = .16f;
    private const float GripDistance = .63f;
    private const float ApproachTimeout = .62f;
    private const float FallLead = .24f;
    private const float CaptureSpeed = 18f;
    private const float Radius = .24f;
    private const float ReachTime = .16f;
    private const float LiftTime = .20f;
    private const float HoldTime = .50f;

    [Tooltip("Prefab with a Humanoid Animator on its root, facing local +Z.")]
    [SerializeField] private Animator inspectorPrefab;
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string runState = "Run";

    private enum CapturePhase { None, Approach, Hold, Done }

    private readonly Vector3[] trail = new Vector3[128];
    private readonly Collider[] overlaps = new Collider[16];
    private readonly RaycastHit[] hits = new RaycastHit[16];
    private RunnerController runner;
    private CharacterController runnerBody;
    private Animator inspector;
    private InspectorPose pose;
    private int nextSample;
    private int sampleCount;
    private int runningHash;
    private int idleHash;
    private float fallDeadline;
    private float startZ;
    private float captureDeadline;
    private float holdStarted;
    private Vector3 captureStance;
    private bool hasStance;
    private bool running;
    private CapturePhase capture;

    internal bool IsCapturing => isActiveAndEnabled && inspector != null &&
        (capture == CapturePhase.Approach || capture == CapturePhase.Hold);

    internal void Initialize(RunnerController player)
    {
        runner = player;
        runnerBody = player.GetComponent<CharacterController>();
    }

    private void Start()
    {
        if (inspectorPrefab == null || runnerBody == null)
        {
            return;
        }

        if (inspectorPrefab.avatar == null || !inspectorPrefab.avatar.isValid ||
            !inspectorPrefab.avatar.isHuman || inspectorPrefab.runtimeAnimatorController == null)
        {
            Debug.LogWarning("Inspector Chase needs a prefab with a valid Humanoid Avatar and Animator Controller.", this);
            return;
        }

        Vector3 feet = RunnerFeet();
        startZ = feet.z;
        Vector3 spawn = feet - Vector3.forward * StartGap;
        spawn.y = FindGround(spawn, feet.y);
        inspector = Instantiate(inspectorPrefab, spawn, Quaternion.identity, transform);
        inspector.applyRootMotion = false;
        inspector.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        pose = new InspectorPose(inspector, runner.VisualAnimator);
        runningHash = StateHash(runState);
        idleHash = StateHash(idleState);
        if (!inspector.HasState(0, runningHash))
        {
            Debug.LogWarning("Inspector Chase could not find the Animator's Run state.", this);
            Destroy(inspector.gameObject);
            inspector = null;
            return;
        }

        foreach (Rigidbody body in inspector.GetComponentsInChildren<Rigidbody>(true))
        {
            body.isKinematic = true;
            body.detectCollisions = false;
        }
        foreach (Collider collider in inspector.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }

        FreezePose();
        Record(feet);
    }

    internal void BeginCapture()
    {
        if (inspector == null || !pose.CanHold || !runner.IsDead || capture != CapturePhase.None)
        {
            return;
        }

        capture = CapturePhase.Approach;
        fallDeadline = Time.unscaledTime + FallLead;
        captureDeadline = Time.unscaledTime + ApproachTimeout;
        runner.VisualAnimator.speed = 2.4f;
        hasStance = false;
        inspector.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Run();
    }

    private void LateUpdate()
    {
        if (inspector == null)
        {
            return;
        }

        if (IsCapturing)
        {
            UpdateCapture();
        }
        else if (capture == CapturePhase.Done)
        {
            pose.Hold(1f, 1f);
        }
        else if (runner.CanPlay)
        {
            Follow();
        }
        else if (!runner.IsDead)
        {
            pose.RestArms();
        }
    }

    private void Follow()
    {
        Run();
        Vector3 feet = RunnerFeet();
        if (feet.z - trail[(nextSample + trail.Length - 1) % trail.Length].z >= TrailStep)
        {
            Record(feet);
        }

        float gap = Mathf.Lerp(StartGap, MaxGap, 1f - Mathf.Exp(-Mathf.Max(0f, feet.z - startZ) / 110f));
        Vector3 goal = Sample(feet.z - gap);
        if (!MoveToward(goal, 24f))
        {
            TrySideStep(goal, 24f);
        }
    }

    private void UpdateCapture()
    {
        if (capture == CapturePhase.Hold)
        {
            float elapsed = Time.unscaledTime - holdStarted;
            float reach = Mathf.SmoothStep(0f, 1f, elapsed / ReachTime);
            float lift = Mathf.SmoothStep(0f, 1f, (elapsed - ReachTime) / LiftTime);
            pose.Hold(reach, lift);
            if (elapsed >= ReachTime + LiftTime + HoldTime)
            {
                capture = CapturePhase.Done;
            }
            return;
        }

        Vector3 feet = RunnerFeet();
        if (!runner.HasFinishedFall && Time.unscaledTime < fallDeadline)
        {
            Vector3 waiting = feet - Vector3.forward * 1.05f;
            if (inspector.transform.position.z < waiting.z)
            {
                if (!MoveToward(waiting, CaptureSpeed))
                {
                    TrySideStep(waiting, CaptureSpeed);
                }
            }
            return;
        }

        if (!hasStance)
        {
            hasStance = TryFindStance(feet, out captureStance);
            if (!hasStance)
            {
                capture = CapturePhase.None;
                FreezePose();
                return;
            }
        }

        Transform actor = inspector.transform;
        if (!MoveToward(captureStance, CaptureSpeed))
        {
            TrySideStep(captureStance, CaptureSpeed);
        }

        bool reachedStance = Vector3.Distance(actor.position, captureStance) <= .08f;
        if (reachedStance)
        {
            actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.identity, 1080f * Time.deltaTime);
            reachedStance = Vector3.Angle(actor.forward, Vector3.forward) <= 10f;
        }

        if (!reachedStance && Time.unscaledTime < captureDeadline)
        {
            return;
        }

        // If a train breaks the approach path, stage at the checked rear position so the
        // reach and lift can still play without running either character through the train.
        actor.SetPositionAndRotation(captureStance, Quaternion.identity);
        FreezePose();
        inspector.enabled = false;
        Vector3 heldFeet = actor.position + Vector3.forward * GripDistance;
        heldFeet.y = FindGround(heldFeet, actor.position.y);
        pose.BeginHold(heldFeet);
        RunnerAudio.Play(RunnerAudio.Cue.Capture);
        holdStarted = Time.unscaledTime;
        capture = CapturePhase.Hold;
    }

    private bool TryFindStance(Vector3 feet, out Vector3 stance)
    {
        Vector3 torso = pose.Torso(feet);
        Vector3 rear = new Vector3(torso.x, feet.y, Mathf.Min(torso.z, feet.z + .2f) - GripDistance);
        // Keep both characters in the same facing direction and check room for both bodies.
        for (int row = 0; row < 7; row++)
        {
            for (int lateral = 0; lateral < 5; lateral++)
            {
                int offset = lateral == 0 ? 0 : (lateral + 1) / 2 * (lateral % 2 == 1 ? -1 : 1);
                stance = rear - Vector3.forward * (.16f * row) + Vector3.right * (.18f * offset);
                stance.y = FindGround(stance, feet.y);
                Vector3 held = stance + Vector3.forward * GripDistance;
                held.y = FindGround(held, stance.y);
                if (Mathf.Abs(held.y - stance.y) < .16f &&
                    !IsBlocked(stance, stance, Vector3.zero) && !IsBlocked(held, held, Vector3.zero))
                {
                    return true;
                }
            }
        }
        stance = default;
        return false;
    }

    private bool MoveToward(Vector3 goal, float speed)
    {
        Transform actor = inspector.transform;
        goal.y = FindGround(goal, actor.position.y);
        Vector3 next = Vector3.MoveTowards(actor.position, goal, speed * Time.deltaTime);
        Vector3 delta = next - actor.position;
        if (IsBlocked(actor.position, next, delta))
        {
            return false;
        }

        actor.position = next;
        if (capture == CapturePhase.Approach && delta.z < 0f)
        {
            Face(Vector3.forward);
        }
        else
        {
            Face(delta);
        }
        return true;
    }

    private void TrySideStep(Vector3 goal, float speed)
    {
        float towardCenter = goal.x > 0f ? -1f : 1f;
        Vector3 side = goal;
        side.x = Mathf.Clamp(goal.x + towardCenter * 1.85f, -2f, 2f);
        if (MoveToward(side, speed))
        {
            return;
        }

        side.z = inspector.transform.position.z;
        if (Mathf.Abs(side.x - inspector.transform.position.x) < .1f || !MoveToward(side, speed))
        {
            side.x = Mathf.Clamp(goal.x - towardCenter * 1.85f, -2f, 2f);
            MoveToward(side, speed);
        }
    }

    private float FindGround(Vector3 goal, float fallback)
    {
        int count = Physics.RaycastNonAlloc(goal + Vector3.up * .45f, Vector3.down, hits, 16f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        float height = fallback;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.distance < nearest && hit.normal.y > .55f &&
                hit.collider != runnerBody && !hit.collider.CompareTag("FatalObstacle"))
            {
                nearest = hit.distance;
                height = hit.point.y;
            }
        }
        return height;
    }

    private bool IsBlocked(Vector3 from, Vector3 to, Vector3 delta)
    {
        Vector3 bottom = Vector3.up * .31f;
        Vector3 top = Vector3.up * 1.48f;
        int count = Physics.OverlapCapsuleNonAlloc(to + bottom, to + top, Radius, overlaps,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (BlocksChase(overlaps[i]))
            {
                return true;
            }
        }

        float length = delta.magnitude;
        if (length > .001f)
        {
            count = Physics.CapsuleCastNonAlloc(from + bottom, from + top, Radius, delta / length,
                hits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (BlocksChase(hits[i].collider))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool BlocksChase(Collider collider) =>
        collider.CompareTag("TrainBody") || collider.CompareTag("FatalObstacle");

    private Vector3 RunnerFeet()
    {
        Vector3 feet = runner.transform.position;
        feet.y = runner.IsJetpacking
            ? FindGround(feet, inspector.transform.position.y)
            : runnerBody.bounds.min.y;
        return feet;
    }

    private void Record(Vector3 point)
    {
        trail[nextSample] = point;
        nextSample = (nextSample + 1) % trail.Length;
        sampleCount = Mathf.Min(sampleCount + 1, trail.Length);
    }

    private Vector3 Sample(float z)
    {
        Vector3 newer = trail[(nextSample + trail.Length - 1) % trail.Length];
        for (int i = 2; i <= sampleCount; i++)
        {
            Vector3 older = trail[(nextSample + trail.Length - i) % trail.Length];
            if (older.z <= z)
            {
                return Vector3.Lerp(older, newer, Mathf.InverseLerp(older.z, newer.z, z));
            }
            newer = older;
        }
        newer.z = z;
        return newer;
    }

    private void Face(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > .001f)
        {
            Transform actor = inspector.transform;
            actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(direction),
                560f * Time.deltaTime);
        }
    }

    private void Run()
    {
        if (!running)
        {
            running = true;
            inspector.speed = 1f;
            inspector.Play(runningHash, 0, 0f);
            inspector.Update(0f);
        }
    }

    private void FreezePose()
    {
        inspector.speed = 1f;
        inspector.Play(inspector.HasState(0, idleHash) ? idleHash : runningHash, 0, 0f);
        inspector.Update(0f);
        inspector.speed = 0f;
        pose.RestArms();
    }

    private static int StateHash(string name) =>
        string.IsNullOrWhiteSpace(name) ? 0 : Animator.StringToHash("Base Layer." + name);
}
