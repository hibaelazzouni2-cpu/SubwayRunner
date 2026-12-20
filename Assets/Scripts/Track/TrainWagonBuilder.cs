using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed class TrainWagonBuilder : MonoBehaviour
{
    public Color green = new Color32(125, 194, 42, 255);
    public Color greenTrim = new Color32(92, 147, 33, 255);
    public Color cream = new Color32(232, 221, 191, 255);
    public Color dirt = new Color32(184, 130, 90, 255);
    public Color rock = new Color32(107, 68, 35, 255);
    public Color blue = new Color32(59, 110, 168, 255);
    public Color wheel = new Color32(55, 59, 65, 255);

    private const string GeometryName = "Generated Wagon";
    private const float Width = 2.2f;
    private const float Length = 12f;
    private const float DeckHeight = 2.30f;
    private const float RampRun = 5.17f;
    private readonly List<Material> previewMaterials = new List<Material>();

    [ContextMenu("Build Wagon")]
    public void Build()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            if (!EnsureTag("Obstacle") || !EnsureTag("Ramp")) return;
            Undo.RegisterFullObjectHierarchyUndo(gameObject, "Build Green Wagon");
        }
#endif
        Transform previous = transform.Find(GeometryName);
        if (previous != null)
        {
            previous.gameObject.SetActive(false);
            previous.name = "Retired Wagon Geometry";
            DeleteGenerated(previous.gameObject);
        }
        ClearPreviewMaterials();

        gameObject.name = "TrainWagon_Green";
        Transform geometry = Group(GeometryName, transform);
        Material body = Finish("Green Enamel", green);
        Material trim = Finish("Green Trim", greenTrim);
        Material panel = Finish("Cream Panel", cream);
        Material sand = Finish("Dirt", dirt);
        Material stone = Finish("Rock", rock);
        Material frame = Finish("Blue Chassis", blue);
        Material steel = Finish("Wheel Steel", wheel);

        // The 12-unit footprint includes the ramp. Jake approaches from -Z.
        float joint = -Length * .5f + RampRun;
        float boxLength = Length * .5f - joint;
        float center = joint + boxLength * .5f;
        Transform cargo = Group("Cargo Body", geometry);
        cargo.tag = "Obstacle";
        BoxCollider shell = cargo.gameObject.AddComponent<BoxCollider>();
        shell.center = new Vector3(0, 1.06f, center);
        shell.size = new Vector3(Width, 2.12f, boxLength);

        // The cargo surface has its own safe collider and meets the ramp exactly.
        Cube(cargo, "Packed dirt deck", new Vector3(0, DeckHeight - .09f, center),
            new Vector3(Width - .30f, .18f, boxLength), sand, true);
        Cube(cargo, "Blue chassis", new Vector3(0, .54f, center),
            new Vector3(Width - .16f, .27f, boxLength), frame);
        Cube(cargo, "Far end wall", new Vector3(0, 1.52f, 5.92f),
            new Vector3(Width - .24f, 1.80f, .16f), body);
        Cube(cargo, "Far wall cap", new Vector3(0, 2.43f, 5.92f),
            new Vector3(Width - .22f, .14f, .16f), trim);

        foreach (int side in new[] { -1, 1 })
        {
            Cube(cargo, "Thick green wall", new Vector3(side * .99f, 1.50f, center),
                new Vector3(.20f, 1.86f, boxLength), body);
            Cube(cargo, "Raised top edge", new Vector3(side * .98f, 2.43f, center),
                new Vector3(.24f, .14f, boxLength), trim);

            for (int i = 0; i < 2; i++)
            {
                float z = joint + boxLength * (.27f + .46f * i);
                Cube(cargo, "Panel frame", new Vector3(side * 1.092f, 1.56f, z),
                    new Vector3(.015f, 1.20f, 2.30f), trim);
                Cube(cargo, "Recessed cream panel", new Vector3(side * 1.098f, 1.56f, z),
                    new Vector3(.004f, 1.06f, 2.16f), panel);
            }
        }

        // Seeded rocks stay near the sides and leave a clear center running line.
        var random = new System.Random(47);
        for (int i = 0; i < 8; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * (.63f + (float)random.NextDouble() * .14f);
            float z = joint + .65f + (boxLength - 1.30f) * ((i + .5f) / 8f);
            float size = .09f + (float)random.NextDouble() * .07f;
            Transform chunk = Cube(cargo, "Dirt chunk", new Vector3(x, DeckHeight + .014f, z),
                new Vector3(size, size * .66f, size * .84f), stone);
            chunk.localRotation = Quaternion.Euler(12f, random.Next(360), random.Next(-20, 21));
        }

        foreach (float z in new[] { joint + 1.28f, 4.72f })
        {
            Cube(cargo, "Bogie", new Vector3(0, .30f, z), new Vector3(1.72f, .26f, .86f), steel);
            for (int side = -1; side <= 1; side += 2)
            {
                Cube(cargo, "Front wheel block", new Vector3(side * .78f, .21f, z - .30f),
                    new Vector3(.26f, .42f, .36f), steel);
                Cube(cargo, "Rear wheel block", new Vector3(side * .78f, .21f, z + .30f),
                    new Vector3(.26f, .42f, .36f), steel);
            }
        }

        float pitch = Mathf.Atan2(DeckHeight, RampRun) * Mathf.Rad2Deg;
        float span = new Vector2(RampRun, DeckHeight).magnitude;
        Transform ramp = Group("Ramp", geometry);
        ramp.tag = "Ramp";
        ramp.localRotation = Quaternion.Euler(-pitch, 0, 0);
        // The pivot is on the upper face, so the rotated collider endpoints
        // meet the track and the cargo deck without a step.
        ramp.localPosition = new Vector3(0, DeckHeight * .5f, joint - RampRun * .5f);
        BoxCollider incline = ramp.gameObject.AddComponent<BoxCollider>();
        incline.center = new Vector3(0, -.06f, 0);
        incline.size = new Vector3(Width, .12f, span);
        Cube(ramp, "Cream ramp center", new Vector3(0, -.06f, 0),
            new Vector3(1.84f, .12f, span), panel);
        foreach (int side in new[] { -1, 1 })
        {
            Cube(ramp, "Green ramp border", new Vector3(side * 1.01f, -.06f, 0),
                new Vector3(.18f, .12f, span), body);
        }
    }

    private Material Finish(string label, Color color)
    {
        string shaderName = GraphicsSettings.currentRenderPipeline != null
            ? "Universal Render Pipeline/Lit" : "Standard";
        Shader shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
        var material = new Material(shader) { name = label, color = color };
        previewMaterials.Add(material);
        return material;
    }

    private static Transform Group(string label, Transform parent)
    {
        var part = new GameObject(label);
        part.transform.SetParent(parent, false);
        return part.transform;
    }

    private static Transform Cube(Transform parent, string label, Vector3 position, Vector3 size,
        Material material, bool walkable = false)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = label;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        if (!walkable)
        {
            Collider collider = part.GetComponent<Collider>();
            collider.enabled = false;
            DeleteGenerated(collider);
        }
        return part.transform;
    }

    private void OnDestroy() => ClearPreviewMaterials();

    private void ClearPreviewMaterials()
    {
        foreach (Material material in previewMaterials)
        {
#if UNITY_EDITOR
            if (AssetDatabase.Contains(material)) continue;
#endif
            DeleteGenerated(material);
        }
        previewMaterials.Clear();
    }

    private static void DeleteGenerated(Object item)
    {
        if (Application.isPlaying) Destroy(item);
        else DestroyImmediate(item);
    }

