using System;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class RunnerHud
{
    private Button quitButton;
    private Button returnToMenu;
    private Action menuAction;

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

    private static void QuitGame()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
