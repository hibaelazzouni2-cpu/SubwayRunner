using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class RunnerGameOver : MonoBehaviour
{
    [SerializeField] private RunnerController runner;
    [SerializeField] private RunnerHud hud;
    [SerializeField, Min(0f)] private float revealDelay = 0.95f;

    private bool restartRequested;

    private void Awake()
    {
        if (runner == null || hud == null)
        {
            Debug.LogError("Assign RunnerController and RunnerHud to the results screen.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        runner.PlayerDied += ScheduleResults;
        if (runner.IsDead)
        {
            ScheduleResults();
        }
    }

    private void OnDisable()
    {
        if (runner != null)
        {
            runner.PlayerDied -= ScheduleResults;
        }

        StopAllCoroutines();
    }

    private void ScheduleResults()
    {
        StartCoroutine(RevealResults());
    }

    private IEnumerator RevealResults()
    {
        // Give Jake's fall time to read before revealing the results.
        yield return new WaitForSecondsRealtime(revealDelay);
        hud.ShowResults(RestartRun);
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
}
