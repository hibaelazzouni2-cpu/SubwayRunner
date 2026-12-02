using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public sealed class KeyPickup : MonoBehaviour
{
    [SerializeField] private Transform visual;

    private int chunkIndex;
    private float age;

    internal void Place(int index, int lane)
    {
        chunkIndex = index;
        age = 0f;
        visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localPosition = new Vector3((lane - 1) * 2f, 0.9f, 24f);
        gameObject.SetActive(true);
    }

    private void Update()
    {
        age += Time.deltaTime;
        visual.localPosition = Vector3.up * (0.14f * Mathf.Sin(age * 4f));
        visual.localRotation = Quaternion.Euler(0f, age * 90f, 0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isActiveAndEnabled && other.TryGetComponent(out RunnerScore score) &&
            score.TryCollectKey(chunkIndex))
        {
            gameObject.SetActive(false);
        }
    }
}
