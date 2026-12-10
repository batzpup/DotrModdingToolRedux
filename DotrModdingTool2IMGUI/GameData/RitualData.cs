namespace DotrModdingTool2IMGUI;

public class RitualData
{
    public const int RitualCardStartIndex = 830;
    public const int RitualCount = 24;
    public const int SacrificeCount = 3;
    public const int NoneSacrifice = 0x3E;

    public static int[][] Sacrifices = new int[RitualCount][];

    public static readonly byte[] TableLookupCode = new byte[80] { 0x25, 0x00, 0x03, 0x3C, 0xE0, 0x4C, 0x63, 0x24, 0x18, 0x00, 0x06, 0x24, 0x00, 0x00, 0x68, 0x8C, 0x08, 0x00, 0x05, 0x11, 0xFF, 0xFF, 0xC6, 0x24, 0xFC, 0xFF, 0xC0, 0x14, 0x10, 0x00, 0x63, 0x24, 0xFF, 0xFF, 0x08, 0x24, 0x00, 0x00, 0x88, 0xAC, 0x04, 0x00, 0x88, 0xAC, 0x08, 0x00, 0xE0, 0x03, 0x08, 0x00, 0x88, 0xAC, 0x04, 0x00, 0x68, 0x8C, 0x08, 0x00, 0x69, 0x8C, 0x0C, 0x00, 0x6A, 0x8C, 0x00, 0x00, 0x88, 0xAC, 0x04, 0x00, 0x89, 0xAC, 0x08, 0x00, 0xE0, 0x03, 0x08, 0x00, 0x8A, 0xAC };

    public static readonly Dictionary<SearchMode, string> SacrificeSearchModes = new() {
        { SearchMode.CardNumberMatchesExtraData, "Specific Card" },
        { SearchMode.Monsters, "Any Monster" },
        { SearchMode.LowestAttackMonster, "Weakest Monster (once per ritual)" },
        { SearchMode.HighestAttackMonster, "Strongest Monster (once per ritual)" },
        { SearchMode.Dragon, "Dragon" },
        { SearchMode.Spellcaster, "Spellcaster" },
        { SearchMode.Zombie, "Zombie" },
        { SearchMode.Warrior, "Warrior" },
        { SearchMode.BeastWarrior, "Beast-Warrior" },
        { SearchMode.Beast, "Beast" },
        { SearchMode.WingedBeast, "Winged-Beast" },
        { SearchMode.Fiend, "Fiend" },
        { SearchMode.Fairy, "Fairy" },
        { SearchMode.Insect, "Insect" },
        { SearchMode.Dinosaur, "Dinosaur" },
        { SearchMode.Reptile, "Reptile" },
        { SearchMode.Fish, "Fish" },
        { SearchMode.SeaSerpent, "Sea Serpent" },
        { SearchMode.Machine, "Machine" },
        { SearchMode.Thunder, "Thunder" },
        { SearchMode.Aqua, "Aqua" },
        { SearchMode.Pyro, "Pyro" },
        { SearchMode.Rock, "Rock" },
        { SearchMode.Plant, "Plant" },
        { SearchMode.Immortal, "Immortal" },
        { SearchMode.LightAttributeMonsters, "Light Monster" },
        { SearchMode.DarkAttributeMonsters, "Dark Monster" },
        { SearchMode.FireAttributeMonsters, "Fire Monster" },
        { SearchMode.EarthAttributeMonsters, "Earth Monster" },
        { SearchMode.WaterAttributeMonsters, "Water Monster" },
        { SearchMode.WindAttributeMonsters, "Wind Monster" },
        { SearchMode.MonstersWithAttackGreaterOrEqual, "Monster with AP >= Value" },
        { SearchMode.MonstersWithAttackLessOrEqual, "Monster with AP <= Value" },
        { SearchMode.DragonsWithAttackLessOrEqual, "Dragon with AP <= Value" },
        { SearchMode.MonstersWithDefenseGreaterOrEqual, "Monster with DP >= Value" },
        { SearchMode.MonstersWithDefenseLessOrEqual, "Monster with DP <= Value" },
    };

    static readonly uint[] VanillaResults = { 189, 13, 145, 143, 337, 248, 338, 2, 195, 147, 220, 135, 10, 11, 596, 77, 352, 353, 422, 148, 76, 128, 472, 78 };

