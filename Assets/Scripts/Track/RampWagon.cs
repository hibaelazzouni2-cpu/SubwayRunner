using System.Collections.Generic;
using UnityEngine;

public sealed class RampWagon : MonoBehaviour
{
    private const float InnerHalfWidth = .77f;
    private const float OuterHalfWidth = .94f;
    // Indices match WagonPalette.asset.
    const int Green = 0, Trim = 1, Cream = 2, Sand = 3, LightSand = 4, DarkSand = 5,
        Rock = 6, Blue = 7, Bogie = 8;
    public Color green = new Color32(125, 194, 42, 255);
    public Color trim = new Color32(94, 156, 28, 255);
    public Color cream = new Color32(232, 221, 191, 255);
    public Color sand = new Color32(184, 130, 90, 255);
    public Color lightSand = new Color32(201, 149, 104, 255);
    public Color darkSand = new Color32(168, 116, 77, 255);
    public Color rock = new Color32(107, 68, 35, 255);
    public Color blue = new Color32(59, 110, 168, 255);
    public Color bogie = new Color32(52, 58, 66, 255);

    [SerializeField, HideInInspector] float length = 6.86f, rise = 2.6f;
    [SerializeField, HideInInspector] MeshFilter shell;
    [SerializeField, HideInInspector] WagonCargoRocks rocks;
    static readonly Dictionary<Vector2, Geometry> designs = new();

    sealed class Geometry
    {
        internal Mesh deck, walls, frame;
    }

    internal static void Build(Transform root, float laneX, float start, float end, float top)
    {
        const float threshold = .025f;
        var wagon = new GameObject("Walkable train ramp");
        wagon.transform.SetParent(root, false);
        wagon.transform.localPosition = new Vector3(laneX, threshold, start);
        var view = wagon.AddComponent<RampWagon>();
        view.length = end - start;
        view.rise = top - threshold;
        Geometry geometry = view.GetGeometry();

        // Preserve the original continuous slope and lateral contact surfaces.
        wagon.AddComponent<TrainWalkableSurface>();
        wagon.AddComponent<MeshCollider>().sharedMesh = geometry.deck;
        var body = new GameObject("Open green freight wagon");
        body.transform.SetParent(wagon.transform, false);
        body.AddComponent<TrainWalkableSurface>();
        body.AddComponent<MeshCollider>().sharedMesh = geometry.walls;
        view.Rebuild();
    }

    Geometry GetGeometry()
    {
        Vector2 key = new(length, rise);
        if (!designs.TryGetValue(key, out Geometry geometry) || !geometry.frame)
            designs[key] = geometry = CreateGeometry(length, rise);
        return geometry;
    }

