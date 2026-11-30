using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public sealed class Coin : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 180f;

    private static readonly List<Coin> activeCoins = new List<Coin>();
    internal static IReadOnlyList<Coin> ActiveCoins => activeCoins;

    private bool collected;
    private bool pulled;
    private Vector3 positionBeforePull;

    private void OnEnable()
    {
        activeCoins.Add(this);
    }

    private void OnDisable()
    {
        activeCoins.Remove(this);
        RestoreMagnetPosition();
    }

    internal void MoveForMagnet(Vector3 position)
    {
        if (!pulled)
        {
            positionBeforePull = transform.localPosition;
            pulled = true;
        }

        transform.position = position;
    }

    internal void RestoreMagnetPosition()
    {
        if (pulled)
        {
            transform.localPosition = positionBeforePull;
            pulled = false;
        }
    }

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
