using UnityEngine;

public sealed class WordHunt : MonoBehaviour
{
    internal const string FirstRow = "TECHNOLOGIES";
    internal const string SecondRow = "IMMERSIVES";
    internal const string Letters = FirstRow + SecondRow;
    private const int BonusPoints = 1000;
    private const int ChunkSpacing = 2;

    internal int Progress { get; private set; }
    internal float CelebrationStarted { get; private set; } = -1f;

    private RunnerController runner;
    private RunnerScore score;
    private WordHuntLetter pickup;
    private int targetIndex = -1;

    internal void Initialize(RunnerController player)
    {
        runner = player;
        score = player.GetComponent<RunnerScore>();
        Progress = 0;
        CelebrationStarted = -1f;
        targetIndex = -1;
    }

    internal void PlaceNext(ChunkPool pool, int currentIndex)
    {
        if (Progress == Letters.Length ||
            (pickup != null && pickup.gameObject.activeSelf && targetIndex >= currentIndex))
        {
            return;
        }

        int index = Mathf.Max(currentIndex + 1, targetIndex + ChunkSpacing);
        TrackChunk chunk = pool.GetAssignedChunk(index);
        if (chunk == null)
        {
            return;
        }

        if (pickup == null)
        {
            pickup = WordHuntLetter.Create(this);
        }

        targetIndex = index;
        pickup.Place(chunk.transform, chunk.WordHuntPosition, Progress);
    }

    internal bool TryCollect(Collider other, int letterIndex)
    {
        if (other.gameObject != runner.gameObject || !runner.CanPlay || Progress >= Letters.Length ||
            letterIndex != Progress)
        {
            return false;
        }

        int next = Progress + 1;
        if (next == Letters.Length && (score == null || !score.TryAddWordHuntBonus(BonusPoints)))
        {
            return false;
        }

        Progress = next;
        if (next == Letters.Length)
        {
            CelebrationStarted = Time.unscaledTime;
        }

        return true;
    }

    private void OnDestroy()
    {
        if (pickup != null)
        {
            Destroy(pickup.gameObject);
        }
    }
}
