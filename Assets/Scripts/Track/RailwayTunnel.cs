using System.Collections.Generic;
using UnityEngine;

internal sealed class RailwayTunnel : MonoBehaviour
{
    internal enum Section { OpenAir, Entrance, Exit }

    private const float HalfWidth = 4.55f;
    private const float SpringHeight = 4.0f;
    private const float ArchRise = 3.05f;
    private const float ShellThickness = .42f;
    private const int ArchSegments = 16;

    private static Material concrete;
    private static Material limestone;
    private static Material glazedTile;
    private static Material steel;
    private static Material lamp;
    private static Material safetyPaint;

    private readonly List<Mesh> meshes = new();
    private GameObject entrance;
    private GameObject exit;

    // Begin two chunks after the pickup chunk, leaving clearance even at maximum speed.
    internal static Section SectionAt(int index)
    {
        return (index % 9) switch
        {
            4 => Section.Entrance,
            5 => Section.Exit,
            _ => Section.OpenAir
        };
    }

    internal static RailwayTunnel Create(Transform chunk)
    {
        var shell = new GameObject("Railway Tunnel");
        shell.transform.SetParent(chunk, false);
        var tunnel = shell.AddComponent<RailwayTunnel>();
        tunnel.Build();
        return tunnel;
    }

    internal void Configure(Section section)
    {
        entrance.SetActive(section == Section.Entrance);
        exit.SetActive(section == Section.Exit);
        gameObject.SetActive(section != Section.OpenAir);
    }

    private void Build()
    {
        if (concrete == null)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            concrete = MakeMaterial(lit, "Tunnel concrete", new Color(.40f, .39f, .34f), .30f);
            limestone = MakeMaterial(lit, "Portal limestone", new Color(.73f, .65f, .52f), .30f);
            glazedTile = MakeMaterial(lit, "Glazed tunnel tile", new Color(.19f, .34f, .34f), .48f);
            steel = MakeMaterial(lit, "Tunnel hardware", new Color(.15f, .17f, .16f), .5f);
            safetyPaint = MakeMaterial(lit, "Safety line", new Color(.95f, .61f, .17f), .32f);
            lamp = MakeMaterial(lit, "Warm white lamps", new Color(.96f, .87f, .69f), .38f);
            lamp.SetColor("_EmissionColor", new Color(2.45f, 1.95f, 1.30f));
            lamp.EnableKeyword("_EMISSION");
        }

        Mesh shell = BuildArch(0f, TrackGenerator.ChunkLength, 0f, ShellThickness);
        gameObject.AddComponent<MeshFilter>().sharedMesh = shell;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = concrete;
        gameObject.AddComponent<MeshCollider>().sharedMesh = shell;

        // Keep the trim face slightly ahead of the shell's end cap.
        entrance = BuildPortal("Tunnel Entrance", -.025f, .82f);
        exit = BuildPortal("Tunnel Exit", TrackGenerator.ChunkLength - .82f, TrackGenerator.ChunkLength + .025f);

        for (int side = -1; side <= 1; side += 2)
        {
            Block(transform, "Wall tile", new Vector3(side * 4.49f, .84f, 15f),
                new Vector3(.13f, 1.68f, TrackGenerator.ChunkLength), glazedTile);
            Block(transform, "Safety stripe", new Vector3(side * 4.40f, 1.68f, 15f),
                new Vector3(.06f, .075f, TrackGenerator.ChunkLength), safetyPaint);
            Block(transform, "Cable trunk", new Vector3(side * 4.48f, 2.25f, 15f),
                new Vector3(.11f, .14f, TrackGenerator.ChunkLength), steel);
        }

        for (int bay = 0; bay < 5; bay++)
        {
            float z = 3f + bay * 6f;
            Mesh rib = BuildArch(z - .09f, z + .09f, -.13f, .00f);
            MeshPart(transform, "Arch rib", rib, limestone);
            Block(transform, "Lamp mounting", new Vector3(0f, 6.80f, z),
                new Vector3(.68f, .17f, 1.9f), steel);
            Block(transform, "Ceiling luminaire", new Vector3(0f, 6.68f, z),
                new Vector3(.48f, .10f, 1.7f), lamp);
            var lightObject = new GameObject("Tunnel lighting");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 5.35f, z);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 11.5f;
            light.intensity = 8.5f;
            light.color = new Color(1f, .90f, .74f);
            light.shadows = LightShadows.None;
        }
    }

    private GameObject BuildPortal(string label, float start, float end)
    {
        var portal = new GameObject(label);
        portal.transform.SetParent(transform, false);
        MeshPart(portal.transform, "Stone portal arch", BuildArch(start, end, -.12f, .75f), limestone);
        for (int side = -1; side <= 1; side += 2)
        {
            Block(portal.transform, "Portal footing", new Vector3(side * 4.87f, .43f, (start + end) * .5f),
                new Vector3(.85f, .86f, end - start), limestone);
            Block(portal.transform, "Portal beacon", new Vector3(side * 4.35f, 2.82f, (start + end) * .5f),
                new Vector3(.16f, .42f, .22f), lamp);
        }
        return portal;
    }

    private Mesh BuildArch(float start, float end, float innerOffset, float outerOffset)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int edge = 0; edge < ArchSegments + 2; edge++)
        {
            Vector2 innerA = Profile(edge, innerOffset);
            Vector2 innerB = Profile(edge + 1, innerOffset);
            Vector2 outerA = Profile(edge, outerOffset);
            Vector2 outerB = Profile(edge + 1, outerOffset);
            Quad(vertices, triangles, At(innerA, start), At(innerB, start), At(innerB, end), At(innerA, end));
            Quad(vertices, triangles, At(outerB, start), At(outerA, start), At(outerA, end), At(outerB, end));
            Quad(vertices, triangles, At(innerA, start), At(outerA, start), At(outerB, start), At(innerB, start));
            Quad(vertices, triangles, At(innerB, end), At(outerB, end), At(outerA, end), At(innerA, end));
        }

        var mesh = new Mesh { name = "Railway arch" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        meshes.Add(mesh);
        return mesh;
    }

    private static Vector2 Profile(int point, float offset)
    {
        float width = HalfWidth + offset;
        if (point == 0 || point == ArchSegments + 2)
        {
            return new Vector2(point == 0 ? -width : width, -.15f);
        }

        float angle = Mathf.PI * (point - 1) / ArchSegments;
        return new Vector2(-Mathf.Cos(angle) * width, SpringHeight + Mathf.Sin(angle) * (ArchRise + offset));
    }

    private static Vector3 At(Vector2 point, float z) => new Vector3(point.x, point.y, z);

    private static void Quad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int index = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        triangles.Add(index);
        triangles.Add(index + 1);
        triangles.Add(index + 2);
        triangles.Add(index);
        triangles.Add(index + 2);
        triangles.Add(index + 3);
    }

    private static void MeshPart(Transform parent, string label, Mesh mesh, Material material)
    {
        var part = new GameObject(label);
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void Block(Transform parent, string label, Vector3 position, Vector3 size, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = label;
        part.GetComponent<Collider>().enabled = false;
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Material MakeMaterial(Shader shader, string label, Color color, float smoothness)
    {
        var material = new Material(shader) { name = label, hideFlags = HideFlags.HideAndDontSave };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in meshes)
        {
            Destroy(mesh);
        }
    }
}
