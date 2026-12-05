using UnityEngine;
using UnityEngine.Rendering;

internal static class RewardModels
{
    internal static readonly Color Gold = new Color32(255, 190, 45, 255);
    private static readonly Color Pink = new Color32(255, 65, 145, 255);
    private static readonly Color Cyan = new Color32(51, 239, 244, 255);
    private static readonly Color Violet = new Color32(108, 62, 220, 255);
    private static readonly Color Navy = new Color32(30, 32, 86, 255);

    private static readonly Color BoxPurple = new Color32(115, 54, 206, 255);
    private static readonly Color LidPurple = new Color32(166, 91, 250, 255);
    internal static readonly Color BoxTrim = new Color32(255, 145, 46, 255);
    private static readonly Vector2[] QuestionPath =
    {
        new(-0.16f, 0.17f), new(-0.10f, 0.23f), new(0.06f, 0.23f),
        new(0.15f, 0.16f), new(0.14f, 0.06f), new(0f, -0.03f), new(0f, -0.10f)
    };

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

    internal static Transform CreateMysteryBox(Transform parent, Material material, int layer, out Transform lid)
    {
        Transform box = Group(parent, "Mystery Box");
        Part(box, "Body", new Vector3(0f, -0.19f, 0f), new Vector3(1.21f, 0.78f, 1.05f), BoxPurple, material, layer);
        Part(box, "Front panel", new Vector3(0f, -0.17f, -0.54f), new Vector3(0.88f, 0.59f, 0.04f), LidPurple, material, layer);
        Part(box, "Side panel", new Vector3(0.62f, -0.17f, 0f), new Vector3(0.04f, 0.57f, 0.77f), LidPurple, material, layer);
        Part(box, "Gold base", new Vector3(0f, -0.56f, 0f), new Vector3(1.25f, 0.10f, 1.09f), BoxTrim, material, layer);

        for (int i = 1; i < QuestionPath.Length; i++)
        {
            Vector2 start = QuestionPath[i - 1];
            Vector2 line = QuestionPath[i] - start;
            Vector2 center = start + line * 0.5f;
            Transform stroke = Part(box, "Question mark stroke", new Vector3(center.x, center.y - 0.13f, -0.573f),
                new Vector3(line.magnitude + 0.06f, 0.067f, 0.035f), Gold, material, layer);
            stroke.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
        }
        Part(box, "Question mark dot", new Vector3(0f, -0.35f, -0.573f),
            new Vector3(0.08f, 0.08f, 0.035f), Gold, material, layer);

        lid = Group(box, "Hinged lid");
        lid.localPosition = new Vector3(0f, 0.23f, 0.56f);
        Part(lid, "Lid", new Vector3(0f, 0.07f, -0.56f), new Vector3(1.35f, 0.19f, 1.17f), LidPurple, material, layer);
        Part(lid, "Ribbon", new Vector3(0f, 0.17f, -0.56f), new Vector3(0.24f, 0.035f, 1.18f), Gold, material, layer);
        return box;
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
