using System;
using UnityEngine;

/// <summary>Reusable 30 m layout. Each row is a pair of encounter slots on the shared track prefab.</summary>
[CreateAssetMenu(menuName = "Subway Runner/Track Section")]
public sealed class TrackSectionTemplate : ScriptableObject
{
    internal enum Theme { ClearTrack, Trains, JumpBarriers, RollPanels, Ramps, TrainRoofs, Tunnels, MixedObstaclesAndPowerUps }

    [Serializable]
    internal struct Layout
    {
        public TrackChunk.Encounter early;
        public TrackChunk.Encounter late;
    }

    [SerializeField] internal Theme theme;
    [SerializeField] internal float length = TrackGenerator.ChunkLength;
    [SerializeField] internal Layout[] layouts;
    [SerializeField] internal bool featuredRoofs;
    [SerializeField] internal bool tunnel;
    [SerializeField] internal bool allowFormations = true;

    // Index by theme, never by the unspecified Resources.LoadAll order.
    internal static TrackSectionTemplate[] LoadSet()
    {
        var set = new TrackSectionTemplate[Enum.GetValues(typeof(Theme)).Length];
        int[] requiredRows = { 1, 4, 3, 3, 3, 15, 15, 2 };
        foreach (var template in Resources.LoadAll<TrackSectionTemplate>("TrackSections"))
        {
            int key = (int)template.theme;
            if (set[key] || template.length != TrackGenerator.ChunkLength || template.layouts == null || template.layouts.Length != requiredRows[key])
                throw new InvalidOperationException($"Invalid or duplicate track section: {template.name}");
            set[key] = template;
        }
        foreach (Theme theme in Enum.GetValues(typeof(Theme)))
            if (!set[(int)theme]) throw new InvalidOperationException($"Missing track section: {theme}");
        return set;
    }

    internal readonly struct Plan
    {
        internal readonly TrackSectionTemplate template;
        internal readonly Layout layout;
        internal readonly int earlyLane, lateLane;
        internal readonly System.Random formationRandom;
        internal readonly int trainCount;
        internal readonly RailwayTunnel.Section section;

        internal Plan(TrackSectionTemplate[] set, int index, int seed, float density)
        {
            // Retain the original two random streams and draw order, including empty slots.
            var random = new System.Random(unchecked(seed * 486187739 ^ index * 16777619));
            int first = index > 0 && random.NextDouble() < density ? 1 + random.Next(2) : 0;
            earlyLane = random.Next(3);
            int second = index == 0 ? 1 : 0;
            if (index > 0 && random.NextDouble() < density)
            {
                double choice = random.NextDouble();
                second = choice < .18 ? 4 : choice < .62 ? 3 : 1 + random.Next(2);
            }
            lateLane = random.Next(3);

            var environment = RailwayTunnel.SectionAt(index);
            bool featured = index % 6 == 1 && environment == RailwayTunnel.Section.OpenAir;
            formationRandom = new System.Random(unchecked(seed * 713131 ^ index * 6151 ^ 0x4A61));
            float progress = Mathf.InverseLerp(.45f, .9f, density);
            int wanted = index == 0 || (!featured && formationRandom.NextDouble() >= Mathf.Lerp(.55f, .98f, progress))
                ? 0 : featured || formationRandom.NextDouble() < Mathf.Lerp(.18f, .72f, progress) ? 2 : 1;

            Theme selected;
            int row;
            if (environment != RailwayTunnel.Section.OpenAir || featured)
            {
                selected = featured ? Theme.TrainRoofs : Theme.Tunnels;
                row = first * 5 + second;
            }
            else if (second == 4) { selected = Theme.Ramps; row = first; }
            else if (second == 3) { selected = Theme.Trains; row = first; }
            else if (first == 0 && second == 0)
            {
                selected = wanted == 0 ? Theme.ClearTrack : Theme.Trains;
                row = wanted == 0 ? 0 : 3;
            }
            else if (first != 0 && second != 0 && first != second)
            {
                selected = Theme.MixedObstaclesAndPowerUps;
                row = first - 1;
            }
            else
            {
                selected = first == 1 || second == 1
                    ? Theme.JumpBarriers : Theme.RollPanels;
                row = first == 0 ? 0 : second == 0 ? 1 : 2;
            }
            template = set[(int)selected];
            layout = template.layouts[row];
            section = template.tunnel ? environment : RailwayTunnel.Section.OpenAir;
            trainCount = template.allowFormations ? wanted : 0;
        }
    }
}
