using UnityEngine;

public sealed class WagonCargoRocks : MonoBehaviour
{
    [Tooltip("Zero varies the layout per wagon.")]
    public int seed;
    [SerializeField] float length, rise;

    void Start() => Scatter(length, rise);

    internal void Scatter(float run, float height)
    {
        length = run;
        rise = height;
        // Separate longitudinal slots prevent overlapping rocks.
        var rng = new System.Random(seed == 0 ? GetEntityId().GetHashCode() : seed);
        float Next() => (float)rng.NextDouble();
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform chunk = transform.GetChild(i);
            float t = .43f + (i + .2f + .6f * Next()) * .105f;
            float x = (Next() - .5f) * 1.08f;
            chunk.localPosition = new(x, height * t, run * t);
            chunk.localRotation = Quaternion.Euler(35 * Next(), 180 * Next(), 30 * Next());
            chunk.localScale = new Vector3(.25f, .21f, .22f) * (.85f + .35f * Next());
        }
    }
}
