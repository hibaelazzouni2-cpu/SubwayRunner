using System;
using UnityEngine;

[Serializable]
internal sealed class ChunkPool
{
    [SerializeField] private TrackChunk[] chunks;
    [SerializeField] private int[] assignedIndices;

    internal void Initialize(TrackChunk prefab, TrackChunk firstChunk, Transform parent, int capacity)
    {
        chunks = new TrackChunk[capacity];
        assignedIndices = new int[capacity];

        for (int slot = 0; slot < capacity; slot++)
        {
            TrackChunk chunk = slot == 0 ? firstChunk : UnityEngine.Object.Instantiate(prefab, parent);
            chunk.name = $"Track Chunk Pool {slot}";
            chunk.gameObject.SetActive(false);
            chunks[slot] = chunk;
            assignedIndices[slot] = -1;
        }
    }

    internal void SetWindow(int first, int last, int seed, DifficultyCurve difficulty,
        PowerUpPickup magnetPrefab, PowerUpPickup jumpBootsPrefab, PowerUpPickup scoreMultiplierPrefab,
        KeyPickup keyPrefab, MysteryBoxRun mysteryBox)
    {
        for (int slot = 0; slot < chunks.Length; slot++)
        {
            int index = assignedIndices[slot];
            if (index < first || index > last)
            {
                chunks[slot].gameObject.SetActive(false);
            }
        }

        for (int index = first; index <= last; index++)
        {
            int slot = index % chunks.Length;
            TrackChunk chunk = chunks[slot];
            if (assignedIndices[slot] != index)
            {
                float distance = index * TrackGenerator.ChunkLength;
                chunk.transform.localPosition = Vector3.forward * distance;
                chunk.Configure(index, seed, difficulty.ObstacleDensity(distance),
                    magnetPrefab, jumpBootsPrefab, scoreMultiplierPrefab, keyPrefab, mysteryBox);
                assignedIndices[slot] = index;
            }

            chunk.gameObject.SetActive(true);
        }
    }
}
