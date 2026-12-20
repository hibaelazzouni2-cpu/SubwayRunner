using UnityEngine;

[DisallowMultipleComponent]
public sealed class TrainMover : MonoBehaviour
{
    [Min(0f)] public float speed = 8f;

    private void Update()
    {
        // World space keeps the wagon on the railway axis even under a parent.
        transform.position += Vector3.back * (speed * Time.deltaTime);
    }
}
