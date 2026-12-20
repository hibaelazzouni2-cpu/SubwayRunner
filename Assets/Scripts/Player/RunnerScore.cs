using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RunnerScore : MonoBehaviour
{
    private const string BestScoreKey = "SubwayRunner.BestScore";

    [SerializeField] private RunnerController runner;

    private const string KeyTotalPreference = "SubwayRunner.Keys";
    private readonly HashSet<int> collectedKeyChunks = new();
    public int Keys { get; private set; }

    private float startZ;
    private float furthestDistance;
    private float multiplier = 1f;
    private float bonusMultiplier = 1f;
    private double points;
    private bool finished;
    private int bestAtRunStart;

    public int DistanceMetres => Mathf.FloorToInt(furthestDistance);
    public int Coins { get; private set; }
    public int Score => (int)System.Math.Floor(points);
    public int BestScore { get; private set; }
    public bool HasNewHighScore { get; private set; }
    internal RunnerController Runner => runner;
    internal MysteryBoxRun MysteryBox { get; } = new MysteryBoxRun();

    private float CurrentMultiplier => multiplier * bonusMultiplier;

    private void Awake()
    {
        if (runner == null)
        {
            Debug.LogError("Assign the RunnerController to RunnerScore.", this);
            enabled = false;
            return;
        }

        startZ = runner.transform.position.z;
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
        if (amount <= 0 || finished || !isActiveAndEnabled || !runner.CanPlay)
        {
            return false;
        }

        Coins += amount;
        RunnerAudio.Play(RunnerAudio.Cue.Coin);
        points += (double)amount * CurrentMultiplier;
        UpdateBest();
        return true;
    }

    internal bool TryCollectMysteryBox() => !finished && runner.CanPlay && MysteryBox.TryCollect();

    internal bool TryCollectKey(int chunkIndex)
    {
        if (finished || !isActiveAndEnabled || !runner.CanPlay || !collectedKeyChunks.Add(chunkIndex))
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

        RecordPendingDistance();
        multiplier = Mathf.Max(1f, value);
    }

    internal bool TryAddWordHuntBonus(int amount)
    {
        if (finished || !isActiveAndEnabled || !runner.CanPlay)
        {
            return false;
        }

        points += amount;
        UpdateBest();
        return true;
    }

    internal void SetBonusMultiplier(float value)
    {
        RecordPendingDistance();
        bonusMultiplier = value;
    }

    private void RecordPendingDistance()
    {
        if (!finished && runner.HasStarted)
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