#if UNITY_EDITOR
    private static bool EnsureTag(string value)
    {
        // TagManager is an editor-only project asset; runtime builds use saved tags.
        Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (settings.Length == 0) return false;
        var manager = new SerializedObject(settings[0]);
        SerializedProperty tags = manager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == value) return true;
        }
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = value;
        manager.ApplyModifiedProperties();
        return true;
    }

    [ContextMenu("Build and Save Wagon Prefab")]
    public void SaveWagonPrefab()
    {
        if (Application.isPlaying) return;
        const string folder = "Assets/Prefabs";
        const string materials = folder + "/TrainWagon_Green_Materials";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(materials)) AssetDatabase.CreateFolder(folder, "TrainWagon_Green_Materials");

        Build();
        var saved = new Dictionary<Material, Material>();
        foreach (Material preview in previewMaterials)
        {
            string path = materials + "/" + preview.name + ".mat";
            Material asset = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asset == null)
            {
                asset = new Material(preview) { name = preview.name };
                AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                asset.shader = preview.shader;
                asset.CopyPropertiesFromMaterial(preview);
                EditorUtility.SetDirty(asset);
            }
            saved.Add(preview, asset);
        }

        Transform geometry = transform.Find(GeometryName);
        foreach (Renderer renderer in geometry.GetComponentsInChildren<Renderer>())
        {
            renderer.sharedMaterial = saved[renderer.sharedMaterial];
        }
        ClearPreviewMaterials();
        const string prefabPath = folder + "/TrainWagon_Green.prefab";
        PrefabUtility.SaveAsPrefabAsset(gameObject, prefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Saved green wagon prefab at " + prefabPath, this);
    }

    [MenuItem("Tools/SubwayRunner/Create Green Wagon Prefab")]
    private static void CreatePrefab()
    {
        var root = new GameObject("TrainWagon_Green");
        try
        {
            root.AddComponent<TrainMover>().enabled = false;
            root.AddComponent<TrainWagonBuilder>().SaveWagonPrefab();
        }
        finally
        {
            DestroyImmediate(root);
        }
    }
#endif
}
