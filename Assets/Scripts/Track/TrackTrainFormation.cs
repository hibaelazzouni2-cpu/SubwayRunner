using UnityEngine;

internal sealed class TrackTrainFormation
{
    internal const float RampLength = 6.8f;
    private const int MaxCoaches = 3;
    private const float CoinSpacing = 1.45f;
    private static readonly string[] Labels = { "Red", "Blue", "Yellow", "Green" };
    private static readonly Color[] Paint =
    {
        new(.72f, .16f, .18f), new(.18f, .43f, .80f),
        new(.88f, .64f, .17f), new(.16f, .58f, .38f)
    };

    private readonly Transform root;
    private readonly MeshRenderer[] coaches = new MeshRenderer[MaxCoaches];
    private readonly Coin[] coins = new Coin[13];
    private readonly BoxCollider body;
    private readonly BoxCollider roof;
    private readonly GameObject ramp;
    private readonly float roofHeight;

    internal TrackTrainFormation(Transform parent, GameObject template, Coin coinTemplate, int decal)
    {
        root = new GameObject("Additional train formation").transform;
        root.SetParent(parent, false);
        root.gameObject.SetActive(false);

        Bounds authored = RailwayTrain.BoundsIn(RailwayTrain.FindBody(template), template.transform.parent);
        roofHeight = authored.max.y;
        float stretch = RailwayTrain.CoachLength / authored.size.z;
        for (int car = 0; car < MaxCoaches; car++)
        {
            var shell = new GameObject("Coach " + (car + 1)).transform;
            shell.SetParent(root, false);
            shell.localPosition = Vector3.forward * (car + .5f) * RailwayTrain.CoachLength;
            var scale = new GameObject("Coach mesh scale").transform;
            scale.SetParent(shell, false);
            scale.localScale = new Vector3(1f, 1f, stretch);
            GameObject model = Object.Instantiate(template, scale, false);
            model.SetActive(true);
            Bounds modelBounds = RailwayTrain.BoundsIn(RailwayTrain.FindBody(model), scale);
            model.transform.localPosition -= new Vector3(modelBounds.center.x, 0f, modelBounds.center.z);
            RailwayTrain.DisableColliders(model);
            coaches[car] = model.GetComponent<MeshRenderer>();
            if ((decal + car) % 3 != 2)
            {
                Bounds decalBounds = new(new Vector3(0f, authored.center.y, 0f),
                    new Vector3(authored.size.x, authored.size.y, RailwayTrain.CoachLength));
                RailwayStreetArt.DecorateTrain(shell, decalBounds, decal + car);
            }
        }

        Bounds carriage = CarriageBounds(1);
        RailwayTrain.AddSurfaces(root, carriage);
        body = root.Find("Solid train body").GetComponent<BoxCollider>();
        roof = root.Find("Walkable train roof").GetComponent<BoxCollider>();
        RailwayTrain.AddRamp(root, 0f, -RampLength, .06f, roofHeight);
        ramp = root.Find("Walkable train ramp").gameObject;

        if (coinTemplate != null)
        {
            for (int i = 0; i < coins.Length; i++)
            {
                Coin coin = Object.Instantiate(coinTemplate, root, false);
                coin.transform.localPosition = new Vector3(0f, roofHeight + .79f, .85f + i * CoinSpacing);
                coins[i] = coin;
            }
        }
    }

    internal void Set(int lane, float start, int count, bool useRamp, int colorIndex)
    {
        root.localPosition = new Vector3((lane - 1) * RunnerController.LaneSpacing,
            0f, start + (useRamp ? RampLength : 0f));
        root.name = $"{Labels[colorIndex]} train ({count} coach{(count == 1 ? "" : "es")})";
        float length = count * RailwayTrain.CoachLength;
        Vector3 bodySize = body.size;
        bodySize.z = length;
        body.size = bodySize;
        Vector3 bodyCenter = body.center;
        bodyCenter.z = length * .5f;
        body.center = bodyCenter;
        Vector3 roofSize = roof.size;
        roofSize.z = length;
        roof.size = roofSize;
        Vector3 roofCenter = roof.center;
        roofCenter.z = length * .5f;
        roof.center = roofCenter;

        for (int i = 0; i < coaches.Length; i++)
        {
            coaches[i].transform.parent.parent.gameObject.SetActive(i < count);
            if (i < count)
            {
                RailwayTrain.ApplyPaint(coaches[i], Paint[(colorIndex + (i == 2 ? 1 : 0)) % Paint.Length]);
            }
        }
        ramp.SetActive(useRamp);
        foreach (Coin coin in coins)
        {
            if (coin == null)
            {
                continue;
            }
            if (coin.transform.localPosition.z < length - .5f)
            {
                coin.ResetForReuse();
            }
            else
            {
                coin.gameObject.SetActive(false);
            }
        }

        root.gameObject.SetActive(true);
    }

    internal void Hide() => root.gameObject.SetActive(false);

    private Bounds CarriageBounds(int count)
    {
        float length = count * RailwayTrain.CoachLength;
        return new Bounds(new Vector3(0f, roofHeight * .5f, length * .5f),
            new Vector3(RailwayTrain.BodyHalfWidth * 2f, roofHeight, length));
    }
}
