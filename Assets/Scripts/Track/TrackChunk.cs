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

    [SerializeField] private Material signalHousing;
    [SerializeField] private Material warningYellow;
    [SerializeField] private Material signalRed;
    [SerializeField] private Material signalAmber;
    [SerializeField] private Material signalGreen;

    private RailwaySigns railwaySigns;
    private Coin[] bonusCoins = Array.Empty<Coin>();
    private readonly Dictionary<PowerUpPickup, PowerUpPickup> pickups = new();
    private PowerUpPickup pickup;
    private KeyPickup key;
    private MysteryBoxPickup boxPickup;

    internal void Configure(int index, int seed, float density,
        PowerUpPickup magnetPrefab, PowerUpPickup jumpBootsPrefab, PowerUpPickup scoreMultiplierPrefab,
        KeyPickup keyPrefab, MysteryBoxRun mysteryBox)
    {
        TrackLayout layout = TrackLayouts.Select(seed, index);
        name = layout.ToString();

        var random = new System.Random(unchecked(seed * 486187739 ^ index * 16777619));
        Encounter lateEncounter = layout switch
        {
            TrackLayout.Chunk02_Trains or TrackLayout.Chunk07_MixedObstacles => Encounter.Train,
            TrackLayout.Chunk03_JumpBarriers => Encounter.JumpBarrier,
            TrackLayout.Chunk04_RollPanels => Encounter.RollPanel,
            TrackLayout.Chunk05_Ramps or TrackLayout.Chunk06_TrainRoofs => Encounter.RampTrain,
            _ => Encounter.None
        };
        Encounter earlyEncounter = layout == TrackLayout.Chunk07_MixedObstacles ? PickSmallObstacle(random) : Encounter.None;
        if (earlyEncounter == Encounter.None && index > 0 && random.NextDouble() < density)
        {
            earlyEncounter = layout switch
            {
                TrackLayout.Chunk06_TrainRoofs => PickSmallObstacle(random),
                TrackLayout.Chunk03_JumpBarriers => Encounter.JumpBarrier,
                TrackLayout.Chunk04_RollPanels => Encounter.RollPanel,
                _ => Encounter.None
            };
        }

        int lateLane = layout switch
        {
            TrackLayout.Chunk05_Ramps => random.Next(2) * 2,
            TrackLayout.Chunk06_TrainRoofs => 1,
            _ => random.Next(3)
        };
        int earlyLane = random.Next(3);
        if (lateEncounter == Encounter.RampTrain && earlyLane == lateLane)
        {
            // Keep the full approach to the ramp open.
            earlyLane = (earlyLane + 1) % 3;
        }

        early.Set(earlyLane, earlyEncounter);
        late.Set(lateLane, lateEncounter);

        int groundLane = layout == TrackLayout.Chunk08_CoinsAndPowerUps
            ? 1 : PickOpenLane(random, earlyEncounter, earlyLane, lateEncounter, lateLane);
        PlaceCoinLine(earlyCoins, groundLane);
        PlaceCoinLine(lateCoins, groundLane);
        if (lateEncounter == Encounter.RampTrain)
        {
            foreach (Coin coin in rampAndRoofCoins)
            {
                coin.ResetForReuse();
            }
        }

        ConfigureBonusCoins(layout == TrackLayout.Chunk08_CoinsAndPowerUps, groundLane);
        ConfigureRailwaySigns(layout);

        PowerUpPickup selected = (index % 3) switch
        {
            0 => magnetPrefab,
            1 => jumpBootsPrefab,
            _ => scoreMultiplierPrefab
        };
        ConfigurePickup(selected, groundLane);
        ConfigureKey(keyPrefab, index, groundLane);
        ConfigureMysteryBox(mysteryBox, index, groundLane);
        ConfigureScenery(index, seed);
    }

    private void ConfigureMysteryBox(MysteryBoxRun box, int index, int lane)
    {
        if (box == null || !box.ShouldSpawn(index))
        {
            if (boxPickup != null)
            {
                boxPickup.gameObject.SetActive(false);
            }
            return;
        }

        if (boxPickup == null)
        {
            boxPickup = MysteryBoxPickup.Create(transform);
        }
        boxPickup.Place(box, lane);
    }

    private void ConfigureBonusCoins(bool show, int lane)
    {
        if (show && bonusCoins.Length == 0 && earlyCoins.Length > 0)
        {
            bonusCoins = new Coin[4];
            for (int i = 0; i < bonusCoins.Length; i++)
            {
                Coin coin = Instantiate(earlyCoins[0], transform);
                coin.transform.localPosition = new Vector3(0f, 0.78f, 12.5f + i * 1.25f);
                bonusCoins[i] = coin;
            }
        }

        if (show)
        {
            PlaceCoinLine(bonusCoins, lane);
        }
        else
        {
            foreach (Coin coin in bonusCoins)
            {
                coin.gameObject.SetActive(false);
            }
        }
    }

    private void ConfigureRailwaySigns(TrackLayout layout)
    {
        bool showWarning = layout is TrackLayout.Chunk02_Trains or TrackLayout.Chunk05_Ramps
            or TrackLayout.Chunk06_TrainRoofs or TrackLayout.Chunk07_MixedObstacles;
        bool showSignal = showWarning || layout == TrackLayout.Chunk08_CoinsAndPowerUps;
        if (showSignal && railwaySigns == null)
        {
            railwaySigns = new RailwaySigns(transform, signalHousing, warningYellow, signalRed, signalAmber, signalGreen);
        }

        var aspect = layout switch
        {
            TrackLayout.Chunk02_Trains or TrackLayout.Chunk07_MixedObstacles => RailwaySigns.Aspect.Stop,
            TrackLayout.Chunk05_Ramps or TrackLayout.Chunk06_TrainRoofs => RailwaySigns.Aspect.Caution,
            _ => RailwaySigns.Aspect.Clear
        };
        railwaySigns?.Set(showWarning, showSignal, aspect);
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

    private static int PickOpenLane(System.Random random, Encounter earlyEncounter, int earlyLane,
        Encounter lateEncounter, int lateLane)
    {
        int start = random.Next(3);
        for (int offset = 0; offset < 3; offset++)
        {
            int lane = (start + offset) % 3;
            if ((earlyEncounter == Encounter.None || lane != earlyLane) &&
                (lateEncounter == Encounter.None || lane != lateLane))
            {
                return lane;
            }
        }

        throw new InvalidOperationException("Two encounters must leave an open lane.");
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
