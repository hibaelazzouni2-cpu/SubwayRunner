using UnityEngine;

internal sealed class RailwayStreetArt
{
    private const int DesignCount = 6;
    private static readonly Mesh[] panels = new Mesh[DesignCount];
    private static Material paint;
    private static Material frame;
    private static Material enamel;
    private readonly MeshFilter[] wallPanels = new MeshFilter[6];

    internal RailwayStreetArt(Transform parent)
    {
        EnsureMaterials();
        for (int side = 0; side < 2; side++)
        {
            float sign = side == 0 ? -1f : 1f;
            for (int position = 0; position < 3; position++)
            {
                int slot = side * 3 + position;
                bool poster = position == 2;
                var size = poster ? new Vector2(1.05f, 1.40f) : new Vector2(4.5f, 2.05f);
                float z = position == 0 ? 5.15f + side * 1.15f : position == 1 ? 19.0f + side * 3.4f : 26.3f;
                float y = poster ? 2.45f : 2.66f;
                Vector3 mount = new Vector3(sign * 4.46f, y, z);
                Quaternion facing = Quaternion.Euler(0f, sign * 90f, 0f);
                VisualBox(parent, "Inset mural frame", mount, facing,
                    new Vector3(size.x + .10f, size.y + .10f, .14f), frame);
                wallPanels[slot] = Panel(parent, poster ? "Railway poster" : "Street-art mural",
                    mount - Vector3.right * sign * .078f, facing, size);
            }

            VisualBox(parent, "Trackside junction cabinet", new Vector3(sign * 4.18f, .70f, 12.2f + 5.1f * side),
                Quaternion.identity, new Vector3(.47f, 1.35f, .70f), frame);
            VisualBox(parent, "Enamel cabinet door", new Vector3(sign * 3.938f, .76f, 12.2f + 5.1f * side),
                Quaternion.identity, new Vector3(.025f, 1.07f, .53f), enamel);
        }
    }

    internal void Configure(int chunkIndex, int seed)
    {
        int first = (int)(unchecked((uint)chunkIndex * 747796405u + (uint)seed) % DesignCount);
        for (int i = 0; i < wallPanels.Length; i++)
        {
            wallPanels[i].sharedMesh = Design((first + i) % DesignCount);
        }
    }

    internal static void DecorateTrain(Transform parent, Bounds carriage, int design)
    {
        EnsureMaterials();
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 position = new Vector3(side < 0 ? carriage.min.x - .016f : carriage.max.x + .016f,
                carriage.min.y + .58f, carriage.center.z + .27f);
            MeshFilter decal = Panel(parent, "Train-side street art", position,
                Quaternion.Euler(0f, -side * 90f, 0f), new Vector2(2.04f, .70f));
            decal.sharedMesh = Design((design + (side + 1)) % DesignCount);
        }
    }

    private static void EnsureMaterials()
    {
        if (paint != null)
        {
            return;
        }

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        paint = MakeMaterial(lit, "Railway mural atlas", new Color(.88f, .90f, .91f), .18f);
        paint.mainTexture = Resources.Load<Texture2D>("RailwayArt/RailwayMurals");
        frame = MakeMaterial(lit, "Graphite railway fittings", new Color(.18f, .24f, .29f), .33f);
        enamel = MakeMaterial(lit, "Petrol enamel", new Color(.19f, .44f, .48f), .42f);
    }

    private static Material MakeMaterial(Shader shader, string label, Color color, float smoothness)
    {
        var material = new Material(shader) { name = label, hideFlags = HideFlags.HideAndDontSave };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    private static Mesh Design(int design)
    {
        if (panels[design] != null)
        {
            return panels[design];
        }

        // Keep the atlas gutters outside the UV rectangle to avoid bleeding between murals.
        float x = design % 3 * 624f + 17f;
        float y = design / 3 * 336f + 17f;
        float u0 = x / 1872f;
        float u1 = (x + 590f) / 1872f;
        float v0 = 1f - (y + 302f) / 672f;
        float v1 = 1f - y / 672f;
        var mesh = new Mesh
        {
            name = "Street-art panel " + (design + 1),
            hideFlags = HideFlags.HideAndDontSave,
            vertices = new[]
            {
                new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f),
                new Vector3(.5f, .5f), new Vector3(-.5f, .5f)
            },
            triangles = new[] { 0, 2, 1, 0, 3, 2 },
            uv = new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) }
        };
        mesh.RecalculateNormals();
        panels[design] = mesh;
        return mesh;
    }

    private static MeshFilter Panel(Transform parent, string label, Vector3 position, Quaternion rotation, Vector2 size)
    {
        var panel = new GameObject(label);
        panel.transform.SetParent(parent, false);
        panel.transform.SetLocalPositionAndRotation(position, rotation);
        panel.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = panel.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = paint;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return panel.AddComponent<MeshFilter>();
    }

    private static void VisualBox(Transform parent, string label, Vector3 position, Quaternion rotation,
        Vector3 size, Material material)
    {
        var part = new GameObject(label);
        part.transform.SetParent(parent, false);
        part.transform.SetLocalPositionAndRotation(position, rotation);
        part.transform.localScale = size;
        part.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }
}
