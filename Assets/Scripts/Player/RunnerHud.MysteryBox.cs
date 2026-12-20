using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class RunnerHud
{
    private Button openBox;
    private RawImage rewardImage;
    private TMP_Text rewardTitle;
    private TMP_Text rewardHint;
    private Texture2D mysteryBoxIcon;
    private MysteryBoxPreview rewardPreview;
    private float resultsScale = 1f;

    private void BuildMysteryBox()
    {
        RectTransform card = Box(results, "Mystery Box reward", ResultsTile);
        Fit(card, Vector2.up, Vector2.one, new Vector2(16, -374), new Vector2(-16, -260));

        RectTransform preview = Child(card, "3D reward preview");
        Fit(preview, Vector2.zero, Vector2.up, new Vector2(7, 4), new Vector2(113, -4));
        rewardImage = preview.gameObject.AddComponent<RawImage>();
        rewardImage.raycastTarget = false;

        RectTransform title = Text(card, "MYSTERY BOX", 22, Color.white);
        Fit(title, Vector2.zero, Vector2.one, new Vector2(117, 57), new Vector2(-10, -12));
        rewardTitle = title.GetComponent<TMP_Text>();

        RectTransform action = Box(card, "Open Box", Gold);
        Fit(action, Vector2.zero, Vector2.right, new Vector2(123, 12), new Vector2(-16, 51));
        Image image = action.GetComponent<Image>();
        image.raycastTarget = true;
        openBox = action.gameObject.AddComponent<Button>();
        openBox.targetGraphic = image;
        Fit(Text(action, "OPEN BOX", 18, Ink), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        openBox.onClick.AddListener(OpenMysteryBox);

        RectTransform hint = Text(card, "Press H during your next run", 15, Mint);
        Fit(hint, Vector2.zero, Vector2.right, new Vector2(117, 12), new Vector2(-10, 51));
        rewardHint = hint.GetComponent<TMP_Text>();
        hint.gameObject.SetActive(false);
    }

    private void OpenMysteryBox()
    {
        if (rewardPreview == null || !score.MysteryBox.TryOpen())
        {
            return;
        }

        rewardPreview.TryOpen();
        RunnerAudio.Play(RunnerAudio.Cue.MysteryBox);
        openBox.interactable = false;
        restart.interactable = returnToMenu.interactable = false;
    }

    private void UpdateMysteryBoxPreview()
    {
        if (rewardPreview == null || !rewardPreview.Update() || rewardHint.gameObject.activeSelf)
        {
            return;
        }

        rewardTitle.text = "YOU WON A HOVERBOARD!";
        rewardHint.gameObject.SetActive(true);
        openBox.gameObject.SetActive(false);
        restart.interactable = returnToMenu.interactable = true;
        if (!audioSettingsOverlay.gameObject.activeSelf)
        {
            restart.Select();
        }
    }

    private TMP_Text AddMysteryBoxStat()
    {
        const int size = 24;
        var pixels = new Color32[size * size];
        for (int y = 3; y <= 20; y++)
        {
            for (int x = 3; x <= 20; x++)
            {
                bool lid = y >= 17 || y <= 4;
                bool questionMark = (y == 14 && x >= 9 && x <= 13) ||
                    (y == 13 && (x == 8 || x == 14)) ||
                    (y == 12 && x == 14) || (y == 11 && x == 13) ||
                    (y >= 9 && y <= 10 && x == 12) || (y == 7 && x == 12);
                pixels[y * size + x] = lid || questionMark ? (Color32)Gold : new Color32(139, 75, 219, 255);
            }
        }

        mysteryBoxIcon = new Texture2D(size, size, TextureFormat.RGBA32, false);
        mysteryBoxIcon.SetPixels32(pixels);
        mysteryBoxIcon.Apply(false, true);
        return AddPickupStat("Mystery Box", mysteryBoxIcon, Gold, 5);
    }

    private TMP_Text AddPickupStat(string label, Texture2D texture, Color tint, int column)
    {
        RectTransform card = Box(hud, label, Tile);
        int columns = liveValues.Length;
        Fit(card, new Vector2((float)column / columns, 1f), new Vector2((float)(column + 1) / columns, 1f),
            new Vector2(4, -71), new Vector2(-4, -13));

        RectTransform icon = Child(card, "Icon");
        var image = icon.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        TopCenter(icon, 22, 22, 3);
        RectTransform value = Text(card, "0", 24, tint);
        Fit(value, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -19));
        return value.GetComponent<TMP_Text>();
    }

}
