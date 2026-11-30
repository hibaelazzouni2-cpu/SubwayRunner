using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public sealed class PowerUpPickup : MonoBehaviour
{
    [SerializeField] private PowerUp effect;
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 110f;

    private bool collected;

    private void Update()
    {
        visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!collected && isActiveAndEnabled &&
            other.TryGetComponent(out PowerUpManager manager) && manager.TryActivate(effect))
        {
            collected = true;
            gameObject.SetActive(false);
        }
    }

    internal void ResetForReuse()
    {
        collected = false;
        visual.localRotation = Quaternion.identity;
        gameObject.SetActive(true);
    }
}
