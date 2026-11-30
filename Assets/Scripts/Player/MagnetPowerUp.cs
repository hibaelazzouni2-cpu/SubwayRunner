using UnityEngine;

[CreateAssetMenu(menuName = "Subway Runner/Power Ups/Magnet")]
public sealed class MagnetPowerUp : PowerUp
{
    public const float DurationSeconds = 10f;
    private const float Radius = 5f;
    private const float PullSpeed = 29f;
    private const float CollectDistance = 0.22f;

    public override float Duration => DurationSeconds;

    public override void Tick(RunnerController runner, RunnerScore score, float deltaTime)
    {
        Vector3 target = runner.CollectionCenter;

        // Collection removes the current coin from the active list.
        for (int i = Coin.ActiveCoins.Count - 1; i >= 0; i--)
        {
            Coin coin = Coin.ActiveCoins[i];
            Vector3 position = coin.transform.position;
            if ((position - target).sqrMagnitude > Radius * Radius)
            {
                continue;
            }

            position = Vector3.MoveTowards(position, target, PullSpeed * deltaTime);
            coin.MoveForMagnet(position);
            if ((position - target).sqrMagnitude <= CollectDistance * CollectDistance)
            {
                coin.TryCollect(score);
            }
        }
    }

    public override void Deactivate(RunnerController runner, RunnerScore score)
    {
        foreach (Coin coin in Coin.ActiveCoins)
        {
            coin.RestoreMagnetPosition();
        }
    }
}
