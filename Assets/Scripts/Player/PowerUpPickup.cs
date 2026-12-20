using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public sealed class PowerUpPickup : MonoBehaviour
{
    [SerializeField] private PowerUp effect;
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 110f;
    [SerializeField, Min(0f)] private float floatAmplitude = 0.15f;
    [SerializeField, Min(0f)] private float floatFrequency = 1.4f;

    private IPowerUp runtimeEffect;
    private bool collected;
    private Vector3 visualRestPosition;
    private float floatPhase;

    internal static PowerUpPickup CreateJetpack(Transform parent)
    {
        var pickupObject = new GameObject("Jetpack pickup");
        pickupObject.SetActive(false);
        pickupObject.transform.SetParent(parent, false);

        var pickup = pickupObject.AddComponent<PowerUpPickup>();
        pickup.visual = JetpackPowerUp.BuildModel(pickupObject.transform, false);
        pickup.visual.localScale = Vector3.one * 1.35f;
        pickup.runtimeEffect = JetpackPowerUp.Instance;

        var trigger = pickupObject.GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = .62f;
        var body = pickupObject.GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        return pickup;
    }

    private void Awake()
    {
        visualRestPosition = visual.localPosition;
    }

    private void Update()
    {
        visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        floatPhase = Mathf.Repeat(floatPhase + floatFrequency * Time.deltaTime, 1f);
        visual.localPosition = visualRestPosition +
            Vector3.up * (floatAmplitude * Mathf.Sin(floatPhase * 2f * Mathf.PI));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!collected && isActiveAndEnabled &&
            other.TryGetComponent(out PowerUpManager manager) && manager.TryActivate(runtimeEffect ?? effect))
        {
            collected = true;
            gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        floatPhase = 0f;
        visual.localPosition = visualRestPosition;
        visual.localRotation = Quaternion.identity;
    }

    internal void ResetForReuse()
    {
        collected = false;
        gameObject.SetActive(true);
    }
}
