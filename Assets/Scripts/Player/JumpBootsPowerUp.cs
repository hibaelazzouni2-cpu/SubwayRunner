using UnityEngine;

[CreateAssetMenu(menuName = "Subway Runner/Power Ups/Jump Boots")]
public sealed class JumpBootsPowerUp : PowerUp
{
    public const float DurationSeconds = 10f;
    public const float HeightMultiplier = 2f;

    public override float Duration => DurationSeconds;
}
