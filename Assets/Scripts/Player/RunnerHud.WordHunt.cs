using System.Text;
using TMPro;
using UnityEngine;

public sealed partial class RunnerHud
{
    private const float CelebrationDuration = 4f;
    private const float WordCardHeight = 76f;
    private const float WordCardInset = 12f;
    private WordHunt wordHunt;
    private RectTransform wordCard;
    private RectTransform wordCelebration;
    private CanvasGroup wordCelebrationFade;
    private TMP_Text wordFirstRow;
    private TMP_Text wordSecondRow;
    private TMP_Text wordCounter;
    private readonly RectTransform[] wordSparks = new RectTransform[16];
    private int displayedLetters = -1;

    private void BuildWordHunt()
    {
        wordHunt = FindAnyObjectByType<WordHunt>();
        if (wordHunt == null)
        {
            return;
        }

        wordCard = Box(safeRoot, "Word Hunt", new Color32(15, 33, 50, 244));
        wordCounter = WordLabel(wordCard, "WORD HUNT  0/22", 14, Gold, 5, 18);
        wordFirstRow = WordLabel(wordCard, WordHunt.FirstRow, 17, Color.white, 25, 20);
        wordSecondRow = WordLabel(wordCard, WordHunt.SecondRow, 17, Color.white, 46, 20);

        wordCelebration = Box(safeRoot, "Word Hunt celebration", ResultsBlue);
        wordCelebrationFade = wordCelebration.gameObject.AddComponent<CanvasGroup>();
        wordCelebrationFade.blocksRaycasts = false;
        wordCelebrationFade.interactable = false;
        WordLabel(wordCelebration, "WORD HUNT COMPLETED!", 13, Gold, 5, 17);
        WordLabel(wordCelebration, WordHunt.FirstRow, 13, Gold, 23, 14);
        WordLabel(wordCelebration, WordHunt.SecondRow, 13, Gold, 37, 14);
        WordLabel(wordCelebration, "+1000", 12, Color.white, 54, 15);
        for (int i = 0; i < wordSparks.Length; i++)
        {
            wordSparks[i] = Box(wordCelebration, "Golden particle", i % 3 == 0 ? Color.white : Gold);
        }
        wordCelebration.gameObject.SetActive(false);
    }

    private TMP_Text WordLabel(RectTransform parent, string value, int size, Color color, float top, float height)
    {
        RectTransform label = Text(parent, value, size, color);
        Fit(label, Vector2.up, Vector2.one, new Vector2(8, -top - height), new Vector2(-8, -top));
        return label.GetComponent<TMP_Text>();
    }

    private void ResizeWordHunt(float width)
    {
        if (wordCard != null)
        {
            float columnWidth = Mathf.Clamp(width * .5f - WordCardInset, 1f, 209f);
            float spaceBesideScore = (width - Mathf.Min(width, 568f)) * .5f + WordCardInset;
            // Narrow screens reserve the rows above this column for the score and bonuses.
            float top = spaceBesideScore >= columnWidth + 2f * WordCardInset ? 10f : 137f;
            DockWordPanel(wordCard, columnWidth, WordCardHeight, top);
            DockWordPanel(wordCelebration, columnWidth, 74f, top + WordCardHeight + 6f);
        }
    }

    private static void DockWordPanel(RectTransform panel, float width, float height, float top)
    {
        Fit(panel, Vector2.up, Vector2.up,
            new Vector2(WordCardInset, -top - height), new Vector2(WordCardInset + width, -top));
    }

    private void HideWordHunt()
    {
        if (wordCard != null)
        {
            wordCard.gameObject.SetActive(false);
            wordCelebration.gameObject.SetActive(false);
        }
    }

    private void UpdateWordHunt()
    {
        if (wordCard == null || !wordCard.gameObject.activeSelf)
        {
            return;
        }

        int progress = wordHunt.Progress;
        if (progress != displayedLetters)
        {
            displayedLetters = progress;
            wordCounter.text = $"WORD HUNT  {progress}/{WordHunt.Letters.Length}";
            wordFirstRow.text = ColorWord(WordHunt.FirstRow, progress);
            wordSecondRow.text = ColorWord(WordHunt.SecondRow, progress - WordHunt.FirstRow.Length);
        }

        float elapsed = Time.unscaledTime - wordHunt.CelebrationStarted;
        bool celebrating = wordHunt.CelebrationStarted >= 0 && elapsed < CelebrationDuration;
        if (wordCelebration.gameObject.activeSelf != celebrating)
        {
            wordCelebration.gameObject.SetActive(celebrating);
        }
        if (!celebrating)
        {
            return;
        }

        wordCelebrationFade.alpha = Mathf.Clamp01(elapsed * 9f) * Mathf.Clamp01((CelebrationDuration - elapsed) * 2f);
        wordCelebration.localScale = Vector3.one * (1f + .055f * Mathf.Sin(elapsed * 11f) * Mathf.Exp(-elapsed * 2f));
        for (int i = 0; i < wordSparks.Length; i++)
        {
            float time = (elapsed * 1.35f + i / (float)wordSparks.Length) % 1f;
            float angle = i * 2.39996f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 radius = wordCelebration.rect.size * .40f;
            Vector2 offset = Vector2.Scale(direction, radius) * (.3f + time * .7f);
            float size = Mathf.Lerp(4f, 1f, time);
            var center = new Vector2(.5f, .5f);
            Fit(wordSparks[i], center, center, offset - Vector2.one * size, offset + Vector2.one * size);
        }
    }

    private static string ColorWord(string row, int count)
    {
        count = Mathf.Clamp(count, 0, row.Length);
        var text = new StringBuilder();
        text.Append("<color=#FFC451>").Append(row, 0, count);
        text.Append("</color><color=#B9C9D8>").Append(row, count, row.Length - count);
        return text.Append("</color>").ToString();
    }
}
