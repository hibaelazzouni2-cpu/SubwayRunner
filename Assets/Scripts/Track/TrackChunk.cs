using System;
using System.Collections.Generic;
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
    [SerializeField] private GameObject[] sceneryVariants = Array.Empty<GameObject>();

    private readonly Dictionary<PowerUpPickup, PowerUpPickup> pickups = new();
    private PowerUpPickup pickup;
    private KeyPickup key;

    internal void Configure(int index, int seed, float density,
        PowerUpPickup magnetPrefab, PowerUpPickup jumpBootsPrefab, PowerUpPickup scoreMultiplierPrefab,
        KeyPickup keyPrefab)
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
        int lateCoinLane = PickCoinLane(coinRandom, lateEncounter, lateLane);
        PlaceCoinLine(lateCoins, lateCoinLane);
        foreach (Coin coin in rampAndRoofCoins)
        {
            coin.ResetForReuse();
        }

        PowerUpPickup selected = (index % 3) switch
        {
            0 => magnetPrefab,
            1 => jumpBootsPrefab,
            _ => scoreMultiplierPrefab
        };
        ConfigurePickup(selected, earlyCoinLane);
        ConfigureKey(keyPrefab, index, lateCoinLane);
        ConfigureScenery(index, seed);
    }

    private void ConfigureKey(KeyPickup prefab, int index, int lane)
    {
        if (prefab == null || index % 5 != 0)
        {
            if (key != null)
            {
                key.gameObject.SetActive(false);
            }
            return;
        }

        if (key == null)
        {
            key = Instantiate(prefab, transform);
        }

        key.Place(index, lane);
    }

    private void ConfigureScenery(int index, int seed)
    {
        if (sceneryVariants.Length == 0)
        {
            return;
        }

        // A separate deterministic hash keeps scenery independent of encounter and coin RNG.
        uint variation = unchecked((uint)seed * 747796405u + (uint)index * 2891336453u);
        variation ^= variation >> 16;
        int selected = (int)(variation % (uint)sceneryVariants.Length);
        for (int i = 0; i < sceneryVariants.Length; i++)
        {
            sceneryVariants[i].SetActive(i == selected);
        }
    }

    private void ConfigurePickup(PowerUpPickup selected, int lane)
    {
        // Once created, each pickup stays with its chunk's pool slot.
        if (pickup != null)
        {
            pickup.gameObject.SetActive(false);
        }

        if (selected == null)
        {
            return;
        }

        if (!pickups.TryGetValue(selected, out pickup))
        {
            pickup = Instantiate(selected, transform);
            pickups.Add(selected, pickup);
        }

        pickup.transform.localPosition = new Vector3((lane - 1) * 2f, 0.95f, 9f);
        pickup.ResetForReuse();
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