    [ContextMenu("Rebuild Wagon Visuals")]
    void Rebuild()
    {
        Material[] materials = Resources.Load<WagonPalette>("WagonPalette").finishes;
        if (!shell)
        {
            var model = new GameObject("Cargo and ramp", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(transform, false);
            shell = model.GetComponent<MeshFilter>();
        }
        shell.sharedMesh = GetGeometry().frame;
        var renderer = shell.GetComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        Color[] colors = { green, trim, cream, sand, lightSand, darkSand, rock, blue, bogie };
        var block = new MaterialPropertyBlock();
        for (int i = 0; i < colors.Length; i++)
        {
            block.SetColor("_BaseColor", colors[i]);
            renderer.SetPropertyBlock(block, i);
        }

        if (!rocks)
        {
            rocks = new GameObject("Cargo rocks").AddComponent<WagonCargoRocks>();
            rocks.transform.SetParent(transform, false);
        }
        block.SetColor("_BaseColor", rock);
        for (int i = 0; i < 5; i++)
        {
            if (rocks.transform.childCount <= i)
            {
                var chunk = new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer));
                chunk.transform.SetParent(rocks.transform, false);
                chunk.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            }
            var stone = rocks.transform.GetChild(i).GetComponent<MeshRenderer>();
            stone.sharedMaterial = materials[Rock];
            stone.SetPropertyBlock(block);
        }
        rocks.Scatter(length, rise);
    }

    private static Geometry CreateGeometry(float length, float rise)
    {
        var deck = new MeshBuilder(1);
        deck.Quad(0, new Vector3(-InnerHalfWidth, 0f, 0f), new Vector3(-InnerHalfWidth, rise, length),
            new Vector3(InnerHalfWidth, rise, length), new Vector3(InnerHalfWidth, 0f, 0f));

        var frame = new MeshBuilder(9);
        var walls = new MeshBuilder(1);
        const float entrance = .23f;
        float wallEnd = length - .29f;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float inward = sign * InnerHalfWidth;
            float outward = sign * OuterHalfWidth;
            float middle = (entrance + wallEnd) * .5f;
            AddWall(frame, walls, inward, outward, entrance, middle,
                WallHeight(entrance, length, rise), WallHeight(middle, length, rise));
            AddWall(frame, walls, inward, outward, middle, wallEnd,
                WallHeight(middle, length, rise), WallHeight(wallEnd, length, rise));


            // Two framed inset panels on the outside of each wall.
            for (int i = 0; i < 2; i++)
            {
                float z = length * (.56f + .26f * i);
                float y = .85f + rise * (.21f + .12f * i);
                frame.Box(Trim, new(outward + sign * .012f, y, z), new(.035f, .84f, length * .224f));
                frame.Box(Cream, new(outward + sign * .031f, y, z), new(.012f, .71f, length * .202f));
            }
        }

        // A flared apron meets the sand at the same grade as the walkable mesh.
        Vector3 Point(float x, float t, float lift = 0) => new(x, rise * t + lift, length * t);
        const float join = .41f;
        frame.Quad(Trim, Point(-.99f, 0), Point(-.985f, .035f), Point(.985f, .035f), Point(.99f, 0));
        frame.Quad(Cream, Point(-.81f, .035f), Point(-.64f, join), Point(.64f, join), Point(.81f, .035f));
        for (int side = -1; side <= 1; side += 2)
        {
            frame.Quad(Green, Point(side * .81f, .035f), Point(side * .64f, join),
                Point(side * .77f, join), Point(side * .985f, .035f), side < 0);
        }

        // Shared grid edges keep the faceted sand watertight. Both ends meet the deck.
        Vector3 Grain(int col, int row)
        {
            float x = (col - 3) * InnerHalfWidth / 3;
            float t = Mathf.Lerp(join, 1, row / 9f);
            if (row == 0 || row == 9) return Point(x, t);
            float wave = Mathf.Sin(col * 2.3f + row * 3.8f);
            if (col > 0 && col < 6) x += .064f * wave;
            return Point(x, t + .012f * wave, .013f + .032f * wave);
        }
        for (int row = 0; row < 9; row++)
        for (int col = 0; col < 6; col++)
        {
            int finish = (col - 1)*(col - 1) + (row - 3)*(row - 3) <= 2 ? LightSand :
                Mathf.Abs(col - 4) + Mathf.Abs(row - 6) <= 1 ? DarkSand : Sand;
            frame.Quad(finish, Grain(col, row), Grain(col, row + 1),
                Grain(col + 1, row + 1), Grain(col + 1, row));
        }

        // Close the underside at the transition, leaving the running surface unobstructed.
        frame.Quad(Green, Point(-.77f, join, -.12f), Point(-.77f, join),
            Point(.77f, join), Point(.77f, join, -.12f));
        frame.Box(Blue, new(0, .36f, length * .58f), new(1.93f, .19f, length * .76f));
        foreach (float t in new[] { .32f, .82f })
            frame.Box(Bogie, new(0, .145f, length * t), new(1.8f, .29f, .88f));
        // Keep the far lip low where the runner crosses onto the next coach.
        frame.Box(Green, new(0, rise * .5f, length - .11f), new(1.84f, rise, .12f));
        frame.Box(Trim, new(0, rise, length - .11f), new(1.86f, .045f, .13f));

        return new Geometry
        {
            deck = deck.Finish("Freight wagon continuous deck"),
            frame = frame.Finish("Green sand wagon"),
            walls = walls.Finish("Freight wagon side-wall colliders")
        };
    }

    private static float WallHeight(float z, float length, float rise) =>
        rise * z / length + Mathf.Lerp(1.05f, .22f, Mathf.InverseLerp(length * .63f, length, z));

    private static void AddWall(MeshBuilder frame, MeshBuilder walls, float inside, float outside,
        float start, float end, float lowTop, float highTop)
    {
        const float floor = .34f;
        Vector3 insideStart = new(inside, floor, start);
        Vector3 insideEnd = new(inside, floor, end);
        Vector3 insideTopEnd = new(inside, highTop, end);
        Vector3 insideTopStart = new(inside, lowTop, start);
        Vector3 offset = Vector3.right * (outside - inside);
        bool right = inside > 0f;
        // The inner face supplies only lateral contact, leaving the wagon entrance open.
        frame.Quad(Green, insideStart, insideEnd, insideTopEnd, insideTopStart, !right);
        frame.Quad(Green, insideStart + offset, insideEnd + offset, insideTopEnd + offset, insideTopStart + offset, right);
        walls.Quad(0, insideStart, insideEnd, insideTopEnd, insideTopStart, !right);
        walls.Quad(0, insideStart + offset, insideEnd + offset, insideTopEnd + offset, insideTopStart + offset, !right);
        frame.Quad(Green, insideStart, insideTopStart, insideTopStart + offset, insideStart + offset, !right);
        frame.Quad(Green, insideEnd, insideTopEnd, insideTopEnd + offset, insideEnd + offset, right);
        Vector3 lip = Vector3.right * (right ? .022f : -.022f);
        Vector3 a = insideTopStart - lip, b = insideTopEnd - lip;
        Vector3 width = offset + 2 * lip, up = Vector3.up * .065f;
        frame.Quad(Trim, a + up, b + up, b + width + up, a + width + up, !right);
        frame.Quad(Trim, a, b, b + up, a + up, !right);
        frame.Quad(Trim, a + width, b + width, b + width + up, a + width + up, right);
        frame.Quad(Trim, a, a + up, a + width + up, a + width, !right);
        frame.Quad(Trim, b, b + up, b + width + up, b + width, right);
    }

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> points = new();
        private readonly List<int>[] triangles;

        internal MeshBuilder(int materialCount)
        {
            triangles = new List<int>[materialCount];
            for (int i = 0; i < materialCount; i++)
            {
                triangles[i] = new List<int>();
            }
        }

        internal void Quad(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool reverse = false)
        {
            int first = points.Count;
            points.Add(a);
            points.Add(reverse ? d : b);
            points.Add(c);
            points.Add(reverse ? b : d);
            triangles[material].AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        internal void Box(int material, Vector3 center, Vector3 size)
        {
            Vector3 a = center - size * .5f;
            Vector3 b = center + size * .5f;
            Vector3 lowLeftBack = new(a.x, a.y, a.z);
            Vector3 lowRightBack = new(b.x, a.y, a.z);
            Vector3 lowLeftFront = new(a.x, a.y, b.z);
            Vector3 lowRightFront = new(b.x, a.y, b.z);
            Vector3 highLeftBack = new(a.x, b.y, a.z);
            Vector3 highRightBack = new(b.x, b.y, a.z);
            Vector3 highLeftFront = new(a.x, b.y, b.z);
            Vector3 highRightFront = new(b.x, b.y, b.z);
            Quad(material, lowLeftBack, highLeftBack, highRightBack, lowRightBack);
            Quad(material, lowRightFront, highRightFront, highLeftFront, lowLeftFront);
            Quad(material, lowLeftFront, highLeftFront, highLeftBack, lowLeftBack);
            Quad(material, lowRightBack, highRightBack, highRightFront, lowRightFront);
            Quad(material, highLeftBack, highLeftFront, highRightFront, highRightBack);
            Quad(material, lowLeftFront, lowLeftBack, lowRightBack, lowRightFront);
        }

        internal Mesh Finish(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++)
            {
                mesh.SetTriangles(triangles[i], i);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
