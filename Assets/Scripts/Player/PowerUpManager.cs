using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RunnerController), typeof(RunnerScore))]
public sealed class PowerUpManager : MonoBehaviour
{
    private sealed class ActivePowerUp
    {
        public IPowerUp Effect;
        public double ExpiresAt;
        public Coroutine Timer;
    }

    private readonly Dictionary<Type, ActivePowerUp> active = new Dictionary<Type, ActivePowerUp>();
    private RunnerController runner;
    private RunnerScore score;

    private void Awake()
    {
        runner = GetComponent<RunnerController>();
        score = GetComponent<RunnerScore>();
    }

    private void OnEnable()
    {
        runner.PlayerDied += ResetPowerUps;
    }

    private void OnDisable()
    {
        runner.PlayerDied -= ResetPowerUps;
        ResetPowerUps();
    }

    public bool TryActivate(IPowerUp effect)
    {
        if (!isActiveAndEnabled || !runner.CanPlay || effect == null || effect.Duration <= 0f)
        {
            return false;
        }

        Type type = effect.GetType();
        if (active.TryGetValue(type, out ActivePowerUp state))
        {
            StopCoroutine(state.Timer);
            if (Time.timeAsDouble >= state.ExpiresAt)
            {
                active.Remove(type);
                state.Effect.Deactivate(runner, score);
                state = null;
            }
        }

        if (state == null)
        {
            state = new ActivePowerUp { Effect = effect };
            active.Add(type, state);
            effect.Activate(runner, score);
        }
        state.ExpiresAt = Time.timeAsDouble + state.Effect.Duration;
        state.Timer = StartCoroutine(RunEffect(type, state));
        if (effect is not JetpackPowerUp)
        {
            RunnerAudio.Play(RunnerAudio.Cue.PowerUp);
        }
        return true;
    }

    public float SecondsRemaining<T>() where T : IPowerUp
    {
        return active.TryGetValue(typeof(T), out ActivePowerUp state)
            ? Mathf.Max(0f, (float)(state.ExpiresAt - Time.timeAsDouble))
            : 0f;
    }

    private IEnumerator RunEffect(Type type, ActivePowerUp state)
    {
        while (true)
        {
            yield return null;
            if (Time.timeAsDouble >= state.ExpiresAt)
            {
                break;
            }

            state.Effect.Tick(runner, score, Time.deltaTime);
        }

        active.Remove(type);
        state.Effect.Deactivate(runner, score);
    }

    private void ResetPowerUps()
    {
        foreach (ActivePowerUp state in active.Values)
        {
            StopCoroutine(state.Timer);
            state.Effect.Deactivate(runner, score);
        }

        active.Clear();
    }
}
