using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class RunnerGameOver : MonoBehaviour
{
    [SerializeField] private RunnerController runner;

    private bool visible;
    private bool restartRequested;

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

    private void RestartRun()
    {
        if (restartRequested)
        {
            return;
        }

        restartRequested = true;
        SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
    }

    private void OnGUI()
    {
        if (!visible)
        {
            return;
        }

        float width = Mathf.Min(360f, Screen.width - 24f);
        var panel = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.28f, width, 118f);
        GUI.Box(panel, GUIContent.none);
        var title = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 28,
            fontStyle = FontStyle.Bold
        };
        GUI.Label(new Rect(panel.x, panel.y + 8f, width, 48f), "Game Over", title);
        if (GUI.Button(new Rect(panel.center.x - 80f, panel.y + 64f, 160f, 36f), "Restart"))
        {
            RestartRun();
        }
    }
}