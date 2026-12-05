using UnityEngine;

[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public sealed class TrackGenerator : MonoBehaviour
{
    public const float ChunkLength = 30f;

    private const int PoolSize = 8;
    private const int ChunksAhead = 5;
    private const int ChunksBehind = PoolSize - ChunksAhead - 1;

    [SerializeField] private RunnerController runner;
    [SerializeField] private TrackChunk chunkPrefab;
    [SerializeField] private TrackChunk firstChunk;
    [SerializeField] private PowerUpPickup magnetPrefab;
    [SerializeField] private PowerUpPickup jumpBootsPrefab;
    [SerializeField] private PowerUpPickup scoreMultiplierPrefab;
    [SerializeField] private KeyPickup keyPrefab;
    [SerializeField] private int seed = 2026;
    [SerializeField] private DifficultyCurve difficulty = new DifficultyCurve();

    [SerializeField, HideInInspector] private ChunkPool pool = new ChunkPool();
    [SerializeField, HideInInspector] private int currentIndex = -1;

    private MysteryBoxRun mysteryBox;

    private void Awake()
    {
        if (runner == null || chunkPrefab == null || firstChunk == null)
        {
            Debug.LogError("Assign the runner, track chunk prefab and first chunk in the Inspector.", this);
            enabled = false;
            return;
        }

        if (runner.TryGetComponent(out RunnerScore score))
        {
            mysteryBox = score.MysteryBox;
        }

        pool.Initialize(chunkPrefab, firstChunk, transform, PoolSize);
        Update();
        LateUpdate();
    }

    private void Update()
    {
        if (runner.IsDead || runner.IsWaitingForPlay)
        {
            return;
        }

        runner.SetForwardSpeed(difficulty.Speed(Distance));
    }

    private float Distance => Mathf.Max(0f, runner.transform.position.z - transform.position.z);

    private void LateUpdate()
    {
        if (runner.IsDead || runner.IsWaitingForPlay)
        {
            return;
        }

        // Use the position after CharacterController.Move for the current frame's coverage.
        int nextIndex = Mathf.FloorToInt(Distance / ChunkLength);
        if (nextIndex == currentIndex)
        {
            return;
        }

        currentIndex = nextIndex;
        int first = Mathf.Max(0, currentIndex - ChunksBehind);
        int last = currentIndex + ChunksAhead;
        pool.SetWindow(first, last, seed, difficulty, magnetPrefab, jumpBootsPrefab, scoreMultiplierPrefab, keyPrefab, mysteryBox);
    }
}
