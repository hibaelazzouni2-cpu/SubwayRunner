using UnityEngine;

public interface IPowerUp
{
    float Duration { get; }
    void Activate(RunnerController runner, RunnerScore score);
    void Tick(RunnerController runner, RunnerScore score, float deltaTime);
    void Deactivate(RunnerController runner, RunnerScore score);
}
