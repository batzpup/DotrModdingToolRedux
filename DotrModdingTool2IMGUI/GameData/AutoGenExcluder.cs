namespace DotrModdingTool2IMGUI;

/// <summary>
/// Cards whose text is kept as written when using Generate All Card Text.
/// The game has nowhere to store this, so it lives in a file next to the ISO:
/// one character per card, '1' excluded and '0' not. The randomiser ignores it.
/// </summary>
public static class AutoGenExcluder
{
    static readonly bool[] excluded = new bool[Card.TotalCardCount];
    static string? filePath;

    public static void Load(string isoPath)
    {
        Array.Clear(excluded);
        filePath = isoPath + ".autogenexclude";
        if (!File.Exists(filePath))
        {
            return;
        }
        string flags = File.ReadAllText(filePath);
        for (int i = 0; i < excluded.Length && i < flags.Length; i++)
        {
            excluded[i] = flags[i] == '1';
        }
    }

    public static bool IsExcluded(int cardIndex) => cardIndex >= 0 && cardIndex < excluded.Length && excluded[cardIndex];

    public static void SetExcluded(int cardIndex, bool value)
    {
        if (cardIndex < 0 || cardIndex >= excluded.Length || excluded[cardIndex] == value)
        {
            return;
        }
        excluded[cardIndex] = value;
        if (filePath != null)
        {
            File.WriteAllText(filePath, new string(excluded.Select(l => l ? '1' : '0').ToArray()));
        }
    }
}
