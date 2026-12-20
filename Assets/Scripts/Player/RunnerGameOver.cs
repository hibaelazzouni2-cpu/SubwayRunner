using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class RunnerGameOver : MonoBehaviour
{
    [SerializeField] private RunnerController runner;
    [SerializeField] private RunnerHud hud;
    private const float FallTimeout = 8f;

    private Coroutine reveal;
    private bool resultsShown;
    private bool restartRequested;
    private InspectorChase inspectorChase;

    private void Awake()
    {
        if (runner == null || hud == null)
        {
            Debug.LogError("Assign RunnerController and RunnerHud to the results screen.", this);
            enabled = false;
            return;
        }

        inspectorChase = GetComponent<InspectorChase>();
        if (inspectorChase != null)
        {
            inspectorChase.Initialize(runner);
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

        if (reveal != null)
        {
            StopCoroutine(reveal);
            reveal = null;
        }
    }

    private void ScheduleResults()
    {
        if (!resultsShown && reveal == null)
        {
            if (inspectorChase != null)
            {
                inspectorChase.BeginCapture();
            }
            reveal = StartCoroutine(RevealResults());
        }
    }

    private IEnumerator RevealResults()
    {
        // Always wait a frame so the death trigger can be evaluated by the Animator.
        float timeout = Time.unscaledTime + FallTimeout;
        do
        {
            yield return null;
            if (!runner.HasFinishedFall)
            {
                runner.SettleAfterCrash();
            }
        }
        while ((!runner.HasFinishedFall && Time.unscaledTime < timeout) ||
               (inspectorChase != null && inspectorChase.IsCapturing));

        reveal = null;
        resultsShown = true;
        hud.ShowResults(() => ReloadRun(true), () => ReloadRun(false));
    }

    private void ReloadRun(bool startImmediately)
    {
        if (!resultsShown || restartRequested)
        {
            return;
        }

        restartRequested = true;
        int buildIndex = gameObject.scene.buildIndex;
        if (startImmediately)
        {
            RunnerController.StartOnReload(buildIndex);
        }
        SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
    }
}
