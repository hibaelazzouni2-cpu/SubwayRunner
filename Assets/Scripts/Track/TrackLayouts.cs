using System;

internal enum TrackLayout
{
    Chunk01_ClearTrack,
    Chunk02_Trains,
    Chunk03_JumpBarriers,
    Chunk04_RollPanels,
    Chunk05_Ramps,
    Chunk06_TrainRoofs,
    Chunk07_MixedObstacles,
    Chunk08_CoinsAndPowerUps
}

internal static class TrackLayouts
{
    internal const int Count = 8;

    internal static TrackLayout Select(int seed, int index)
    {
        int group = index / Count;
        var random = new Random(unchecked(seed * 486187739 ^ group * 16777619));
        var order = new TrackLayout[Count];
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = (TrackLayout)i;
        }

        // Draw every layout once per group without storing state in a recycled chunk.
        for (int i = order.Length - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (order[i], order[other]) = (order[other], order[i]);
        }

        // Retain the opening jump-barrier encounter.
        if (group == 0)
        {
            int opening = Array.IndexOf(order, TrackLayout.Chunk03_JumpBarriers);
            (order[0], order[opening]) = (order[opening], order[0]);
        }

        return order[index % Count];
    }
}
