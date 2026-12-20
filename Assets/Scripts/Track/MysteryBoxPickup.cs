using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
internal sealed class MysteryBoxPickup : MonoBehaviour
{
    private MysteryBoxRun run;
    private Transform visual;
    private Material material;
    private float age;

    internal static MysteryBoxPickup Create(Transform parent)
    {
        var root = new GameObject("Mystery Box Pickup");
        root.SetActive(false);
        root.transform.SetParent(parent, false);

        var pickup = root.AddComponent<MysteryBoxPickup>();
        var trigger = root.GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.58f;
        var body = root.GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        pickup.material = RewardModels.CreateMaterial();
        pickup.visual = RewardModels.CreateMysteryBox(root.transform, pickup.material, root.layer, out _);
        pickup.visual.localScale = Vector3.one * 0.72f;
        return pickup;
    }

    internal void Place(MysteryBoxRun owner, int lane, float distance)
    {
        gameObject.SetActive(false);
        run = owner;
        age = 0f;
        transform.localPosition = new Vector3((lane - 1) * RunnerController.LaneSpacing, 0.95f, distance);
        visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        gameObject.SetActive(true);
    }

    private void OnEnable()
    {
        if (!run.CanSpawn)
        {
            Hide();
            return;
        }

        run.Collected += Hide;
    }

    private void OnDisable()
    {
        if (run != null)
        {
            run.Collected -= Hide;
        }
    }

    private void OnDestroy()
    {
        Destroy(material);
    }

    private void Update()
    {
        age += Time.deltaTime;
        visual.localPosition = Vector3.up * (0.16f * Mathf.Sin(age * 3.8f));
        visual.localRotation = Quaternion.Euler(0f, Mathf.Sin(age * 2f) * 35f, 0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isActiveAndEnabled && other.TryGetComponent(out RunnerScore score) && score.MysteryBox == run)
        {
            score.TryCollectMysteryBox();
        }
    }

    private void Hide()
    {
        gameObject.SetActive(false);
    }
}
