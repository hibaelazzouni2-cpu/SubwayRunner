using UnityEngine;
using UnityEngine.Rendering;

internal static class RewardModels
{
    internal static readonly Color Gold = new Color32(255, 190, 45, 255);
    private static readonly Color Pink = new Color32(255, 65, 145, 255);
    private static readonly Color Cyan = new Color32(51, 239, 244, 255);
    private static readonly Color Violet = new Color32(108, 62, 220, 255);
    private static readonly Color Navy = new Color32(30, 32, 86, 255);

    internal static Material CreateMaterial()
    {
        Material asset = Resources.Load<Material>("Runner Reward");
        if (asset != null)
        {
            return new Material(asset);
        }

        Shader shader = GraphicsSettings.currentRenderPipeline == null
            ? Shader.Find("Unlit/Color")
            : Shader.Find("Universal Render Pipeline/Unlit");
        return new Material(shader);
    }

    internal static Transform CreateHoverboard(Transform parent, Material material, int layer)
    {
        Transform board = Group(parent, "Hoverboard");
        Part(board, "Underside", new Vector3(0f, -0.02f, 0f), new Vector3(0.78f, 0.18f, 1.95f), Navy, material, layer, true);
        Part(board, "Pink deck", new Vector3(0f, 0.04f, 0f), new Vector3(0.82f, 0.14f, 2f), Pink, material, layer, true);
        Part(board, "Grip pad", new Vector3(0f, 0.10f, 0f), new Vector3(0.50f, 0.065f, 1.40f), Violet, material, layer, true);
        Part(board, "Nose light", new Vector3(0f, 0.10f, 0.70f), new Vector3(0.36f, 0.06f, 0.28f), Cyan, material, layer, true);
        Part(board, "Tail light", new Vector3(0f, 0.10f, -0.70f), new Vector3(0.36f, 0.06f, 0.28f), Gold, material, layer, true);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(board, "Hover rail", new Vector3(side * 0.28f, -0.07f, 0f),
                new Vector3(0.12f, 0.09f, 1.14f), Cyan, material, layer, true);
        }

        return board;
    }

    internal static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    internal static Transform Part(Transform parent, string name, Vector3 position, Vector3 scale,
        Color color, Material material, int layer, bool rounded = false)
    {
        Transform part = Group(parent, name);
        part.gameObject.layer = layer;
        part.localPosition = position;
        part.localScale = scale;
        var filter = part.gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh = Resources.GetBuiltinResource<Mesh>(rounded ? "Sphere.fbx" : "Cube.fbx");
        var renderer = part.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_Color", color);
        tint.SetColor("_BaseColor", color);
        renderer.SetPropertyBlock(tint);
        return part;
    }
}
