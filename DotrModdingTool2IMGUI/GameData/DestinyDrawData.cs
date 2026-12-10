namespace DotrModdingTool2IMGUI;

/// Slot 1 / slot 2 destiny draw pool weights for one leader kind.
public class PoolWeights
{
    public int Slot1;
    public int Slot2;
}

public class DestinyDrawData
{
    public static int[][] DestinyCardPools = new int[7][];

    /// Range of every editable weight. The roll is 0..99 against cumulative weights, so anything outside this has no extra effect.
    public const int MinWeight = -100;
    public const int MaxWeight = 100;

    public const int VanillaGeneralSlot1Bonus = 10;
    public const int VanillaGeneralSlot2Bonus = 20;

    /// Leader kind weights, indexed by CardKindEnum (Dragon 0 .. Immortal 20).
    public static PoolWeights[] KindModifiers = new PoolWeights[CardKind.MonsterKindCount];
    /// Added to every leader kind's weights, after the leader rank bonus.
    public static int GeneralSlot1Bonus;
    public static int GeneralSlot2Bonus;

    static readonly (int Slot1, int Slot2)[] VanillaKindModifiers = {
        (0, 0),   // Dragon
        (2, 1),   // Spellcaster
        (12, 6),  // Zombie
        (2, 1),   // Warrior
        (5, 3),   // BeastWarrior
        (8, 4),   // Beast
        (6, 3),   // WingedBeast
        (0, 0),   // Fiend
        (12, 6),  // Fairy
        (10, 5),  // Insect
        (14, 7),  // Dinosaur
        (15, 8),  // Reptile
        (8, 4),   // Fish
        (14, 7),  // SeaSerpent
        (3, 1),   // Machine
        (10, 5),  // Thunder
        (2, 1),   // Aqua
        (13, 6),  // Pyro
        (10, 5),  // Rock
        (10, 5),  // Plant
        (-5, -2), // Immortal
    };

    static DestinyDrawData()
    {
        LoadVanillaModifiers();
    }

    /// Resets the kind weights and general bonuses to vanilla.
    public static void LoadVanillaModifiers()
    {
        for (int kind = 0; kind < CardKind.MonsterKindCount; kind++)
        {
            KindModifiers[kind] = new PoolWeights {
                Slot1 = VanillaKindModifiers[kind].Slot1,
                Slot2 = VanillaKindModifiers[kind].Slot2
            };
        }
        GeneralSlot1Bonus = VanillaGeneralSlot1Bonus;
        GeneralSlot2Bonus = VanillaGeneralSlot2Bonus;
    }

    /// True when the kind weights and general bonuses all equal vanilla.
    public static bool ModifiersAreVanilla()
    {
        if (GeneralSlot1Bonus != VanillaGeneralSlot1Bonus || GeneralSlot2Bonus != VanillaGeneralSlot2Bonus)
        {
            return false;
        }
        for (int kind = 0; kind < CardKind.MonsterKindCount; kind++)
        {
            if (KindModifiers[kind].Slot1 != VanillaKindModifiers[kind].Slot1 ||
                KindModifiers[kind].Slot2 != VanillaKindModifiers[kind].Slot2)
            {
                return false;
            }
        }
        return true;
    }
}
