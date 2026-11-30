using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RunnerHud : MonoBehaviour
{
    [SerializeField] private RunnerScore score;
    [SerializeField] private PowerUpManager powerUps;
    [SerializeField] private Texture2D magnetIcon;
    [SerializeField] private Texture2D jumpBootsIcon;
    [SerializeField] private Texture2D scoreMultiplierIcon;

    private static readonly Color Ink = new Color32(15, 33, 50, 250);
    private static readonly Color Tile = new Color32(29, 54, 73, 255);
    private static readonly Color Muted = new Color32(171, 205, 217, 255);
    private static readonly Color Mint = new Color32(104, 236, 205, 255);
    private static readonly Color Gold = new Color32(255, 196, 81, 255);
    private static readonly string[] StatNames = { "SCORE", "COINS", "DISTANCE", "BEST" };
    private static readonly Color[] StatColors = { Color.white, Gold, Color.white, Mint };

    private sealed class BonusView
    {
        public RectTransform card;
        public TMP_Text timer;
        public RectTransform fill;
        public int shownSeconds = -1;
    }

    private readonly TMP_Text[] liveValues = new TMP_Text[4];
    private readonly TMP_Text[] resultValues = new TMP_Text[4];
    private readonly int[] lastValues = { -1, -1, -1, -1 };
    private TMP_FontAsset font;
    private Texture2D panelTexture;
    private Sprite panelSprite;
    private Canvas canvas;
    private RectTransform safeRoot;
    private RectTransform hud;
    private RectTransform dimmer;
    private RectTransform results;
    private Button restart;
    private readonly BonusView[] bonuses = new BonusView[3];
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
    private Action restartAction;
    private float bonusCardWidth;
    private int visibleBonuses;

    private void Awake()
    {
        font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (score == null || font == null)
        {
            Debug.LogError("Runner HUD requires RunnerScore and the Liberation Sans TMP font.", this);
            enabled = false;
            return;
        }

        CreatePanelSprite();
        var root = new GameObject("Runner Interface", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        if (EventSystem.current == null)
        {
            var input = new GameObject("Runner UI Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.transform.SetParent(root.transform, false);
        }

        Build((RectTransform)root.transform);
        Resize();
    }

    private void OnDestroy()
    {
        if (panelSprite != null)
        {
            Destroy(panelSprite);
            Destroy(panelTexture);
        }
    }

    internal void ShowResults(Action onRestart)
    {
        if (results == null)
        {
            return;
        }

        restartAction = onRestart;
        for (int i = 0; i < resultValues.Length; i++)
        {
            SetStat(resultValues[i], i, Stat(i));
        }

        dimmer.gameObject.SetActive(true);
        results.gameObject.SetActive(true);
        restart.interactable = true;
        restart.Select();
    }

    private void Update()
    {
        Resize();
        for (int i = 0; i < liveValues.Length; i++)
        {
            int amount = Stat(i);
            if (amount != lastValues[i])
            {
                SetStat(liveValues[i], i, amount);
                lastValues[i] = amount;
            }
        }

        if (powerUps != null)
        {
            UpdateBonus(bonuses[0], powerUps.SecondsRemaining<MagnetPowerUp>(), MagnetPowerUp.DurationSeconds);
            UpdateBonus(bonuses[1], powerUps.SecondsRemaining<JumpBootsPowerUp>(), JumpBootsPowerUp.DurationSeconds);
            UpdateBonus(bonuses[2], powerUps.SecondsRemaining<ScoreMultiplierPowerUp>(), ScoreMultiplierPowerUp.DurationSeconds);
            LayoutBonuses();
        }
    }

    private void LayoutBonuses()
    {
        const float gap = 8f;
        int mask = 0;
        int count = 0;
        for (int i = 0; i < bonuses.Length; i++)
        {
            if (bonuses[i].shownSeconds > 0)
            {
                mask |= 1 << i;
                count++;
            }
        }

        float width = Mathf.Clamp((hud.rect.width - gap * (count - 1)) / Mathf.Max(1, count), 1f, 150f);
        if (mask == visibleBonuses && Mathf.Approximately(width, bonusCardWidth))
        {
            return;
        }

        visibleBonuses = mask;
        bonusCardWidth = width;
        float center = -0.5f * (count - 1) * (width + gap);
        foreach (BonusView bonus in bonuses)
        {
            if (bonus.shownSeconds > 0)
            {
                TopCenter(bonus.card, width, 41, 90, center);
                center += width + gap;
            }
        }
    }

    private void Build(RectTransform root)
    {
        dimmer = Box(root, "Results dimmer", new Color(0.02f, 0.04f, 0.07f, 0.32f), false);
        Fit(dimmer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dimmer.gameObject.SetActive(false);
        safeRoot = Child(root, "Safe area");
        hud = Box(safeRoot, "Run stats", Ink);
        for (int i = 0; i < liveValues.Length; i++)
        {
            liveValues[i] = AddStat(hud, i, 4, 71, 58, 24);
        }

        bonuses[0] = AddBonus("MAGNET", magnetIcon, Mint);
        bonuses[1] = AddBonus("JUMP BOOTS", jumpBootsIcon, Gold);
        bonuses[2] = AddBonus("SCORE ×2", scoreMultiplierIcon, Gold);

        results = Box(safeRoot, "Run results", Ink);
        TopCenter(Box(results, "Accent", Mint), 36, 4, 9);
        TopCenter(Text(results, "Game over", 31, Color.white), 240, 42, 13);

        RectTransform stats = Child(results, "Results stats");
        Fit(stats, Vector2.zero, Vector2.one, new Vector2(7, 63), new Vector2(-7, -56));
        for (int i = 0; i < resultValues.Length; i++)
        {
            resultValues[i] = AddStat(stats, i, 2, 57 + 59 * (i / 2), 54, 25);
        }

        RectTransform action = Box(results, "Restart", Mint);
        Fit(action, Vector2.zero, Vector2.right, new Vector2(12, 10), new Vector2(-12, 56));
        Image image = action.GetComponent<Image>();
        image.raycastTarget = true;
        restart = action.gameObject.AddComponent<Button>();
        restart.targetGraphic = image;
        restart.onClick.AddListener(() =>
        {
            restart.interactable = false;
            restartAction?.Invoke();
        });
        Fit(Text(action, "Restart", 21, Ink), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        results.gameObject.SetActive(false);
    }

    private TMP_Text AddStat(RectTransform parent, int index, int columns, float top, float height, int size)
    {
        int column = index % columns;
        RectTransform card = Box(parent, StatNames[index], Tile);
        Fit(card, new Vector2((float)column / columns, 1), new Vector2((float)(column + 1) / columns, 1),
            new Vector2(4, -top), new Vector2(-4, -top + height));
        Fit(Text(card, StatNames[index], 11, Muted), Vector2.zero, Vector2.one, new Vector2(3, 27), new Vector2(-3, -3));
        RectTransform value = Text(card, "0", size, StatColors[index]);
        Fit(value, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -19));
        return value.GetComponent<TMP_Text>();
    }

    private BonusView AddBonus(string label, Texture2D texture, Color tint)
    {
        RectTransform card = Box(safeRoot, label, Ink);
        if (texture != null)
        {
            RectTransform icon = Child(card, "Icon");
            var image = icon.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            Fit(icon, Vector2.up, Vector2.up, new Vector2(6, -30), new Vector2(31, -5));
        }

        Fit(Text(card, label, 11, Muted), Vector2.zero, Vector2.one, new Vector2(33, 9), new Vector2(-42, -2));
        RectTransform timer = Text(card, "0s", 16, tint);
        Fit(timer, Vector2.right, Vector2.one, new Vector2(-38, 9), new Vector2(-5, -2));
        RectTransform bar = Box(card, "Timer track", Tile);
        Fit(bar, Vector2.zero, Vector2.right, new Vector2(9, 6), new Vector2(-9, 10));
        RectTransform fill = Box(bar, "Remaining", tint);
        Fit(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        card.gameObject.SetActive(false);
        return new BonusView { card = card, timer = timer.GetComponent<TMP_Text>(), fill = fill };
    }

    private void Resize()
    {
        Rect safe = Screen.safeArea;
        var screen = new Vector2Int(Screen.width, Screen.height);
        if ((safe == lastSafeArea && screen == lastScreenSize) || screen.x <= 0 || screen.y <= 0)
        {
            return;
        }

        lastSafeArea = safe;
        lastScreenSize = screen;
        float scale = Mathf.Clamp(Mathf.Min(safe.width / 420f, safe.height / 540f), 0.55f, 1.45f);
        canvas.scaleFactor = scale;
        Fit(safeRoot, new Vector2(safe.xMin / screen.x, safe.yMin / screen.y),
            new Vector2(safe.xMax / screen.x, safe.yMax / screen.y), Vector2.zero, Vector2.zero);

        float width = Mathf.Max(1f, safe.width / scale - 24);
        TopCenter(hud, Mathf.Min(width, 568), 80, 10);
        float resultWidth = Mathf.Min(width, 455);
        Fit(results, new Vector2(.5f, 0), new Vector2(.5f, 0),
            new Vector2(-resultWidth * .5f, 12), new Vector2(resultWidth * .5f, 273));
    }

    private RectTransform Text(RectTransform parent, string title, int size, Color color)
    {
        RectTransform rect = Child(parent, title);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = title;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * .69f;
        text.fontSizeMax = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return rect;
    }

    private int Stat(int index) => index switch
    {
        0 => score.Score,
        1 => score.Coins,
        2 => score.DistanceMetres,
        _ => score.BestScore
    };

    private static void SetStat(TMP_Text view, int index, int amount)
    {
        view.text = index == 2 ? $"{amount:N0} m" : amount.ToString("N0");
    }

    private static void UpdateBonus(BonusView view, float remaining, float duration)
    {
        int seconds = Mathf.CeilToInt(remaining);
        if (seconds != view.shownSeconds)
        {
            view.shownSeconds = seconds;
            view.card.gameObject.SetActive(seconds > 0);
            view.timer.text = $"{seconds}s";
        }

        if (seconds > 0)
        {
            view.fill.anchorMax = new Vector2(Mathf.Clamp01(remaining / duration), 1);
        }
    }

    private void CreatePanelSprite()
    {
        const int size = 40;
        const int radius = 10;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 edge = new Vector2(Mathf.Max(0f, Mathf.Abs(x + .5f - size * .5f) - (size * .5f - radius)),
                    Mathf.Max(0f, Mathf.Abs(y + .5f - size * .5f) - (size * .5f - radius)));
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius + .5f - edge.magnitude) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        panelTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        panelTexture.SetPixels32(pixels);
        panelTexture.Apply(false, true);
        panelSprite = Sprite.Create(panelTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
            100, 0, SpriteMeshType.FullRect, Vector4.one * radius);
    }

    private RectTransform Box(RectTransform parent, string name, Color color, bool rounded = true)
    {
        RectTransform rect = Child(parent, name);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (rounded)
        {
            image.sprite = panelSprite;
            image.type = Image.Type.Sliced;
        }

        return rect;
    }

    private static RectTransform Child(RectTransform parent, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void TopCenter(RectTransform rect, float width, float height, float top, float center = 0f)
    {
        var anchor = new Vector2(.5f, 1);
        Fit(rect, anchor, anchor, new Vector2(center - width * .5f, -top - height),
            new Vector2(center + width * .5f, -top));
    }

    private static void Fit(RectTransform rect, Vector2 minAnchor, Vector2 maxAnchor, Vector2 bottomLeft, Vector2 topRight)
    {
        rect.anchorMin = minAnchor;
        rect.anchorMax = maxAnchor;
        rect.offsetMin = bottomLeft;
        rect.offsetMax = topRight;
    }
}
