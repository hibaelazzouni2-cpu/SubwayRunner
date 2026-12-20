using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class RunnerController : MonoBehaviour
{
    private const int CenterLane = 1;
    private const int LastLane = 2;
    internal const float LaneSpacing = 2f;
    private const double RollDuration = 0.8;
    private const string FatalObstacleTag = "FatalObstacle";
    private const string TrainBodyTag = "TrainBody";

    public event System.Action PlayerDied;
    public bool IsDead { get; private set; }
    internal bool HasStarted => !waitForPlay || started;
    internal bool CanPlay => HasStarted && !IsDead;
    internal Animator VisualAnimator => animator;
    internal bool IsJetpacking => jetpack != null && jetpack.Active;
    internal Vector3 CollectionCenter => transform.TransformPoint(characterController.center);

    private static readonly int DeathTrigger = Animator.StringToHash("Death");
    private static readonly int FallState = Animator.StringToHash("Fall");
    private static readonly int JumpTrigger = Animator.StringToHash("Jump");
    private static readonly int JumpPlaybackParameter = Animator.StringToHash("JumpPlayback");
    private static readonly int RollTrigger = Animator.StringToHash("Roll");
    private static readonly int RollingParameter = Animator.StringToHash("Rolling");
    private static readonly int GroundedParameter = Animator.StringToHash("Grounded");
    private static readonly int SpeedParameter = Animator.StringToHash("Speed");

    [SerializeField] private CharacterController characterController;
    [SerializeField] private RunnerInput runnerInput;
    [SerializeField] private Animator animator;
    [SerializeField] private bool waitForPlay;
    [SerializeField, Min(0.01f)] private float jumpHeight = 0.92f;
    [SerializeField, Min(0.01f)] private float rollHeight = 1.1f;
    [SerializeField, Min(0.01f)] private float laneChangeSpeed = 8f;

    private int laneIndex = CenterLane;
    private float verticalSpeed;
    private float forwardSpeed = DifficultyCurve.StartSpeed;
    private bool jumpRequested;
    private bool rollRequested;
    private bool rolling;
    private bool moving;
    private bool deathPublished;
    private bool controllerReduced;
    private double rollEndTime;
    private float standingHeight;
    private float standingStepOffset;
    private Vector3 standingCenter;
    private PowerUpManager powerUps;
    private JetpackFlight jetpack;
    private Transform hoverboard;
    private Material hoverboardMaterial;
    private Collider passedHazard;
    private Coin aerialCoinTemplate;
    private bool started;
    private static int replayBuildIndex = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetReplay()
    {
        replayBuildIndex = -1;
    }

    internal static void StartOnReload(int buildIndex)
    {
        replayBuildIndex = buildIndex;
    }

    internal bool TryStartRun()
    {
        if (HasStarted || IsDead)
        {
            return false;
        }

        started = true;
        animator.speed = 1f;
        return true;
    }

    internal void SetAerialCoinTemplate(Coin template) => aerialCoinTemplate = template;

    internal void SetForwardSpeed(float speed)
    {
        forwardSpeed = speed;
    }

    internal bool HasFinishedFall
    {
        get
        {
            if (animator == null || !animator.isActiveAndEnabled)
            {
                return true;
            }

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            return state.shortNameHash == FallState && state.normalizedTime >= 1f && !animator.IsInTransition(0);
        }
    }

    private void Awake()
    {
        if (characterController == null || characterController.gameObject != gameObject || runnerInput == null || animator == null)
        {
            Debug.LogError("Assign the player's CharacterController, RunnerInput and Animator in the Inspector.", this);
            enabled = false;
            return;
        }

        standingHeight = characterController.height;
        standingStepOffset = characterController.stepOffset;
        standingCenter = characterController.center;
        powerUps = GetComponent<PowerUpManager>();
        jetpack = new JetpackFlight(characterController, animator, aerialCoinTemplate, GetComponent<RunnerScore>());
        if (waitForPlay)
        {
            started = replayBuildIndex >= 0 && replayBuildIndex == gameObject.scene.buildIndex;
            replayBuildIndex = -1;
            if (!started)
            {
                animator.speed = 0f;
            }
        }
    }

    private void OnEnable()
    {
        runnerInput.LaneChangeRequested += ChangeLane;
        runnerInput.JumpRequested += RequestJump;
        runnerInput.RollRequested += RequestRoll;
        runnerInput.HoverboardRequested += ActivateHoverboard;
    }

    private void OnDisable()
    {
        if (runnerInput != null)
        {
            runnerInput.LaneChangeRequested -= ChangeLane;
            runnerInput.JumpRequested -= RequestJump;
            runnerInput.RollRequested -= RequestRoll;
            runnerInput.HoverboardRequested -= ActivateHoverboard;
        }
    }

    private void OnDestroy()
    {
        if (hoverboardMaterial != null)
        {
            Destroy(hoverboardMaterial);
        }
    }

    private void ActivateHoverboard()
    {
        if (!CanPlay || IsJetpacking || hoverboard != null || !HoverboardInventory.TryUse())
        {
            return;
        }

        hoverboardMaterial = RewardModels.CreateMaterial();
        hoverboard = RewardModels.CreateHoverboard(transform, hoverboardMaterial, gameObject.layer);
        hoverboard.localPosition = standingCenter - Vector3.up * (standingHeight * .5f - .04f);
        hoverboard.localScale = Vector3.one * .86f;
        RunnerAudio.Play(RunnerAudio.Cue.Hoverboard);
    }

    private void RestorePassedHazard()
    {
        if (passedHazard == null)
        {
            return;
        }

        if (passedHazard.enabled && passedHazard.gameObject.activeInHierarchy &&
            passedHazard.bounds.max.z >= characterController.bounds.min.z)
        {
            return;
        }

        if (Physics.GetIgnoreCollision(characterController, passedHazard))
        {
            Physics.IgnoreCollision(characterController, passedHazard, false);
        }
        passedHazard = null;
    }

    private void RequestJump()
    {
        jumpRequested = CanStartGroundAction();
    }

    private void RequestRoll()
    {
        rollRequested = CanStartGroundAction();
    }

    private bool CanStartGroundAction()
    {
        return CanPlay && !IsJetpacking && !rolling && !controllerReduced && characterController.isGrounded && verticalSpeed <= 0f;
    }

    internal void StartJetpack()
    {
        jumpRequested = false;
        rollRequested = false;
        verticalSpeed = 0f;
        rolling = false;
        animator.ResetTrigger(JumpTrigger);
        animator.ResetTrigger(RollTrigger);
        animator.SetBool(RollingParameter, false);
        jetpack.Launch(forwardSpeed, standingCenter);

        characterController.height = standingHeight;
        characterController.center = standingCenter;
        characterController.stepOffset = standingStepOffset;
        controllerReduced = false;
    }

    internal void EndJetpack() => jetpack.StartLanding();

    private void LateUpdate()
    {
        jetpack.UpdatePack();
        if (hoverboard != null && hoverboard.gameObject.activeSelf == IsJetpacking)
        {
            hoverboard.gameObject.SetActive(!IsJetpacking);
        }
    }

    private void StartRoll()
    {
        float reducedHeight = Mathf.Clamp(rollHeight, characterController.radius * 2f, standingHeight);
        // Avoid the automatic step-up sweep lifting the short capsule into an overhead panel.
        characterController.stepOffset = 0f;
        characterController.height = reducedHeight;
        characterController.center = standingCenter - Vector3.up * ((standingHeight - reducedHeight) * 0.5f);
        controllerReduced = true;
        rolling = true;
        rollEndTime = Time.timeAsDouble + RollDuration;
        animator.SetBool(RollingParameter, true);
        animator.SetTrigger(RollTrigger);
        RunnerAudio.Play(RunnerAudio.Cue.Roll);
    }

    private void UpdateRoll()
    {
        if (rolling && Time.timeAsDouble >= rollEndTime)
        {
            rolling = false;
            animator.SetBool(RollingParameter, false);
        }

        if (!rolling && controllerReduced && HasStandingClearance())
        {
            characterController.center = standingCenter;
            characterController.height = standingHeight;
            characterController.stepOffset = standingStepOffset;
            controllerReduced = false;
        }
    }

    private bool HasStandingClearance()
    {
        float radius = characterController.radius;
        Vector3 shortTop = characterController.center + Vector3.up * (characterController.height * 0.5f - radius);
        Vector3 standingTop = standingCenter + Vector3.up * (standingHeight * 0.5f - radius);
        Vector3 scale = transform.lossyScale;
        float worldRadius = radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        Collider[] overlaps = Physics.OverlapCapsule(
            transform.TransformPoint(shortTop), transform.TransformPoint(standingTop),
            worldRadius, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in overlaps)
        {
            if (hit != characterController &&
                !hit.transform.IsChildOf(transform) &&
                !Physics.GetIgnoreLayerCollision(gameObject.layer, hit.gameObject.layer) &&
                !Physics.GetIgnoreCollision(characterController, hit))
            {
                return false;
            }
        }

        return true;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!CanPlay || hit.collider == passedHazard || !IsFatalHit(hit))
        {
            return;
        }

        RunnerAudio.Play(hit.collider.CompareTag(TrainBodyTag)
            ? RunnerAudio.Cue.TrainCollision : RunnerAudio.Cue.Collision);
        if (hoverboard != null)
        {
            hoverboard.gameObject.SetActive(false);
            Destroy(hoverboard.gameObject);
            hoverboard = null;
            Destroy(hoverboardMaterial);
            hoverboardMaterial = null;
            passedHazard = hit.collider;
            Physics.IgnoreCollision(characterController, passedHazard);
            return;
        }

        IsDead = true;
        jumpRequested = false;
        rollRequested = false;
        verticalSpeed = 0f;
        forwardSpeed = 0f;
        rolling = false;
        animator.ResetTrigger(JumpTrigger);
        animator.ResetTrigger(RollTrigger);
        animator.SetBool(RollingParameter, false);
        animator.SetFloat(SpeedParameter, 0f);
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.SetTrigger(DeathTrigger);
        if (!moving)
        {
            PublishDeath();
        }
    }

    internal void SettleAfterCrash()
    {
        if (characterController.isGrounded)
        {
            return;
        }

        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        characterController.Move(Vector3.up * (verticalSpeed * Time.deltaTime));
    }

    private void PublishDeath()
    {
        if (deathPublished)
        {
            return;
        }

        deathPublished = true;
        enabled = false;
        PlayerDied?.Invoke();
    }

    private bool IsFatalHit(ControllerColliderHit hit)
    {
        if (hit.collider.CompareTag(FatalObstacleTag))
        {
            return true;
        }

        bool isGreenWagon = hit.collider.tag == "Obstacle" &&
            hit.collider.GetComponentInParent<TrainWagonBuilder>() != null;
        if (!isGreenWagon && !hit.collider.CompareTag(TrainBodyTag))
        {
            return false;
        }

        if (hit.normal.z < -.55f && hit.moveDirection.z > 0f)
        {
            return true;
        }

        // A lane change into the train body is an impact. Contact from above
        // belongs to the separate walkable roof, and travel parallel to a side is safe.
        return Mathf.Abs(hit.normal.x) >= .55f && hit.normal.y < .45f &&
            hit.normal.x * hit.moveDirection.x < -.05f;
    }

    private void ChangeLane(int direction)
    {
        if (CanPlay)
        {
            laneIndex = Mathf.Clamp(laneIndex + direction, 0, LastLane);
        }
    }

    private void Update()
    {
        if (!CanPlay)
        {
            return;
        }

        if (!IsJetpacking)
        {
            RestorePassedHazard();
        }
        float deltaTime = Time.deltaTime;
        float currentX = transform.position.x;
        float targetX = (laneIndex - CenterLane) * LaneSpacing;
        float nextX = Mathf.MoveTowards(currentX, targetX, laneChangeSpeed * deltaTime);

        if (IsJetpacking)
        {
            jetpack.Move(nextX, forwardSpeed * deltaTime, forwardSpeed, deltaTime);
            return;
        }

        if (rollRequested && CanStartGroundAction())
        {
            StartRoll();
        }
        rollRequested = false;

        float gravity = Physics.gravity.y;
        bool takeoff = jumpRequested && CanStartGroundAction() && gravity < 0f;
        jumpRequested = false;
        if (takeoff)
        {
            float heightMultiplier = powerUps != null && powerUps.SecondsRemaining<JumpBootsPowerUp>() > 0f
                ? JumpBootsPowerUp.HeightMultiplier : 1f;
            float airtimeScale = Mathf.Sqrt(heightMultiplier);
            verticalSpeed = Mathf.Sqrt(-2f * gravity * jumpHeight * heightMultiplier);
            animator.SetFloat(JumpPlaybackParameter, 1f / airtimeScale);
            animator.SetTrigger(JumpTrigger);
            RunnerAudio.Play(RunnerAudio.Cue.Jump);
        }
        else if (characterController.isGrounded && verticalSpeed < 0f)
        {
            verticalSpeed = 0f;
        }

        float verticalDistance = (verticalSpeed + 0.5f * gravity * deltaTime) * deltaTime;
        verticalSpeed += gravity * deltaTime;

        moving = true;
        CollisionFlags collisions = characterController.Move(
            new Vector3(nextX - currentX, verticalDistance, forwardSpeed * deltaTime));
        moving = false;
        if (IsDead)
        {
            // Score and power-ups settle at the final position after Move returns.
            PublishDeath();
            return;
        }

        if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
        {
            verticalSpeed = 0f;
        }

        UpdateRoll();

        animator.SetBool(GroundedParameter, !takeoff && characterController.isGrounded && verticalSpeed <= 0f);
        animator.SetFloat(SpeedParameter, Mathf.Max(0f, characterController.velocity.z));
    }
}
