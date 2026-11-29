using System;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public sealed class DifficultyCurve
{
    internal const float StartSpeed = 8f;
    internal const float MaximumSpeed = 20f;
    private const float MaximumDifficultyDistance = 480f;

    [SerializeField] private AnimationCurve speedCurve = new AnimationCurve(
        new Keyframe(0f, StartSpeed), new Keyframe(180f, 12f),
        new Keyframe(MaximumDifficultyDistance, MaximumSpeed));

    [SerializeField, FormerlySerializedAs("obstacleDensity")]
    private AnimationCurve obstacleDensityCurve = new AnimationCurve(
        new Keyframe(0f, 0.45f), new Keyframe(180f, 0.65f),
        new Keyframe(MaximumDifficultyDistance, 0.9f));

    public float Speed(float distance)
    {
        return Mathf.Clamp(speedCurve.Evaluate(ClampDistance(distance)), StartSpeed, MaximumSpeed);
    }

    public float ObstacleDensity(float distance)
    {
        return Mathf.Clamp01(obstacleDensityCurve.Evaluate(ClampDistance(distance)));
    }

    private static float ClampDistance(float distance)
    {
        return Mathf.Clamp(distance, 0f, MaximumDifficultyDistance);
    }
}