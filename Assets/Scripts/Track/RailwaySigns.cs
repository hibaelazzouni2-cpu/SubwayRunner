using UnityEngine;

internal sealed class RailwaySigns
{
    internal enum Aspect { Stop, Caution, Clear }

    private readonly GameObject warning;
    private readonly GameObject signal;
    private readonly MeshRenderer[] lamps = new MeshRenderer[3];
    private readonly Material[] litMaterials;
    private readonly Material housing;

    internal RailwaySigns(Transform chunk, Material housing, Material yellow, Material red, Material amber, Material green)
    {
        this.housing = housing;
        litMaterials = new[] { red, amber, green };
        Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        Mesh sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        Transform signRoot = CreatePart(chunk, "Railway crossing warning", new Vector3(-3.45f, 0f, 12f));
        warning = signRoot.gameObject;
        Render(signRoot, "Post", cube, housing, new Vector3(0f, 0.85f, 0f), new Vector3(0.1f, 1.7f, 0.1f));
        Render(signRoot, "Dark border", cube, housing, new Vector3(0f, 1.78f, 0f),
            new Vector3(0.74f, 0.74f, 0.10f)).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Render(signRoot, "Yellow diamond", cube, yellow, new Vector3(0f, 1.78f, -0.055f),
            new Vector3(0.65f, 0.65f, 0.03f)).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        for (int side = -1; side <= 1; side += 2)
        {
            Render(signRoot, "Crossbuck stroke", cube, housing, new Vector3(0f, 1.78f, -0.08f),
                new Vector3(0.56f, 0.095f, 0.03f)).transform.localRotation = Quaternion.Euler(0f, 0f, side * 45f);
        }

        Transform signalRoot = CreatePart(chunk, "Three-aspect railway signal", new Vector3(3.45f, 0f, 13f));
        signal = signalRoot.gameObject;
        Render(signalRoot, "Mast", cube, housing, new Vector3(0f, 0.96f, 0f), new Vector3(0.13f, 1.92f, 0.13f));
        Render(signalRoot, "Signal head", cube, housing, new Vector3(0f, 1.99f, 0f), new Vector3(0.47f, 0.98f, 0.27f));
        for (int i = 0; i < lamps.Length; i++)
        {
            lamps[i] = Render(signalRoot, ((Aspect)i).ToString(), sphere, housing,
                new Vector3(0f, 2.29f - i * 0.3f, -0.14f), new Vector3(0.27f, 0.27f, 0.09f));
        }
    }

    internal void Set(bool showWarning, bool showSignal, Aspect aspect)
    {
        warning.SetActive(showWarning);
        signal.SetActive(showSignal);
        for (int i = 0; i < lamps.Length; i++)
        {
            lamps[i].sharedMaterial = i == (int)aspect ? litMaterials[i] : housing;
        }
    }

    private static Transform CreatePart(Transform parent, string name, Vector3 position)
    {
        Transform part = new GameObject(name).transform;
        part.SetParent(parent, false);
        part.localPosition = position;
        return part;
    }

    private static MeshRenderer Render(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 size)
    {
        Transform part = CreatePart(parent, name, position);
        part.localScale = size;
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = part.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }
}
