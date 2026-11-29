using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public sealed class Coin : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 180f;

    private bool collected;

    private void Update()
    {
        visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out RunnerScore score))
        {
            TryCollect(score);
        }
    }

    public bool TryCollect(RunnerScore score)
    {
        if (collected || !isActiveAndEnabled || score == null || !score.TryAddCoins(1))
        {
            return false;
        }

        collected = true;
        gameObject.SetActive(false);
        return true;
    }

    internal void ResetForReuse()
    {
        collected = false;
        visual.localRotation = Quaternion.identity;
        gameObject.SetActive(true);
    }
}