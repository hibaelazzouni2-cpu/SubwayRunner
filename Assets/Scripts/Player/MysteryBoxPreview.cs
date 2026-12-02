using UnityEngine;
using UnityEngine.UI;

internal sealed class MysteryBoxPreview
{
    private const int PreviewLayer = 5;
    private const int ParticleCount = 18;
    internal const float RevealTime = 0.85f;
    private static readonly Color BoxPurple = new Color32(115, 54, 206, 255);
    private static readonly Color LidPurple = new Color32(166, 91, 250, 255);
    private static readonly Color Trim = new Color32(255, 145, 46, 255);
    private static readonly Vector2[] QuestionPath =
    {
        new(-0.16f, 0.17f), new(-0.10f, 0.23f), new(0.06f, 0.23f),
        new(0.15f, 0.16f), new(0.14f, 0.06f), new(0f, -0.03f), new(0f, -0.10f)
    };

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

        box = RewardModels.Group(stage, "Mystery Box");
        Part(box, "Body", new Vector3(0f, -0.19f, 0f), new Vector3(1.21f, 0.78f, 1.05f), BoxPurple);
        Part(box, "Front panel", new Vector3(0f, -0.17f, -0.54f), new Vector3(0.88f, 0.59f, 0.04f), LidPurple);
        Part(box, "Side panel", new Vector3(0.62f, -0.17f, 0f), new Vector3(0.04f, 0.57f, 0.77f), LidPurple);
        Part(box, "Gold base", new Vector3(0f, -0.56f, 0f), new Vector3(1.25f, 0.10f, 1.09f), Trim);

        for (int i = 1; i < QuestionPath.Length; i++)
        {
            Vector2 start = QuestionPath[i - 1];
            Vector2 line = QuestionPath[i] - start;
            Vector2 center = start + line * 0.5f;
            Transform stroke = Part(box, "Question mark stroke", new Vector3(center.x, center.y - 0.13f, -0.573f),
                new Vector3(line.magnitude + 0.06f, 0.067f, 0.035f), RewardModels.Gold);
            stroke.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
        }
        Part(box, "Question mark dot", new Vector3(0f, -0.35f, -0.573f),
            new Vector3(0.08f, 0.08f, 0.035f), RewardModels.Gold);

        lid = RewardModels.Group(box, "Hinged lid");
        lid.localPosition = new Vector3(0f, 0.23f, 0.56f);
        Part(lid, "Lid", new Vector3(0f, 0.07f, -0.56f), new Vector3(1.35f, 0.19f, 1.17f), LidPurple);
        Part(lid, "Ribbon", new Vector3(0f, 0.17f, -0.56f), new Vector3(0.24f, 0.035f, 1.18f), RewardModels.Gold);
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
            sparks[i] = Part(stage, "Golden spark", Vector3.zero, Vector3.zero, i % 3 == 0 ? Trim : RewardModels.Gold);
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
        stage.gameObject.SetActive(false);
        Object.Destroy(stage.gameObject);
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
