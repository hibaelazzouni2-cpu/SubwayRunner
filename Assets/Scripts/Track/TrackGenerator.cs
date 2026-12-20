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
    private TrackSectionTemplate[] templates;
    private WordHunt wordHunt;
    private MysteryBoxRun mysteryBox;

    private void Awake()
    {
        if (runner == null || chunkPrefab == null || firstChunk == null)
        {
            Debug.LogError("Assign the runner, track chunk prefab and first chunk in the Inspector.", this);
            enabled = false;
            return;
        }

        // Use the track prefab's coin art even in scenes saved before aerial coins were added.
        runner.SetAerialCoinTemplate(chunkPrefab.GetComponentInChildren<Coin>(true));
        mysteryBox = runner.GetComponent<RunnerScore>().MysteryBox;
        wordHunt = gameObject.AddComponent<WordHunt>();
        wordHunt.Initialize(runner);
        templates = TrackSectionTemplate.LoadSet();
        pool.Initialize(chunkPrefab, firstChunk, transform, PoolSize);
        RefreshWindow();
    }

    private void Update()
    {
        if (!runner.CanPlay)
        {
            return;
        }

        runner.SetForwardSpeed(difficulty.Speed(Distance));
    }

    private float Distance => Mathf.Max(0f, runner.transform.position.z - transform.position.z);

    private void LateUpdate()
    {
        if (runner.CanPlay)
        {
            RefreshWindow();
        }
    }

    private void RefreshWindow()
    {
        // Use the position after CharacterController.Move for the current frame's coverage.
        int nextIndex = Mathf.FloorToInt(Distance / ChunkLength);
        if (nextIndex == currentIndex)
        {
            return;
        }

        currentIndex = nextIndex;
        int first = Mathf.Max(0, currentIndex - ChunksBehind);
        int last = currentIndex + ChunksAhead;
        pool.SetWindow(first, last, seed, difficulty, templates, magnetPrefab, jumpBootsPrefab, scoreMultiplierPrefab, keyPrefab, mysteryBox);
        wordHunt.PlaceNext(pool, currentIndex);
    }
}
