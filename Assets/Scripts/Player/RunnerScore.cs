using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RunnerScore : MonoBehaviour
{
    private const string BestScoreKey = "SubwayRunner.BestScore";

    [SerializeField] private RunnerController runner;

    private const string KeyTotalPreference = "SubwayRunner.Keys";

    private readonly HashSet<int> collectedKeyChunks = new();
    private float startZ;
    private float furthestDistance;
    private float multiplier = 1f;
    private PowerUpManager powerUps;
    private double points;
    private bool finished;
    private int bestAtRunStart;

    public int DistanceMetres => Mathf.FloorToInt(furthestDistance);
    public int Coins { get; private set; }
    public int Keys { get; private set; }
    internal MysteryBoxRun MysteryBox { get; } = new MysteryBoxRun();
    public int Score => (int)System.Math.Floor(points);
    public int BestScore { get; private set; }
    public bool HasNewHighScore { get; private set; }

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
        bestAtRunStart = PlayerPrefs.GetInt(BestScoreKey, 0);
        BestScore = bestAtRunStart;
        Keys = Mathf.Max(0, PlayerPrefs.GetInt(KeyTotalPreference, 0));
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
        if (amount <= 0 || finished || !isActiveAndEnabled || runner.IsDead || runner.IsWaitingForPlay)
        {
            return false;
        }

        Coins += amount;
        points += (double)amount * CurrentMultiplier;
        UpdateBest();
        return true;
    }

    internal bool TryCollectMysteryBox() => !finished && !runner.IsDead && !runner.IsWaitingForPlay && MysteryBox.TryCollect();

    internal bool TryCollectKey(int chunkIndex)
    {
        if (finished || !isActiveAndEnabled || runner.IsDead || runner.IsWaitingForPlay || !collectedKeyChunks.Add(chunkIndex))
        {
            return false;
        }

        if (Keys < int.MaxValue)
        {
            Keys++;
            PlayerPrefs.SetInt(KeyTotalPreference, Keys);
            PlayerPrefs.Save();
        }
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
        if (!finished && !runner.IsWaitingForPlay)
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
        if (finished)
        {
            return;
        }

        RecordDistance();
        finished = true;
        MysteryBox.Finish();
        HasNewHighScore = Score > bestAtRunStart;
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
