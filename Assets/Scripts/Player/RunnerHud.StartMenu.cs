using UnityEngine;
using UnityEngine.UI;

public sealed partial class RunnerHud
{
    private static readonly Color PlayGreen = new Color32(171, 247, 115, 255);
    private RectTransform startMenu;
    private RectTransform playButton;

    private void BuildStartMenu()
    {
        if (score.Runner == null || score.Runner.HasStarted)
        {
            return;
        }

        hud.gameObject.SetActive(false);
        HideWordHunt();

        startMenu = Box(safeRoot, "Start screen", new Color32(12, 30, 54, 246));
        TopCenter(Box(startMenu, "Gold rule", Gold), 54, 4, 17);
        Fit(Text(startMenu, "SUBWAY RUNNER", 44, Color.white), Vector2.up, Vector2.one,
            new Vector2(12, -82), new Vector2(-12, -30));
        Fit(Text(startMenu, WordHunt.FirstRow + " " + WordHunt.SecondRow, 15, Gold),
            Vector2.up, Vector2.one, new Vector2(12, -114), new Vector2(-12, -83));

        playButton = Box((RectTransform)canvas.transform, "Play", PlayGreen);
        playButton.anchorMin = playButton.anchorMax = playButton.pivot = new Vector2(.5f, .5f);
        playButton.anchoredPosition = Vector2.zero;
        Image image = playButton.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = playButton.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color32(255, 255, 236, 255);
        colors.pressedColor = new Color32(195, 224, 180, 255);
        colors.selectedColor = new Color32(239, 255, 226, 255);
        button.colors = colors;
        var shadow = playButton.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(12, 30, 54, 200);
        shadow.effectDistance = new Vector2(0f, -5f);
        button.onClick.AddListener(StartFromMenu);
        Fit(Text(playButton, "PLAY", 34, Ink), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        quitButton = MenuButton((RectTransform)canvas.transform, "QUIT", Tile, Color.white, 18, QuitGame);
        Fit((RectTransform)quitButton.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
            new Vector2(-82, -100), new Vector2(82, -54));
        button.Select();
    }

    private void StartFromMenu()
    {
        if (!score.Runner.TryStartRun())
        {
            return;
        }

        startMenu.gameObject.SetActive(false);
        playButton.gameObject.SetActive(false);
        quitButton.gameObject.SetActive(false);
        hud.gameObject.SetActive(true);
        if (wordCard != null)
        {
            wordCard.gameObject.SetActive(true);
        }
    }

    private void AnimatePlayButton()
    {
        playButton.localScale = Vector3.one * (1f + .018f * Mathf.Sin(Time.unscaledTime * 4.2f));
    }

    private void ResizeStartMenu(float width, bool landscape)
    {
        if (startMenu == null)
        {
            return;
        }

        float buttonWidth = Mathf.Min(328f, width);
        playButton.sizeDelta = new Vector2(buttonWidth, 76f);

        float panelWidth = Mathf.Min(420f, width * .43f);
        float buttonLeft = (Screen.width / 2f - Screen.safeArea.xMin) / canvas.scaleFactor - buttonWidth * .52f;
        if (landscape && buttonLeft >= 24f + panelWidth)
        {
            var anchor = new Vector2(0f, .53f);
            Fit(startMenu, anchor, anchor, new Vector2(12f, -66f), new Vector2(12f + panelWidth, 66f));
        }
        else
        {
            TopCenter(startMenu, Mathf.Min(390f, width), 132f, 16f);
        }
    }
}
