using UnityEngine;

// A single Resources reference includes all train finishes in player builds.
public sealed class WagonPalette : ScriptableObject
{
    public Material[] finishes;
}