    static readonly int[][] VanillaSacrifices = {
        new[] { 0x07D00039, 0x07D00039, 0x07D00039 }, // Curse of Millennium Shield
        new[] { 0x04, 0x00, 0x11 }, // Yamadron Ritual
        new[] { 0x0063001C, 0x023D001C, 0x0216001C }, // Gate Guardian Ritual
        new[] { 0x009B001C, 0x05DC0025, 0x05DC0025 }, // Black Luster Ritual
        new[] { 0x012C001C, 0x07, 0x07 }, // Zera Ritual
        new[] { 0x00F9001C, 0x05, 0x05 }, // War-Lion Ritual
        new[] { 0x0149001C, 0x0121001C, 0x07 }, // Beastly Mirror Ritual
        new[] { 0x0000001C, 0x0000001C, 0x0000001C }, // Ultimate Dragon
        new[] { 0x0236001C, 0x06, 0x03 }, // Commencement Dance
        new[] { 0x00D2001C, 0x0150001C, 0x0295001C }, // Hamburger Recipe
        new[] { 0x0279001C, 0x04, 0x04 }, // Revival of Sennen Genjin
        new[] { 0x0023001C, 0x03, 0x03 }, // Novox's Prayer
        new[] { 0x0005001C, 0x0125001C, 0x0006001C }, // Curse of Tri-Horned Dragon
        new[] { 0x0008001C, 0x03, 0x06 }, // Revived Serpent Night Dragon
        new[] { 0x0248001C, 0x10, 0x10 }, // Turtle Oath
        new[] { 0x0131001C, 0x01, 0x01 }, // Contruct of Mask
        new[] { 0x014A001C, 0x03E80025, 0x03E80025 }, // Resurrection of Chakra
        new[] { 0x00AD001C, 0x0E, 0x0E }, // Puppet Ritual
        new[] { 0x018E001C, 0x09, 0x09 }, // Javelin Beetle Pact
        new[] { 0x0092001C, 0x03, 0x03 }, // Garma Sword Oath
        new[] { 0x029B001C, 0x00CC001C, 0x004F001C }, // Cosmo Queen's Prayer
        new[] { 0x02, 0x0E, 0x09 }, // Revival of Dokurorider
        new[] { 0x0214001C, 0x0C, 0x0C }, // Fortress Whale's Oath
        new[] { 0x003C001C, 0x05DC0025, 0x05DC0025 }, // Dark Magic Ritual
    };

    public static bool IsEditableRitual(int cardIndex)
    {
        return cardIndex >= RitualCardStartIndex && cardIndex < RitualCardStartIndex + RitualCount;
    }

    public static void LoadVanilla()
    {
        for (int i = 0; i < RitualCount; i++)
        {
            Sacrifices[i] = (int[])VanillaSacrifices[i].Clone();
        }
    }

    public static void LoadFromBytes(byte[] bytes)
    {
        for (int i = 0; i < RitualCount; i++)
        {
            Sacrifices[i] = new int[SacrificeCount];
            for (int j = 0; j < SacrificeCount; j++)
            {
                Sacrifices[i][j] = BitConverter.ToInt32(bytes, i * DataAccess.RitualSacrificeEntryByteSize + 4 + j * 4);
            }
        }
    }

    public static SearchMode GetSearchMode(int sacrifice)
    {
        return (SearchMode)(sacrifice & 0xFFFF);
    }

    public static int GetParameter(int sacrifice)
    {
        return (sacrifice >> 16) & 0xFFFF;
    }

    public static int CreateSacrifice(SearchMode searchMode, int parameter)
    {
        return (parameter << 16) | (int)searchMode;
    }

    public static bool IsSingleUse(SearchMode searchMode)
    {
        return searchMode == SearchMode.LowestAttackMonster || searchMode == SearchMode.HighestAttackMonster;
    }

    public static bool UsesValue(SearchMode searchMode)
    {
        return searchMode == SearchMode.MonstersWithAttackGreaterOrEqual || searchMode == SearchMode.MonstersWithAttackLessOrEqual ||
               searchMode == SearchMode.DragonsWithAttackLessOrEqual || searchMode == SearchMode.MonstersWithDefenseGreaterOrEqual ||
               searchMode == SearchMode.MonstersWithDefenseLessOrEqual;
    }

    public static List<string> GetFailingRituals(bool variableSacrificesEnabled)
    {
        List<string> failingRituals = new List<string>();
        for (int i = 0; i < RitualCount; i++)
        {
            int noneCount = Sacrifices[i].Count(s => s == NoneSacrifice);
            if (noneCount == SacrificeCount || (noneCount > 0 && !variableSacrificesEnabled))
            {
                failingRituals.Add(Card.cardNameList[RitualCardStartIndex + i].Current);
            }
        }
        return failingRituals;
    }

    public static byte[] TableBytes
    {
        get
        {
            uint[] results = new uint[RitualCount];
            for (int i = 0; i < RitualCount; i++)
            {
                ushort effectId = CardConstant.List[RitualCardStartIndex + i].EffectId;
                results[i] = 0xFFFFFFFF;
                if (effectId != 0xffff && effectId < Effects.NonMonsterEffectsList.Count)
                {
                    Effect ritualEffect = Effects.NonMonsterEffectsList[effectId];
                    results[i] = (uint)(ritualEffect.EffectDataUpper << 16 | ritualEffect.EffectDataLower);
                }
            }
            return BuildTableBytes(results, Sacrifices);
        }
    }

    public static byte[] VanillaTableBytes
    {
        get { return BuildTableBytes(VanillaResults, VanillaSacrifices); }
    }

    static byte[] BuildTableBytes(uint[] results, int[][] sacrifices)
    {
        byte[] bytes = new byte[RitualCount * DataAccess.RitualSacrificeEntryByteSize];
        for (int i = 0; i < RitualCount; i++)
        {
            int entryOffset = i * DataAccess.RitualSacrificeEntryByteSize;
            BitConverter.GetBytes(results[i]).CopyTo(bytes, entryOffset);
            for (int j = 0; j < SacrificeCount; j++)
            {
                BitConverter.GetBytes(sacrifices[i][j]).CopyTo(bytes, entryOffset + 4 + j * 4);
            }
        }
        return bytes;
    }
}
