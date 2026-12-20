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

        internal GameObject TrainTemplate { get; private set; }
        internal Bounds RoofBounds { get; private set; }

        public void PrepareTrains()
        {
            if (variants.Length <= (int)Encounter.Train - 1 || TrainTemplate != null)
            {
                return;
            }

            TrainTemplate = variants[(int)Encounter.Train - 1];
            variants[(int)Encounter.Train - 1] = RailwayTrain.PrepareExisting(TrainTemplate, false);
            if (variants.Length >= (int)Encounter.RampTrain)
            {
                GameObject ramp = variants[(int)Encounter.RampTrain - 1];
                RoofBounds = RailwayTrain.BoundsIn(RailwayTrain.FindBody(ramp), anchor);
                variants[(int)Encounter.RampTrain - 1] = RailwayTrain.PrepareExisting(ramp, true);
            }
        }

        public GameObject AddTrain(Transform parent)
        {
            GameObject model = Instantiate(TrainTemplate, parent, false);
            GameObject train = RailwayTrain.PrepareExisting(model, false);
            train.name = "Tunnel Train";
            train.transform.localPosition = Vector3.forward * anchor.localPosition.z;
            return train;
        }

        public void PlaceRoofCoins(Coin[] coins)
        {
            for (int i = 0; i < coins.Length; i++)
            {
                Vector3 center = new(RoofBounds.center.x, RoofBounds.max.y + .79f,
                    Mathf.Lerp(RoofBounds.min.z + .35f, RoofBounds.max.z - .35f, i / Mathf.Max(1f, coins.Length - 1)));
                coins[i].transform.position = anchor.TransformPoint(center);
                coins[i].ResetForReuse();
            }
        }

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
    private PowerUpPickup jetpackPickup;
    private KeyPickup key;
    private MysteryBoxPickup boxPickup;
    private RailwayTunnel tunnel;
    private GameObject tunnelTrain;
    private float tunnelTrainLaneOffset;
    private RailwayStreetArt streetArt;
    private readonly TrackTrainFormation[] formations = new TrackTrainFormation[2];
    public TrackSectionTemplate Template { get; private set; }
    internal Vector3 WordHuntPosition { get; private set; }
    internal int GroundRouteLane { get; private set; } = -1;

    internal void Configure(int index, int seed, float density, TrackSectionTemplate.Plan plan,
        PowerUpPickup magnetPrefab, PowerUpPickup jumpBootsPrefab, PowerUpPickup scoreMultiplierPrefab,
        KeyPickup keyPrefab, MysteryBoxRun mysteryBox, int entryLane)
    {
        late.PrepareTrains();
        if (streetArt == null)
        {
            streetArt = new RailwayStreetArt(transform);
        }
        streetArt.Configure(index, seed);

        Template = plan.template;
        Encounter earlyEncounter = plan.layout.early;
        Encounter lateEncounter = plan.layout.late;
        int earlyLane = plan.earlyLane;
        int lateLane = plan.lateLane;
        early.Set(earlyLane, earlyEncounter);
        late.Set(lateLane, lateEncounter);
        RailwayTunnel.Section section = plan.section;
        int extraTrainLane = ConfigureTunnel(section, earlyLane, lateLane, lateEncounter);

        // A separate random sequence keeps existing encounter layouts stable.
        var coinRandom = new System.Random(unchecked(seed * 16777619 ^ index * 486187739 ^ 0x5231));
        int earlyCoinLane = index == 0 ? 1 : PickCoinLane(coinRandom, earlyEncounter, earlyLane);
        int lateCoinLane = PickCoinLane(coinRandom, lateEncounter, lateLane);
        if (lateCoinLane == extraTrainLane)
        {
            lateCoinLane = (lateCoinLane + 1) % 3;
            if (lateEncounter != Encounter.None && lateCoinLane == lateLane)
            {
                lateCoinLane = (lateCoinLane + 1) % 3;
            }
        }
        if (lateEncounter == Encounter.RampTrain)
        {
            late.PlaceRoofCoins(rampAndRoofCoins);
        }

        PowerUpPickup selected = (index % 3) switch
        {
            0 => magnetPrefab,
            1 => jumpBootsPrefab,
            _ => scoreMultiplierPrefab
        };
        int pickupLane = earlyCoinLane;
        while ((earlyEncounter != Encounter.None && pickupLane == earlyLane) ||
               (lateEncounter != Encounter.None && pickupLane == lateLane) || pickupLane == extraTrainLane)
        {
            pickupLane = (pickupLane + 1) % 3;
        }
        GroundRouteLane = pickupLane;
        int extraTrainLanes = ConfigureFormations(index, density, plan, pickupLane, entryLane,
            earlyEncounter == Encounter.None ? -1 : earlyLane,
            lateEncounter == Encounter.None ? -1 : lateLane, extraTrainLane);
        PlaceCoinLine(earlyCoins, (extraTrainLanes & (1 << earlyCoinLane)) != 0 ? pickupLane : earlyCoinLane);
        PlaceCoinLine(lateCoins, (extraTrainLanes & (1 << lateCoinLane)) != 0 ? pickupLane : lateCoinLane);
        WordHuntPosition = new Vector3((pickupLane - 1) * 2f, 1.12f, 13f);
        ConfigurePickup(selected, pickupLane);

        // Keep the existing power-ups and give the jetpack its own clear stretch.
        if (index % 9 == 2)
        {
            if (jetpackPickup == null)
            {
                jetpackPickup = PowerUpPickup.CreateJetpack(transform);
            }
            jetpackPickup.transform.localPosition = new Vector3((pickupLane - 1) * 2f, .95f, 15.5f);
            jetpackPickup.ResetForReuse();
        }
        else if (jetpackPickup != null)
        {
            jetpackPickup.gameObject.SetActive(false);
        }
        ConfigureKey(keyPrefab, index, pickupLane);
        ConfigureMysteryBox(mysteryBox, index, pickupLane);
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

    private int ConfigureFormations(int index, float density, TrackSectionTemplate.Plan plan,
        int openLane, int entryLane, int earlyLane, int lateLane, int tunnelLane)
    {
        var random = plan.formationRandom;
        float progression = Mathf.InverseLerp(.45f, .9f, density);
        bool featured = plan.template.featuredRoofs;
        int wanted = plan.trainCount;
        int generated = 0;
        int lanes = 0;
        int firstLane = random.Next(3);
        float firstRoof = -1f;
        for (int offset = 0; offset < 3 && generated < wanted; offset++)
        {
            int lane = (firstLane + offset) % 3;
            if (lane == openLane)
            {
                continue;
            }

            float start = lane == earlyLane ? 10.6f : 2.4f;
            // Leave room to step or jump down from the previous set of roofs.
            if (lane == entryLane)
            {
                start = Mathf.Max(start, 9.5f);
            }
            // The late ramp reaches back into the middle of the chunk. Keep the entire late approach clear.
            float end = lane == lateLane || lane == tunnelLane ? 13.2f : 28.5f;
            bool ramp = generated == 0 && (featured || random.NextDouble() < .28f) &&
                end - start >= TrackTrainFormation.RampLength + RailwayTrain.CoachLength;
            if (generated == 1 && firstRoof >= start && firstRoof + RailwayTrain.CoachLength <= end)
            {
                start = firstRoof;
            }
            float roofStart = start + (ramp ? TrackTrainFormation.RampLength : 0f);
            int capacity = Mathf.FloorToInt((end - roofStart) / RailwayTrain.CoachLength);
            if (capacity < 1)
            {
                continue;
            }

            int preferredLength = 1 + random.Next(1 + Mathf.RoundToInt(progression * 2f));
            if (featured)
            {
                preferredLength = progression > .70f ? 3 : 2;
            }
            if (formations[generated] == null)
            {
                Coin template = earlyCoins.Length == 0 ? null : earlyCoins[0];
                formations[generated] = new TrackTrainFormation(transform, late.TrainTemplate, template, generated);
            }
            formations[generated].Set(lane, start, Mathf.Min(capacity, preferredLength), ramp, (index + generated) % 4);
            if (generated == 0)
            {
                firstRoof = roofStart;
            }
            lanes |= 1 << lane;
            generated++;
        }

        for (int unused = generated; unused < formations.Length; unused++)
        {
            formations[unused]?.Hide();
        }
        return lanes;
    }

    private void ConfigureMysteryBox(MysteryBoxRun box, int index, int lane)
    {
        if (!box.ShouldSpawn(index))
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

        // In shared chunks, collect the box before the jetpack leaves the ground.
        float distance = index % 9 == 2 ? 11.1f : 28f;
        boxPickup.Place(box, lane, distance);
    }

    private int ConfigureTunnel(RailwayTunnel.Section section, int earlyLane, int lateLane, Encounter lateEncounter)
    {
        if (section != RailwayTunnel.Section.OpenAir && tunnel == null)
        {
            tunnel = RailwayTunnel.Create(transform);
        }
        if (tunnel != null)
        {
            tunnel.Configure(section);
        }

        bool needsTrain = section == RailwayTunnel.Section.Entrance &&
            lateEncounter != Encounter.Train && lateEncounter != Encounter.RampTrain;
        if (!needsTrain)
        {
            if (tunnelTrain != null)
            {
                tunnelTrain.SetActive(false);
            }
            return -1;
        }

        // Share one of the encounter lanes when possible, leaving an entirely open lane.
        int lane = earlyLane == lateLane ? (lateLane + 1) % 3 : earlyLane;
        if (tunnelTrain == null)
        {
            tunnelTrain = late.AddTrain(transform);
        }
        Vector3 position = tunnelTrain.transform.localPosition;
        position.x += (lane - 1) * RunnerController.LaneSpacing - tunnelTrainLaneOffset;
        tunnelTrainLaneOffset = (lane - 1) * RunnerController.LaneSpacing;
        tunnelTrain.transform.localPosition = position;
        tunnelTrain.SetActive(true);
        return lane;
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
}
