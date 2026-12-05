using UnityEngine;
using UnityEngine.UI;

internal sealed class MysteryBoxPreview
{
    private const int PreviewLayer = 5;
    private const int ParticleCount = 18;
    internal const float RevealTime = 0.85f;
    private readonly Transform stage;
    private readonly RenderTexture texture;
    private readonly Material material;
    private readonly Transform box;
    private readonly Transform lid;
    private readonly Transform board;
    private readonly Transform[] sparks = new Transform[ParticleCount];
    private float openedAt;

    internal bool IsOpen { get; private set; }

    internal MysteryBoxPreview(RawImage view, Color background)
    {
        material = RewardModels.CreateMaterial();
        stage = new GameObject("Mystery Box preview stage").transform;
        // Keep the miniature set outside the track cameras' view.
        stage.position = new Vector3(0f, -1000f, 0f);
        texture = new RenderTexture(192, 192, 16, RenderTextureFormat.ARGB32);
        view.texture = texture;

        Transform cameraTransform = RewardModels.Group(stage, "Mystery Box preview camera");
        cameraTransform.localPosition = new Vector3(2.6f, 2.05f, -5f);
        cameraTransform.LookAt(stage.position + Vector3.up * 0.36f);
        Camera camera = cameraTransform.gameObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = background;
        camera.cullingMask = 1 << PreviewLayer;
        camera.orthographic = true;
        camera.orthographicSize = 1.37f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 12f;
        camera.targetTexture = texture;

        box = RewardModels.CreateMysteryBox(stage, material, PreviewLayer, out lid);
        board = RewardModels.CreateHoverboard(stage, material, PreviewLayer);
        board.gameObject.SetActive(false);
    }

    internal bool TryOpen()
    {
        if (IsOpen)
        {
            return false;
        }

        IsOpen = true;
        openedAt = Time.unscaledTime;
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = Part(stage, "Golden spark", Vector3.zero, Vector3.zero, i % 3 == 0 ? RewardModels.BoxTrim : RewardModels.Gold);
        }
        return true;
    }

    internal bool Update()
    {
        if (!IsOpen)
        {
            box.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 1.7f) * 8f, 0f);
            return false;
        }

        float elapsed = Time.unscaledTime - openedAt;
        float opening = Mathf.SmoothStep(0f, 1f, elapsed / 0.56f);
        box.localRotation = Quaternion.Slerp(box.localRotation, Quaternion.identity, opening);
        lid.localRotation = Quaternion.Euler(108f * opening, 0f, 0f);
        float rise = Mathf.SmoothStep(0f, 1f, (elapsed - 0.31f) / 0.51f);
        if (rise > 0f)
        {
            board.gameObject.SetActive(true);
            board.localPosition = Vector3.up * (rise * 0.98f + rise * 0.06f * Mathf.Sin(elapsed * 4f));
            board.localScale = Vector3.one * (0.62f * rise);
            board.localRotation = Quaternion.Euler(18f, -35f + elapsed * 68f, 19f);
        }

        UpdateSparks(Mathf.Max(0f, elapsed - 0.18f));
        return elapsed >= RevealTime;
    }

    internal void Dispose()
    {
        if (stage != null)
        {
            stage.gameObject.SetActive(false);
            Object.Destroy(stage.gameObject);
        }

        Object.Destroy(texture);
        Object.Destroy(material);
    }

    private void UpdateSparks(float age)
    {
        for (int i = 0; i < sparks.Length; i++)
        {
            Transform spark = sparks[i];
            if (!spark.gameObject.activeSelf)
            {
                continue;
            }

            float lifetime = 0.68f + (i % 5) * 0.09f;
            float t = age / lifetime;
            if (t >= 1f)
            {
                spark.gameObject.SetActive(false);
                continue;
            }

            float angle = i * 2.399963f;
            float travel = t * (0.75f + (i % 4) * 0.14f);
            spark.localPosition = new Vector3(Mathf.Cos(angle) * travel,
                0.27f + t * (2.7f - 2.1f * t), Mathf.Sin(angle) * travel);
            spark.localRotation = Quaternion.Euler(i * 35f + t * 180f, i * 16f, t * 225f);
            spark.localScale = Vector3.one * (0.10f * Mathf.Clamp01(t * 8f) * (1f - t));
        }
    }

    private Transform Part(Transform parent, string name, Vector3 position, Vector3 size, Color color)
    {
        return RewardModels.Part(parent, name, position, size, color, material, PreviewLayer);
    }
}
