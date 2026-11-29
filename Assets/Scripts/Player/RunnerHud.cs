using UnityEngine;

[DisallowMultipleComponent]
public sealed class RunnerHud : MonoBehaviour
{
    [SerializeField] private RunnerScore score;

    private GUIStyle caption;
    private GUIStyle value;

    private void Awake()
    {
        if (score == null)
        {
            Debug.LogError("Assign RunnerScore to the HUD.", this);
            enabled = false;
        }
    }

    private void OnGUI()
    {
        if (caption == null)
        {
            caption = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            value = new GUIStyle(caption);
            caption.normal.textColor = new Color(0.72f, 0.86f, 0.95f);
        }

        Rect safe = Screen.safeArea;
        float width = Mathf.Min(528f, safe.width - 24f);
        if (width <= 0f)
        {
            return;
        }

        float scale = Mathf.Clamp(width / 440f, 0.65f, 1f);
        float height = 66f * scale;
        float left = safe.x + (safe.width - width) * 0.5f;
        float top = Screen.height - safe.yMax + 12f;
        float columnWidth = width / 4f;
        var panel = new Rect(left, top, width, height);
        Color original = GUI.color;
        GUI.color = new Color(0.035f, 0.075f, 0.13f, 0.94f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = new Color(0.24f, 0.8f, 0.87f);
        GUI.DrawTexture(new Rect(left, top, width, 3f), Texture2D.whiteTexture);
        GUI.color = original;

        caption.fontSize = Mathf.RoundToInt(12f * scale);
        value.fontSize = Mathf.RoundToInt(23f * scale);
        DrawStat(left, top, columnWidth, scale, "DISTANCE", $"{score.DistanceMetres:N0} m", Color.white);
        DrawStat(left + columnWidth, top, columnWidth, scale, "COINS", score.Coins.ToString("N0"), new Color(1f, 0.8f, 0.28f));
        DrawStat(left + 2f * columnWidth, top, columnWidth, scale, "SCORE", score.Score.ToString("N0"), Color.white);
        DrawStat(left + 3f * columnWidth, top, columnWidth, scale, "BEST", score.BestScore.ToString("N0"), new Color(0.44f, 0.92f, 0.95f));
    }

    private void DrawStat(float x, float y, float width, float scale, string label, string text, Color color)
    {
        GUI.Label(new Rect(x, y + 8f * scale, width, 18f * scale), label, caption);
        value.normal.textColor = color;
        GUI.Label(new Rect(x, y + 25f * scale, width, 32f * scale), text, value);
    }
}