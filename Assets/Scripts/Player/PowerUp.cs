using UnityEngine;

public abstract class PowerUp : ScriptableObject, IPowerUp
{
    public abstract float Duration { get; }
    public virtual void Activate(RunnerController runner, RunnerScore score) { }
    public virtual void Tick(RunnerController runner, RunnerScore score, float deltaTime) { }
    public virtual void Deactivate(RunnerController runner, RunnerScore score) { }
}
