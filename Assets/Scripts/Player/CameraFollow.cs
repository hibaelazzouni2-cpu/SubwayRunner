using UnityEngine;

[DisallowMultipleComponent]
public sealed class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 3.2f, -6f);
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 0.6f, 4f);
    [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;

    private Vector3 followVelocity;

    private void Awake()
    {
        if (target == null)
        {
            Debug.LogError("Assign the player as the camera target in the Inspector.", this);
            enabled = false;
            return;
        }

        transform.position = target.position + offset;
        AimAtTrack();
    }

    private void LateUpdate()
    {
        transform.position = Vector3.SmoothDamp(
            transform.position, target.position + offset, ref followVelocity,
            smoothTime, Mathf.Infinity, Time.deltaTime);
        AimAtTrack();
    }

    private void AimAtTrack()
    {
        transform.LookAt(target.position + lookOffset, Vector3.up);
    }
}