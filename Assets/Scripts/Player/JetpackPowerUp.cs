using UnityEngine;

internal sealed class JetpackPowerUp : IPowerUp
{
    internal static readonly JetpackPowerUp Instance = new JetpackPowerUp();

    private static Material exhaustMaterial;

    public float Duration => 9f;

    public void Activate(RunnerController runner, RunnerScore score) => runner.StartJetpack();
    public void Tick(RunnerController runner, RunnerScore score, float deltaTime) { }
    public void Deactivate(RunnerController runner, RunnerScore score) => runner.EndJetpack();

    internal static Transform BuildModel(Transform parent, bool worn)
    {
        var model = new GameObject("Twin-engine jetpack").transform;
        model.SetParent(parent, false);
        Color shell = new Color(.92f, .35f, .07f);
        Color metal = new Color(.16f, .22f, .27f);
        Color trim = new Color(.92f, .79f, .43f);
        AddPart(model, PrimitiveType.Cube, Vector3.zero, new Vector3(.29f, .43f, .19f), metal);
        AddPart(model, PrimitiveType.Cube, new Vector3(0f, .09f, -.11f),
            new Vector3(.22f, .12f, .07f), trim);

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 engine = new Vector3(side * .18f, 0f, -.04f);
            AddPart(model, PrimitiveType.Capsule, engine + Vector3.up * .035f,
                new Vector3(.18f, .28f, .21f), shell);
            AddPart(model, PrimitiveType.Cylinder, engine - Vector3.up * .17f,
                new Vector3(.15f, .05f, .17f), metal);
            AddPart(model, PrimitiveType.Cylinder, engine - Vector3.up * .22f,
                new Vector3(.18f, .035f, .19f), trim);
            if (worn)
            {
                AddExhaust(model, engine - Vector3.up * .25f);
            }
        }
        return model;
    }

    private static void AddExhaust(Transform parent, Vector3 nozzle)
    {
        var emitter = new GameObject("Jetpack Exhaust");
        emitter.SetActive(false);
        emitter.transform.SetParent(parent, false);
        emitter.transform.SetLocalPositionAndRotation(nozzle, Quaternion.Euler(90f, 0f, 0f));
        var particles = emitter.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.18f, .32f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.1f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(.075f, .16f);
        main.maxParticles = 80;

        var emission = particles.emission;
        emission.rateOverTime = 90f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = .055f;
        var colors = particles.colorOverLifetime;
        colors.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[]
        {
            new GradientColorKey(new Color(.55f, .95f, 1f), 0f),
            new GradientColorKey(new Color(1f, .76f, .16f), .30f),
            new GradientColorKey(new Color(1f, .20f, .45f), .72f),
            new GradientColorKey(new Color(.72f, .26f, 1f), 1f)
        }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.8f, .44f),
            new GradientAlphaKey(0f, 1f) });
        colors.color = gradient;

        var particleRenderer = emitter.GetComponent<ParticleSystemRenderer>();
        if (exhaustMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                exhaustMaterial = new Material(shader)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    mainTexture = CreateExhaustTexture()
                };
            }
        }
        if (exhaustMaterial != null)
        {
            particleRenderer.sharedMaterial = exhaustMaterial;
        }
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        emitter.SetActive(true);
        particles.Play();
    }

    private static Texture2D CreateExhaustTexture()
    {
        const int size = 16;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Jetpack Exhaust",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 fromCenter = new Vector2(x + .5f, y + .5f) / (size * .5f) - Vector2.one;
                float opacity = Mathf.SmoothStep(1f, 0f, fromCenter.magnitude);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, opacity));
            }
        }
        texture.Apply(false, true);
        return texture;
    }

    private static void AddPart(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        Collider collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color);
        properties.SetColor("_Color", color);
        part.GetComponent<Renderer>().SetPropertyBlock(properties);
    }
}
