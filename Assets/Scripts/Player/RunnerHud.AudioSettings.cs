using UnityEngine;
using UnityEngine.UI;

public sealed partial class RunnerHud
{
    private RunnerAudio audio;
    private RectTransform audioSettingsOverlay;
    private RectTransform audioSettingsPanel;
    private Button audioSettingsButton;
    private Button closeAudioSettingsButton;
    private Slider musicSlider;
    private Slider effectsSlider;

    private void BuildAudioSettings(RectTransform root)
    {
        audio = RunnerAudio.Attach(transform, score.Runner);
        RectTransform entry = Box(safeRoot, "Settings", ResultsTile);
        Fit(entry, Vector2.one, Vector2.one, new Vector2(-105f, -37f), new Vector2(-9f, -8f));
        audioSettingsButton = MakeAudioButton(entry, "SETTINGS", Color.white);
        audioSettingsButton.onClick.AddListener(OpenAudioSettings);

        audioSettingsOverlay = Box(root, "Audio Settings", new Color(.02f, .04f, .07f, .85f), false);
        audioSettingsOverlay.GetComponent<Image>().raycastTarget = true;
        Fit(audioSettingsOverlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform panel = Box(audioSettingsOverlay, "Sound controls", ResultsBlue);
        audioSettingsPanel = panel;
        TopCenter(Text(panel, "SETTINGS", 28, Color.white), 230f, 36f, 13f);
        musicSlider = MakeVolumeSlider(panel, "Music", 63f, audio.MusicVolume);
        effectsSlider = MakeVolumeSlider(panel, "Sound effects", 123f, audio.EffectsVolume);
        musicSlider.onValueChanged.AddListener(audio.SetMusicVolume);
        effectsSlider.onValueChanged.AddListener(audio.SetEffectsVolume);

        RectTransform close = Box(panel, "Done", Gold);
        Fit(close, Vector2.zero, Vector2.right, new Vector2(20f, 12f), new Vector2(-20f, 49f));
        closeAudioSettingsButton = MakeAudioButton(close, "DONE", Ink);
        closeAudioSettingsButton.onClick.AddListener(CloseAudioSettings);
        musicSlider.navigation = SettingsNavigation(closeAudioSettingsButton, effectsSlider);
        effectsSlider.navigation = SettingsNavigation(musicSlider, closeAudioSettingsButton);
        closeAudioSettingsButton.navigation = SettingsNavigation(effectsSlider, musicSlider);
        audioSettingsOverlay.gameObject.SetActive(false);
        UpdateAudioSettingsButton();
    }

    private void ResizeAudioSettings(float width)
    {
        float halfWidth = Mathf.Min(175f, width * .5f);
        Vector2 center = new(.5f, .5f);
        Fit(audioSettingsPanel, center, center, new Vector2(-halfWidth, -123f), new Vector2(halfWidth, 123f));
    }

    private void UpdateAudioSettingsButton()
    {
        bool inMenu = startMenu != null && startMenu.gameObject.activeSelf;
        bool available = inMenu || results.gameObject.activeSelf;
        if (audioSettingsButton.gameObject.activeSelf != available)
        {
            audioSettingsButton.gameObject.SetActive(available);
        }
    }

    private void OpenAudioSettings()
    {
        audioSettingsOverlay.gameObject.SetActive(true);
        musicSlider.Select();
    }

    private void CloseAudioSettings()
    {
        PlayerPrefs.Save();
        audioSettingsOverlay.gameObject.SetActive(false);
        audioSettingsButton.Select();
    }

    private Button MakeAudioButton(RectTransform surface, string label, Color color)
    {
        var image = surface.GetComponent<Image>();
        image.raycastTarget = true;
        var button = surface.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Fit(Text(surface, label, 14, color), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    private Slider MakeVolumeSlider(RectTransform parent, string label, float top, float value)
    {
        RectTransform row = Child(parent, label + " volume");
        Fit(row, Vector2.up, Vector2.one, new Vector2(20f, -top - 49f), new Vector2(-20f, -top));
        Fit(Text(row, label, 17, Color.white), Vector2.up, Vector2.one, new Vector2(0f, -22f), Vector2.zero);

        RectTransform track = Box(row, label + " slider", Tile);
        Fit(track, Vector2.zero, Vector2.right, new Vector2(0f, 3f), new Vector2(0f, 23f));
        RectTransform fillArea = Child(track, "Fill area");
        Fit(fillArea, Vector2.zero, Vector2.one, new Vector2(7f, 4f), new Vector2(-7f, -4f));
        RectTransform fill = Box(fillArea, "Volume fill", Mint);

        RectTransform handleArea = Child(track, "Handle area");
        Fit(handleArea, Vector2.zero, Vector2.one, new Vector2(7f, 0f), new Vector2(-7f, 0f));
        RectTransform handle = Box(handleArea, "Volume handle", Color.white);
        handle.sizeDelta = new Vector2(15f, 0f);

        Image trackImage = track.GetComponent<Image>();
        trackImage.raycastTarget = true;
        var slider = track.gameObject.AddComponent<Slider>();
        slider.targetGraphic = trackImage;
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.SetValueWithoutNotify(value);
        return slider;
    }

    private static Navigation SettingsNavigation(Selectable up, Selectable down) =>
        new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };
}
