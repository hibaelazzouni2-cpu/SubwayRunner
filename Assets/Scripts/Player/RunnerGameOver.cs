using UnityEngine;

[DisallowMultipleComponent]
public sealed class RunnerGameOver : MonoBehaviour
{
    [SerializeField] private RunnerController runner;

    private bool visible;

    private void Awake()
    {
        if (runner == null)
        {
            Debug.LogError("Assign the RunnerController to the Game Over display.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        visible = runner.IsDead;
        runner.PlayerDied += ShowGameOver;
    }

    private void OnDisable()
    {
        if (runner != null)
        {
            runner.PlayerDied -= ShowGameOver;
        }
    }

    private void ShowGameOver()
    {
        visible = true;
    }

    private void OnGUI()
    {
        if (!visible)
        {
            return;
        }

        float width = Mathf.Min(360f, Screen.width - 24f);
        var panel = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.2f, width, 72f);
        GUI.Box(panel, GUIContent.none);
        var title = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 28,
            fontStyle = FontStyle.Bold
        };
        GUI.Label(panel, "Game Over", title);
    }
}