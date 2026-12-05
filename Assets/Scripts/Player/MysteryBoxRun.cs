using System;

internal sealed class MysteryBoxRun
{
    private const int FirstBoxChunk = 2;
    private const int ChunksBetweenBoxes = 8;
    private bool finished;
    private bool opened;

    internal event Action Collected;
    internal bool HasCollected { get; private set; }
    internal bool CanSpawn => !finished && !HasCollected;
    internal bool CanOpen => finished && HasCollected && !opened;

    internal bool ShouldSpawn(int chunkIndex) =>
        CanSpawn && chunkIndex >= FirstBoxChunk &&
        (chunkIndex - FirstBoxChunk) % ChunksBetweenBoxes == 0;

    internal bool TryCollect()
    {
        if (!CanSpawn)
        {
            return false;
        }

        HasCollected = true;
        Collected?.Invoke();
        return true;
    }

    internal void Finish()
    {
        finished = true;
    }

    internal bool TryOpen()
    {
        if (!CanOpen)
        {
            return false;
        }

        opened = true;
        HoverboardInventory.Award();
        return true;
    }
}
