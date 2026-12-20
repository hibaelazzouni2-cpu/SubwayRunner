using UnityEngine;

internal sealed class JetpackCoinTrails
{
    private const int LaneCount = 3;
    private const int Rows = 26;
    private const float CoinSpacing = 2.15f;
    private const float CoinScale = 1.18f;
    private const float LookAhead = (Rows - 3) * CoinSpacing;

    private struct AerialCoin
    {
        internal Coin Pickup;
        internal SphereCollider Trigger;
    }

    private readonly AerialCoin[] coins = new AerialCoin[Rows * LaneCount];
    private readonly CharacterController body;
    private readonly Coin template;
    private readonly RunnerScore score;
    private Transform root;
    private float firstZ;
    private float height;
    private int nextCoin;

    internal JetpackCoinTrails(CharacterController body, Coin template, RunnerScore score)
    {
        this.body = body;
        this.template = template;
        this.score = score;
    }

    internal void Begin(float launchZ, float cruiseY, float forwardSpeed, Vector3 standingCenter)
    {
        if (root == null)
        {
            root = new GameObject("Aerial Coin Trails").transform;
            root.SetParent(body.transform.parent, false);
        }

        firstZ = launchZ + Mathf.Max(10f, forwardSpeed * 1.40f + 1f);
        // The controller is disabled during flight, but its standing capsule still defines
        // the collection area. Anchor the whole trail to the center of that capsule at cruise.
        height = cruiseY + body.transform.TransformVector(standingCenter).y;
        nextCoin = 0;
        root.gameObject.SetActive(true);
        Extend(launchZ);
    }

    internal void Advance(Vector3 previous, Vector3 next)
    {
        Vector3 bodyCenterOffset = body.transform.TransformVector(body.center);
        Vector3 previousCenter = previous + bodyCenterOffset;
        Vector3 movement = next - previous;
        float lengthSquared = movement.sqrMagnitude;
        float runnerRadius = body.radius * Mathf.Abs(body.transform.lossyScale.x);

        foreach (AerialCoin coin in coins)
        {
            if (coin.Pickup == null || !coin.Pickup.isActiveAndEnabled)
            {
                continue;
            }

            Transform coinTransform = coin.Trigger.transform;
            Vector3 center = coinTransform.TransformPoint(coin.Trigger.center);
            float radius = runnerRadius + coin.Trigger.radius * Mathf.Abs(coinTransform.lossyScale.x);
            Vector3 toCoin = center - previousCenter;
            float fraction = lengthSquared > 0f
                ? Mathf.Clamp01(Vector3.Dot(toCoin, movement) / lengthSquared) : 0f;
            // Sweep against the coin's actual trigger so fast frames cannot skip collection.
            if ((toCoin - movement * fraction).sqrMagnitude <= radius * radius)
            {
                coin.Pickup.TryCollect(score);
            }
        }

        Extend(next.z);
    }

    private void Extend(float playerZ)
    {
        while (firstZ + nextCoin * CoinSpacing <= playerZ + LookAhead)
        {
            float z = firstZ + nextCoin * CoinSpacing;
            int firstSlot = nextCoin % Rows * LaneCount;
            for (int lane = 0; lane < LaneCount; lane++)
            {
                float x = (lane - 1) * RunnerController.LaneSpacing;
                Place(firstSlot + lane, new Vector3(x, height, z));
            }
            nextCoin++;
        }
    }

    private void Place(int slot, Vector3 center)
    {
        AerialCoin coin = coins[slot];
        if (coin.Pickup == null)
        {
            coin.Pickup = Object.Instantiate(template, root);
            coin.Pickup.name = "Aerial Coin";
            coin.Pickup.transform.localScale = Vector3.one * CoinScale;
            coin.Trigger = coin.Pickup.GetComponent<SphereCollider>();
            coins[slot] = coin;
        }

        coin.Pickup.gameObject.SetActive(false);
        Transform pickup = coin.Pickup.transform;
        pickup.SetPositionAndRotation(center - pickup.TransformVector(coin.Trigger.center), Quaternion.identity);
        coin.Pickup.ResetForReuse();
    }

    internal void Clear()
    {
        foreach (AerialCoin coin in coins)
        {
            if (coin.Pickup != null)
            {
                coin.Pickup.gameObject.SetActive(false);
            }
        }
        if (root != null)
        {
            root.gameObject.SetActive(false);
        }
    }
}
