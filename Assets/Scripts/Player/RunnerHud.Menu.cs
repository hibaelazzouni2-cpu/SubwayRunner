using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class RunnerHud
{
    private const float MenuWidth = 480f;
    private const float MenuHeight = 474f;
    private const float MenuFadeTime = 0.26f;
    private const string VolumePreference = "SubwayRunner.MasterVolume";
    private const string MutePreference = "SubwayRunner.Mute";

    private RectTransform menuRoot;
    private RectTransform menuPanel;
    private RectTransform menuActions;
    private RectTransform audioSettings;
    private CanvasGroup menuFade;
    private Texture2D menuShade;
    private Button playButton;
    private TMP_Text muteLabel;
    private TMP_Text volumeLabel;
    private Action beginRun;
    private float menuTransitionAt;
    private float masterVolume;
    private bool muted;
    private bool leavingMenu;

    internal void ShowMainMenu(Action onPlay)
    {
        beginRun = onPlay;
        hud.gameObject.SetActive(false);
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, 1f));
        muted = PlayerPrefs.GetInt(MutePreference, 0) != 0;
        AudioListener.volume = muted ? 0f : masterVolume;

        BuildMainMenu();
        menuTransitionAt = Time.unscaledTime;
        menuFade.alpha = 0f;
        menuFade.interactable = false;
        Resize(true);
    }

    private void BuildMainMenu()
    {
        menuRoot = Child(safeRoot, "Main Menu");
        Fit(menuRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        menuFade = menuRoot.gameObject.AddComponent<CanvasGroup>();

        RectTransform shade = Child(menuRoot, "Railway backdrop shading");
        Fit(shade, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        const int shadeWidth = 128;
        var pixels = new Color32[shadeWidth];
        for (int x = 0; x < shadeWidth; x++)
        {
            float fade = Mathf.SmoothStep(0f, 1f, x / (shadeWidth * 0.83f));
            pixels[x] = new Color32(5, 14, 26, (byte)Mathf.RoundToInt(Mathf.Lerp(224f, 16f, fade)));
        }
        menuShade = new Texture2D(shadeWidth, 1, TextureFormat.RGBA32, false);
        menuShade.wrapMode = TextureWrapMode.Clamp;
        menuShade.SetPixels32(pixels);
        menuShade.Apply(false, true);
        var background = shade.gameObject.AddComponent<RawImage>();
        background.texture = menuShade;
        background.raycastTarget = false;

        menuPanel = Box(menuRoot, "Subway Runner main menu", new Color32(12, 28, 47, 239));
        TopCenter(Box(menuPanel, "Title accent", Gold), 66f, 4f, 31f, -167f);

        RectTransform subway = Text(menuPanel, "SUBWAY", 76, Color.white);
        RectTransform runnerTitle = Text(menuPanel, "RUNNER", 76, Gold);
        TopCenter(subway, 400f, 76f, 37f);
        TopCenter(runnerTitle, 400f, 76f, 105f);
        subway.GetComponent<TMP_Text>().characterSpacing = 2f;
        runnerTitle.GetComponent<TMP_Text>().characterSpacing = 2f;

        RectTransform best = Box(menuPanel, "Best score", Tile);
        TopCenter(best, 368f, 49f, 197f);
        Fit(Text(best, "BEST SCORE", 15, Muted), Vector2.zero, new Vector2(0.50f, 1f),
            new Vector2(12f, 0f), Vector2.zero);
        Fit(Text(best, score.BestScore.ToString("N0"), 25, Gold), new Vector2(0.50f, 0f), Vector2.one,
            Vector2.zero, new Vector2(-12f, 0f));

        menuActions = Child(menuPanel, "Menu actions");
        Fit(menuActions, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        playButton = MenuButton(menuActions, "PLAY", Gold, Ink, 33, BeginMenuExit);
        TopCenter((RectTransform)playButton.transform, 368f, 68f, 269f);
        Button settings = MenuButton(menuActions, "SETTINGS", Tile, Color.white, 18, () => ShowAudioSettings(true));
        Button quit = MenuButton(menuActions, "QUIT", Tile, Color.white, 18, QuitGame);
        TopCenter((RectTransform)settings.transform, 177f, 51f, 353f, -95.5f);
        TopCenter((RectTransform)quit.transform, 177f, 51f, 353f, 95.5f);

        BuildAudioSettings();
    }

    private void BuildAudioSettings()
    {
        audioSettings = Child(menuPanel, "Audio settings");
        Fit(audioSettings, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TopCenter(Text(audioSettings, "MASTER VOLUME", 15, Muted), 220f, 24f, 260f, -70f);
        volumeLabel = Text(audioSettings, "", 16, Gold).GetComponent<TMP_Text>();
        TopCenter((RectTransform)volumeLabel.transform, 76f, 24f, 260f, 143f);

        RectTransform control = Child(audioSettings, "Master volume");
        TopCenter(control, 368f, 40f, 290f);
        var slider = control.gameObject.AddComponent<Slider>();
        RectTransform track = Box(control, "Track", Tile);
        Fit(track, Vector2.zero, Vector2.one, new Vector2(10f, 15f), new Vector2(-10f, -15f));
        RectTransform fill = Box(track, "Volume fill", Gold);
        Fit(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform handleArea = Child(control, "Handle area");
        Fit(handleArea, Vector2.zero, Vector2.one, new Vector2(11f, 0f), new Vector2(-11f, 0f));
        RectTransform handle = Box(handleArea, "Volume handle", Color.white);
        Fit(handle, Vector2.zero, Vector2.up, new Vector2(-11f, 9f), new Vector2(11f, -9f));
        Image handleImage = handle.GetComponent<Image>();
        handleImage.raycastTarget = true;
        track.GetComponent<Image>().raycastTarget = true;
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.SetValueWithoutNotify(masterVolume);
        slider.onValueChanged.AddListener(value =>
        {
            masterVolume = value;
            ApplyAudioSettings();
        });

        Button mute = MenuButton(audioSettings, "MUTE", Tile, Color.white, 18, () =>
        {
            muted = !muted;
            ApplyAudioSettings();
        });
        muteLabel = mute.GetComponentInChildren<TMP_Text>();
        Button back = MenuButton(audioSettings, "BACK", Tile, Color.white, 18, () => ShowAudioSettings(false));
        TopCenter((RectTransform)mute.transform, 177f, 51f, 353f, -95.5f);
        TopCenter((RectTransform)back.transform, 177f, 51f, 353f, 95.5f);
        RefreshAudioLabels();
        audioSettings.gameObject.SetActive(false);
    }

    private Button MenuButton(RectTransform parent, string label, Color background, Color foreground, int size, Action onClick)
    {
        RectTransform rect = Box(parent, label, background);
        Image image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color32(255, 242, 215, 255);
        colors.selectedColor = new Color32(255, 246, 226, 255);
        colors.pressedColor = new Color32(213, 199, 179, 255);
        colors.fadeDuration = 0.14f;
        button.colors = colors;
        Fit(Text(rect, label, size, foreground), Vector2.zero, Vector2.one,
            new Vector2(8f, 1f), new Vector2(-8f, -1f));
        button.onClick.AddListener(() => onClick());
        return button;
    }

    private void ShowAudioSettings(bool show)
    {
        menuActions.gameObject.SetActive(!show);
        audioSettings.gameObject.SetActive(show);
        if (show)
        {
            audioSettings.GetComponentInChildren<Slider>().Select();
        }
        else
        {
            PlayerPrefs.Save();
            playButton.Select();
        }
    }

    private void ApplyAudioSettings()
    {
        AudioListener.volume = muted ? 0f : masterVolume;
        PlayerPrefs.SetFloat(VolumePreference, masterVolume);
        PlayerPrefs.SetInt(MutePreference, muted ? 1 : 0);
        RefreshAudioLabels();
    }

    private void RefreshAudioLabels()
    {
        volumeLabel.text = $"{Mathf.RoundToInt(masterVolume * 100f)}%";
        muteLabel.text = muted ? "UNMUTE" : "MUTE";
    }

    private void ResizeMainMenu(Vector2 available)
    {
        if (menuPanel == null)
        {
            return;
        }

        float scale = Mathf.Clamp01(Mathf.Min((available.x - 24f) / MenuWidth, (available.y - 24f) / MenuHeight));
        scale = Mathf.Max(0.05f, scale);
        menuPanel.localScale = Vector3.one * scale;
        bool wide = available.x >= 880f;
        menuPanel.anchorMin = menuPanel.anchorMax = new Vector2(wide ? 0f : 0.5f, 0.5f);
        menuPanel.pivot = new Vector2(wide ? 0f : 0.5f, 0.5f);
        menuPanel.sizeDelta = new Vector2(MenuWidth, MenuHeight);
        menuPanel.anchoredPosition = new Vector2(wide ? Mathf.Clamp(available.x * 0.07f, 44f, 114f) : 0f, 0f);
    }

    private bool UpdateMainMenu()
    {
        if (menuRoot == null || !menuRoot.gameObject.activeSelf)
        {
            return false;
        }

        float t = Mathf.Clamp01((Time.unscaledTime - menuTransitionAt) / MenuFadeTime);
        float fade = Mathf.SmoothStep(0f, 1f, t);
        menuFade.alpha = leavingMenu ? 1f - fade : fade;
        if (leavingMenu)
        {
            if (t >= 1f)
            {
                menuRoot.gameObject.SetActive(false);
                hud.gameObject.SetActive(true);
                Action start = beginRun;
                beginRun = null;
                start?.Invoke();
            }
        }
        else
        {
            if (t >= 1f && !menuFade.interactable)
            {
                menuFade.interactable = true;
                playButton.Select();
            }
            float pulse = 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 3.2f);
            playButton.transform.localScale = Vector3.one * pulse;
        }

        return true;
    }

    private void BeginMenuExit()
    {
        if (leavingMenu)
        {
            return;
        }

        leavingMenu = true;
        menuTransitionAt = Time.unscaledTime;
        menuFade.interactable = false;
        PlayerPrefs.Save();
    }

    private static void QuitGame()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void DisposeMainMenu()
    {
        if (menuShade != null)
        {
            Destroy(menuShade);
        }
    }
}
