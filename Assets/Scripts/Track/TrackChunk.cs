using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TrackChunk : MonoBehaviour
{
    internal enum Encounter
    {
        None,
        JumpBarrier,
        RollPanel,
        Train,
        RampTrain
    }

    [Serializable]
    private sealed class EncounterSlot
    {
        [SerializeField] private Transform anchor;
        [SerializeField] private GameObject[] variants;

        public void Set(int lane, Encounter encounter)
        {
            Vector3 position = anchor.localPosition;
            position.x = (lane - 1) * 2f;
            anchor.localPosition = position;

            for (int i = 0; i < variants.Length; i++)
            {
                variants[i].SetActive(i == (int)encounter - 1);
            }
        }
    }

    [SerializeField] private EncounterSlot early = new EncounterSlot();
    [SerializeField] private EncounterSlot late = new EncounterSlot();

    [SerializeField] private Coin[] earlyCoins = Array.Empty<Coin>();
    [SerializeField] private Coin[] lateCoins = Array.Empty<Coin>();
    [SerializeField] private Coin[] rampAndRoofCoins = Array.Empty<Coin>();

    internal void Configure(int index, int seed, float density)
    {
        var random = new System.Random(unchecked(seed * 486187739 ^ index * 16777619));

        // Each encounter occupies one lane. Any two successive encounters share an open lane.
        Encounter earlyEncounter = index > 0 && random.NextDouble() < density
            ? PickSmallObstacle(random) : Encounter.None;
        int earlyLane = random.Next(3);
        early.Set(earlyLane, earlyEncounter);

        Encounter lateEncounter = Encounter.None;
        if (index == 0)
        {
            lateEncounter = Encounter.JumpBarrier;
        }
        else if (random.NextDouble() < density)
        {
            double choice = random.NextDouble();
            if (choice < 0.18)
            {
                lateEncounter = Encounter.RampTrain;
            }
            else if (choice < 0.62)
            {
                lateEncounter = Encounter.Train;
            }
            else
            {
                lateEncounter = PickSmallObstacle(random);
            }
        }

        int lateLane = random.Next(3);
        late.Set(lateLane, lateEncounter);

        // A separate random sequence keeps existing encounter layouts stable.
        var coinRandom = new System.Random(unchecked(seed * 16777619 ^ index * 486187739 ^ 0x5231));
        int earlyCoinLane = index == 0 ? 1 : PickCoinLane(coinRandom, earlyEncounter, earlyLane);
        PlaceCoinLine(earlyCoins, earlyCoinLane);
        PlaceCoinLine(lateCoins, PickCoinLane(coinRandom, lateEncounter, lateLane));
        foreach (Coin coin in rampAndRoofCoins)
        {
            coin.ResetForReuse();
        }
    }

    private static int PickCoinLane(System.Random random, Encounter encounter, int blockedLane)
    {
        if (encounter == Encounter.None)
        {
            return random.Next(3);
        }

        int lane = random.Next(2);
        return lane >= blockedLane ? lane + 1 : lane;
    }

    private static void PlaceCoinLine(Coin[] coins, int lane)
    {
        foreach (Coin coin in coins)
        {
            Vector3 position = coin.transform.localPosition;
            position.x = (lane - 1) * 2f;
            coin.transform.localPosition = position;
            coin.ResetForReuse();
        }
    }

    private static Encounter PickSmallObstacle(System.Random random)
    {
        return random.Next(2) == 0 ? Encounter.JumpBarrier : Encounter.RollPanel;
    }
}