using UnityEngine;

internal static class HoverboardInventory
{
    private const string Preference = "SubwayRunner.Hoverboards";

    private static int Count => Mathf.Max(0, PlayerPrefs.GetInt(Preference, 0));

    internal static void Award()
    {
        int count = Count;
        if (count < int.MaxValue)
        {
            Save(count + 1);
        }
    }

    internal static bool TryUse()
    {
        int count = Count;
        if (count == 0)
        {
            return false;
        }

        Save(count - 1);
        return true;
    }

    private static void Save(int count)
    {
        PlayerPrefs.SetInt(Preference, count);
        PlayerPrefs.Save();
    }
}
