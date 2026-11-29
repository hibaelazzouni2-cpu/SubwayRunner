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

    internal void Configure(int index, int seed, float density)
    {
        var random = new System.Random(unchecked(seed * 486187739 ^ index * 16777619));

        // Each encounter occupies one lane. Any two successive encounters share an open lane.
        Encounter earlyEncounter = index > 0 && random.NextDouble() < density
            ? PickSmallObstacle(random) : Encounter.None;
        early.Set(random.Next(3), earlyEncounter);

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

        late.Set(random.Next(3), lateEncounter);
    }

    private static Encounter PickSmallObstacle(System.Random random)
    {
        return random.Next(2) == 0 ? Encounter.JumpBarrier : Encounter.RollPanel;
    }
}