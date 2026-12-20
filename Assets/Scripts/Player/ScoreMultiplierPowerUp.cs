using UnityEngine;

[CreateAssetMenu(menuName = "Subway Runner/Power Ups/Score Multiplier")]
public sealed class ScoreMultiplierPowerUp : PowerUp
{
    public const float DurationSeconds = 10f;
    internal const float Multiplier = 2f;

    public override float Duration => DurationSeconds;

    public override void Activate(RunnerController runner, RunnerScore score)
    {
        score.SetBonusMultiplier(Multiplier);
    }

    public override void Deactivate(RunnerController runner, RunnerScore score)
    {
        score.SetBonusMultiplier(1f);
    }
}
