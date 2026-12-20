using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed partial class RunnerHud : MonoBehaviour
{
    [SerializeField] private RunnerScore score;
    [SerializeField] private PowerUpManager powerUps;
    [SerializeField] private Texture2D magnetIcon;
    [SerializeField] private Texture2D jumpBootsIcon;
    [SerializeField] private Texture2D scoreMultiplierIcon;
    [SerializeField] private Texture2D resultsIcons;

    private static readonly Vector2 ReferenceResolution = new Vector2(420f, 600f);
    private const float ResultsHeight = 326f;
    private const float RewardResultsHeight = 454f;
    private const float ResultsRevealTime = 0.32f;
    private static readonly Color Ink = new Color32(15, 33, 50, 250);
    private static readonly Color Tile = new Color32(29, 54, 73, 255);
    private static readonly Color Muted = new Color32(171, 205, 217, 255);
    private static readonly Color Mint = new Color32(104, 236, 205, 255);
    private static readonly Color Gold = new Color32(255, 196, 81, 255);
    private static readonly Color ResultsBlue = new Color32(12, 30, 54, 255);
    private static readonly Color ResultsTile = new Color32(23, 49, 78, 255);
    private static readonly Color DarkGold = new Color32(95, 66, 31, 255);
    private static readonly string[] StatNames = { "SCORE", "COINS", "DISTANCE", "BEST" };
    private static readonly Color[] StatColors = { Color.white, Gold, Color.white, Mint };

    private sealed class BonusView
    {
        public RectTransform card;
        public TMP_Text timer;
        public RectTransform fill;
        public int shownSeconds = -1;
    }

    private readonly TMP_Text[] liveValues = new TMP_Text[6];
    private readonly TMP_Text[] resultValues = new TMP_Text[4];
    private readonly int[] lastValues = { -1, -1, -1, -1, -1, -1 };
    private TMP_FontAsset font;
    private Texture2D panelTexture;
    private Sprite panelSprite;
    private Canvas canvas;
    private CanvasScaler rootScaler;
    private RectTransform safeRoot;
    private RectTransform hud;
    private RectTransform dimmer;
    private RectTransform results;
    private RectTransform recordBadge;
    private CanvasGroup dimmerFade;
    private CanvasGroup resultsFade;
    private float revealStarted;
    private static readonly Color KeyBlue = new Color32(96, 190, 255, 255);
    private Texture2D keyIcon;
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
        var root = new GameObject("Runner Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvas.pixelPerfect = true;
        rootScaler = root.GetComponent<CanvasScaler>();
        // Fit the reference layout inside the usable display, including cutouts.
        rootScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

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
        rewardPreview?.Dispose();
        if (keyIcon != null) Destroy(keyIcon);
        if (mysteryBoxIcon != null)
        {
            Destroy(mysteryBoxIcon);
        }

        if (panelSprite != null)
        {
            Destroy(panelSprite);
            Destroy(panelTexture);
        }
    }

    internal void ShowResults(Action onRestart, Action onMenu)
    {
        if (results == null || results.gameObject.activeSelf)
        {
            return;
        }

        restartAction = onRestart;
        menuAction = onMenu;
        RunnerAudio.Play(RunnerAudio.Cue.GameOver);
        for (int i = 0; i < resultValues.Length; i++)
        {
            SetStat(resultValues[i], i, Stat(i));
        }

        recordBadge.gameObject.SetActive(score.HasNewHighScore);
        hud.gameObject.SetActive(false);
        HideWordHunt();
        foreach (BonusView bonus in bonuses)
        {
            bonus.card.gameObject.SetActive(false);
        }

        resultsFade.alpha = dimmerFade.alpha = 0f;
        resultsFade.interactable = false;
        resultsFade.blocksRaycasts = false;
        if (score.MysteryBox.CanOpen)
        {
            BuildMysteryBox();
            rewardPreview = new MysteryBoxPreview(rewardImage, ResultsTile);
            Resize(true);
        }
        results.localScale = Vector3.one * (resultsScale * .95f);
        revealStarted = Time.unscaledTime;
        dimmer.gameObject.SetActive(true);
        results.gameObject.SetActive(true);
    }

    private void Update()
    {
        Resize();
        UpdateAudioSettingsButton();
        if (startMenu != null && startMenu.gameObject.activeSelf)
        {
            AnimatePlayButton();
            return;
        }

        UpdateWordHunt();
        if (results.gameObject.activeSelf)
        {
            AnimateResults();
            UpdateMysteryBoxPreview();
            return;
        }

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
        dimmerFade = dimmer.gameObject.AddComponent<CanvasGroup>();
        Fit(dimmer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dimmer.gameObject.SetActive(false);
        safeRoot = Child(root, "Safe area");
        hud = Box(safeRoot, "Run stats", Ink);
        for (int i = 0; i < StatNames.Length; i++)
        {
            liveValues[i] = AddStat(hud, i, liveValues.Length, 73, 64, 27);
        }
        liveValues[4] = AddKeyStat();
        liveValues[5] = AddMysteryBoxStat();

        bonuses[0] = AddBonus("MAGNET", magnetIcon, Mint);
        bonuses[1] = AddBonus("JUMP BOOTS", jumpBootsIcon, Gold);
        bonuses[2] = AddBonus("SCORE ×2", scoreMultiplierIcon, Gold);

        BuildWordHunt();
        BuildResults();
        BuildStartMenu();
        BuildAudioSettings(root);
    }

    private void BuildResults()
    {
        results = Box(safeRoot, "Run results", ResultsBlue);
        resultsFade = results.gameObject.AddComponent<CanvasGroup>();
        TopCenter(Box(results, "Gold rule", Gold), 92, 4, 12);
        TopCenter(Text(results, "GAME OVER", 38, Color.white), 252, 42, 20);

        RectTransform hero = Box(results, "Final score", ResultsTile);
        Fit(hero, Vector2.up, Vector2.one, new Vector2(16, -174), new Vector2(-16, -68));
        TopCenter(Text(hero, "FINAL SCORE", 14, Muted), 172, 19, 6);
        RectTransform finalScore = Text(hero, "0", 49, Gold);
        Fit(finalScore, Vector2.up, Vector2.one, new Vector2(8, -81), new Vector2(-8, -24));
        resultValues[0] = finalScore.GetComponent<TMP_Text>();

        recordBadge = Box(hero, "New high score badge", DarkGold);
        TopCenter(recordBadge, 176, 21, 81);
        AddResultIcon(recordBadge, 2, Gold, new Vector2(7, 3), 15);
        Fit(Text(recordBadge, "NEW HIGH SCORE", 12, Gold), Vector2.zero, Vector2.one,
            new Vector2(23, 0), new Vector2(-4, 0));
        recordBadge.gameObject.SetActive(false);

        RectTransform stats = Child(results, "Run metrics");
        Fit(stats, Vector2.up, Vector2.one, new Vector2(12, -252), new Vector2(-12, -184));
        for (int i = 1; i < resultValues.Length; i++)
        {
            RectTransform tile = Box(stats, StatNames[i], ResultsTile);
            Fit(tile, new Vector2((i - 1) / 3f, 0), new Vector2(i / 3f, 1),
                new Vector2(4, 0), new Vector2(-4, 0));
            AddResultIcon(tile, i - 1, Gold, new Vector2(8, 43), 16);
            string label = i == 3 ? "BEST SCORE" : StatNames[i];
            Fit(Text(tile, label, 12, Muted), Vector2.zero, Vector2.one,
                new Vector2(24, 38), new Vector2(-5, -5));
            RectTransform amount = Text(tile, "0", 25, i == 3 ? Gold : Color.white);
            Fit(amount, Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -26));
            resultValues[i] = amount.GetComponent<TMP_Text>();
        }

        RectTransform action = Box(results, "Play again", Gold);
        Fit(action, Vector2.zero, new Vector2(.5f, 0), new Vector2(16, 15), new Vector2(-4, 65));
        Image image = action.GetComponent<Image>();
        image.raycastTarget = true;
        restart = action.gameObject.AddComponent<Button>();
        restart.targetGraphic = image;
        ColorBlock buttonColors = restart.colors;
        buttonColors.highlightedColor = new Color32(255, 245, 209, 255);
        buttonColors.pressedColor = new Color32(205, 169, 117, 255);
        buttonColors.selectedColor = new Color32(255, 243, 205, 255);
        restart.colors = buttonColors;
        restart.onClick.AddListener(() =>
        {
            restart.interactable = returnToMenu.interactable = false;
            restartAction?.Invoke();
        });
        AddResultIcon(action, 3, Ink, new Vector2(16, 14), 22);
        Fit(Text(action, "PLAY AGAIN", 22, Ink), Vector2.zero, Vector2.one,
            new Vector2(28, 0), new Vector2(-28, 0));
        returnToMenu = MenuButton(results, "MAIN MENU", ResultsTile, Color.white, 19, () =>
        {
            restart.interactable = returnToMenu.interactable = false;
            menuAction?.Invoke();
        });
        Fit((RectTransform)returnToMenu.transform, new Vector2(.5f, 0f), Vector2.right,
            new Vector2(4, 15), new Vector2(-16, 65));
        results.gameObject.SetActive(false);
    }

    private void AnimateResults()
    {
        if (resultsFade.interactable)
        {
            return;
        }

        float t = Mathf.Clamp01((Time.unscaledTime - revealStarted) / ResultsRevealTime);
        float remaining = 1f - t;
        float eased = 1f - remaining * remaining * remaining;
        resultsFade.alpha = dimmerFade.alpha = eased;
        results.localScale = Vector3.one * (resultsScale * Mathf.Lerp(.95f, 1f, eased));
        if (t >= 1f)
        {
            resultsFade.blocksRaycasts = true;
            resultsFade.interactable = true;
            if (!audioSettingsOverlay.gameObject.activeSelf)
            {
                (openBox != null && openBox.interactable ? openBox : restart).Select();
            }
        }
    }

    private void AddResultIcon(RectTransform parent, int tile, Color color, Vector2 position, int size)
    {
        if (resultsIcons == null)
        {
            return;
        }

        RectTransform icon = Child(parent, "Icon");
        RawImage image = icon.gameObject.AddComponent<RawImage>();
        image.texture = resultsIcons;
        // Sample inside the atlas tile so bilinear filtering does not pull in neighbors.
        float inset = .5f / resultsIcons.width;
        image.uvRect = new Rect(tile * .25f + inset, 0, .25f - 2f * inset, 1);
        image.color = color;
        image.raycastTarget = false;
        Fit(icon, Vector2.zero, Vector2.zero, position, position + Vector2.one * size);
    }

    private TMP_Text AddStat(RectTransform parent, int index, int columns, float top, float height, int size)
    {
        int column = index % columns;
        RectTransform card = Box(parent, StatNames[index], Tile);
        Fit(card, new Vector2((float)column / columns, 1), new Vector2((float)(column + 1) / columns, 1),
            new Vector2(4, -top), new Vector2(-4, -top + height));
        Fit(Text(card, StatNames[index], 14, Muted), Vector2.zero, Vector2.one, new Vector2(3, 27), new Vector2(-3, -3));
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
            Fit(icon, Vector2.up, Vector2.up, new Vector2(5, -32), new Vector2(33, -4));
        }

        Fit(Text(card, label, 12, Color.white), Vector2.zero, Vector2.one, new Vector2(33, 11), new Vector2(-35, -2));
        RectTransform timer = Text(card, "0s", 16, tint);
        Fit(timer, Vector2.right, Vector2.one, new Vector2(-34, 11), new Vector2(-5, -2));
        RectTransform bar = Box(card, "Timer track", Tile);
        Fit(bar, Vector2.zero, Vector2.right, new Vector2(9, 6), new Vector2(-9, 10));
        RectTransform fill = Box(bar, "Remaining", tint);
        Fit(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        card.gameObject.SetActive(false);
        return new BonusView { card = card, timer = timer.GetComponent<TMP_Text>(), fill = fill };
    }

    private void Resize(bool force = false)
    {
        Rect safe = Screen.safeArea;
        var screen = new Vector2Int(Screen.width, Screen.height);
        if ((!force && safe == lastSafeArea && screen == lastScreenSize) || safe.width <= 0 || safe.height <= 0)
        {
            return;
        }

        lastSafeArea = safe;
        lastScreenSize = screen;
        float scale = Mathf.Min(safe.width / ReferenceResolution.x, safe.height / ReferenceResolution.y);
        rootScaler.scaleFactor = scale;
        canvas.scaleFactor = scale;
        Fit(safeRoot, new Vector2(safe.xMin / screen.x, safe.yMin / screen.y),
            new Vector2(safe.xMax / screen.x, safe.yMax / screen.y), Vector2.zero, Vector2.zero);

        float width = Mathf.Max(1f, safe.width / scale - 24);
        TopCenter(hud, Mathf.Min(width, 568), 80, 10);
        ResizeWordHunt(width);
        ResizeStartMenu(width, safe.width >= safe.height);
        ResizeAudioSettings(width);
        float resultWidth = Mathf.Min(width, 476);
        var center = new Vector2(.5f, .5f);
        float resultHeight = rewardPreview == null ? ResultsHeight : RewardResultsHeight;
        var halfSize = new Vector2(resultWidth / 2f, resultHeight / 2f);
        Fit(results, center, center, -halfSize, halfSize);
        resultsScale = Mathf.Clamp01(Mathf.Max(1f, safe.height / scale - 16f) / resultHeight);
        if (resultsFade.interactable)
        {
            results.localScale = Vector3.one * resultsScale;
        }
    }

    private RectTransform Text(RectTransform parent, string title, int size, Color color)
    {
        RectTransform rect = Child(parent, title);
        // Configure TMP before its first enable and layout.
        rect.gameObject.SetActive(false);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = title;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = size;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * .69f;
        text.fontSizeMax = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Truncate;
        rect.gameObject.SetActive(true);
        return rect;
    }

    private TMP_Text AddKeyStat()
    {
        const int size = 24;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int radiusSquared = (x - 6) * (x - 6) + (y - 13) * (y - 13);
                bool bow = radiusSquared <= 36 && radiusSquared >= 9;
                bool shaft = x >= 10 && x <= 22 && y >= 12 && y <= 14;
                bool teeth = (x == 17 || x >= 21) && x <= 22 && y >= 8 && y < 12;
                if (bow || shaft || teeth)
                {
                    pixels[y * size + x] = (Color32)KeyBlue;
                }
            }
        }

        keyIcon = new Texture2D(size, size, TextureFormat.RGBA32, false);
        keyIcon.SetPixels32(pixels);
        keyIcon.Apply(false, true);

        return AddPickupStat("Keys", keyIcon, KeyBlue, 4);
    }

    private int Stat(int index) => index switch
    {
        0 => score.Score,
        1 => score.Coins,
        2 => score.DistanceMetres,
        3 => score.BestScore,
        4 => score.Keys,
        _ => score.MysteryBox.HasCollected ? 1 : 0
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
