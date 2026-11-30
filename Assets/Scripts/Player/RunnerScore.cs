using UnityEngine;

[DisallowMultipleComponent]
public sealed class RunnerScore : MonoBehaviour
{
    private const string BestScoreKey = "SubwayRunner.BestScore";

    [SerializeField] private RunnerController runner;

    private float startZ;
    private float furthestDistance;
    private float multiplier = 1f;
    private PowerUpManager powerUps;
    private double points;
    private bool finished;

    public int DistanceMetres => Mathf.FloorToInt(furthestDistance);
    public int Coins { get; private set; }
    public int Score => (int)System.Math.Floor(points);
    public int BestScore { get; private set; }

    private float CurrentMultiplier => powerUps != null && powerUps.SecondsRemaining<ScoreMultiplierPowerUp>() > 0f
        ? ScoreMultiplierPowerUp.Multiplier : multiplier;

    private void Awake()
    {
        if (runner == null)
        {
            Debug.LogError("Assign the RunnerController to RunnerScore.", this);
            enabled = false;
            return;
        }

        startZ = runner.transform.position.z;
        powerUps = GetComponent<PowerUpManager>();
        BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
    }

    private void OnEnable()
    {
        runner.PlayerDied += FinishRun;
    }

    private void OnDisable()
    {
        if (runner != null)
        {
            runner.PlayerDied -= FinishRun;
        }
    }

    private void LateUpdate()
    {
        RecordPendingDistance();
    }

    public bool TryAddCoins(int amount)
    {
        if (amount <= 0 || finished || !isActiveAndEnabled || runner.IsDead)
        {
            return false;
        }

        Coins += amount;
        points += (double)amount * CurrentMultiplier;
        UpdateBest();
        return true;
    }

    public void SetScoreMultiplier(float value)
    {
        if (finished)
        {
            return;
        }

        RecordDistance();
        multiplier = Mathf.Max(1f, value);
    }

    internal void RecordPendingDistance()
    {
        if (!finished)
        {
            RecordDistance();
        }
    }

    private void RecordDistance()
    {
        float distance = Mathf.Max(furthestDistance, runner.transform.position.z - startZ);
        points += ((double)distance - furthestDistance) * CurrentMultiplier;
        furthestDistance = distance;
        UpdateBest();
    }

    private void UpdateBest()
    {
        BestScore = Mathf.Max(BestScore, Score);
    }

    private void FinishRun()
    {
        RecordDistance();
        finished = true;
        SaveBest();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveBest();
        }
    }

    private void OnApplicationQuit()
    {
        SaveBest();
    }

    private void SaveBest()
    {
        if (BestScore > PlayerPrefs.GetInt(BestScoreKey, 0))
        {
            PlayerPrefs.SetInt(BestScoreKey, BestScore);
            PlayerPrefs.Save();
        }
    }
}
