namespace DotrModdingTool2IMGUI;

/// <summary>Area code held in an effect's upper parameter</summary>
public enum SearchArea
{
    // Values 1-15 are a Manhattan range, 0 means whole field or the source square depending on the effect
    WholeField = 0,
    // Terrain change only: the source's line of 7 squares
    SameLine = 16,
    Unknown_17 = 17,
    // Same row or same column as the source
    SameRowOrColumn = 18,
    // Spell 04 only: 10 random squares
    TenRandomSpots = 19,
    Forest = 20,
    // 21, 25-28 are not implemented in the game, they fall back to the whole field
    Wasteland_NotImplemented = 21,
    Mountain = 22,
    Meadow = 23,
    Sea = 24,
    Dark_NotImplemented = 25,
    Toon_NotImplemented = 26,
    Normal_NotImplemented = 27,
    Labyrinth_NotImplemented = 28,
    Crush = 29,
    // Teleport / summon-copy destination: enemy summoning area
    EnemySummoningArea = 30,
    // Teleport / summon-copy destination: own summoning area
    AllySummoningArea = 31,
    // Magic 25 (Creature Swap): the diagonally opposite square
    DiagonalOpposite = 33,
}

public enum MathOperation
{
    Add = 0,
    Subtract = 1,
    Multiply = 2,
    Divide = 3, // effect 3B computes value - value/param
    Set = 4
}

public enum SearchMode : byte
{
    Dragon = 0x00,
    Spellcaster = 0x01,
    Zombie = 0x02,
    Warrior = 0x03,
    BeastWarrior = 0x04,
    Beast = 0x05,
    WingedBeast = 0x06,
    Fiend = 0x07,
    Fairy = 0x08,
    Insect = 0x09,
    Dinosaur = 0x0A,
    Reptile = 0x0B,
    Fish = 0x0C,
    SeaSerpent = 0x0D,
    Machine = 0x0E,
    Thunder = 0x0F,
    Aqua = 0x10,
    Pyro = 0x11,
    Rock = 0x12,
    Plant = 0x13,
    LightAttributeMonsters = 0x14,
    DarkAttributeMonsters = 0x15,
    FireAttributeMonsters = 0x16,
    EarthAttributeMonsters = 0x17,
    WaterAttributeMonsters = 0x18,
    WindAttributeMonsters = 0x19,
    BattlingOpponent = 0x1a,
    Self = 0x1b,
    CardNumberMatchesExtraData = 0x1C,
    Monsters = 0x1D,
    Spells = 0x1E,
    AllCards = 0x1F,
    // 0x20: the one monster with the lowest ATK
    LowestAttackMonster = 0x20,
    // 0x21: the one monster with the highest ATK
    HighestAttackMonster = 0x21,
    // 0x22: own leader (effect 35: leader card number == hi, Psycho-Puppet; magic 25 picks own leader)
    Leader = 0x22,
    // 0x23: no handler found
    Unknown_23 = 0x23,
    MonstersWithAttackGreaterOrEqual = 0x24,
    MonstersWithAttackLessOrEqual = 0x25,
    // 0x26-0x28: no handler found
    Unknown_26 = 0x26,
    Unknown_27 = 0x27,
    Unknown_28 = 0x28,
    // 0x29: label only, never read (Temple of Skulls)
    Unused_29 = 0x29,
    // 0x2A: label only, never read (Maha Vailo)
    Unused_2A = 0x2A,
    // 0x2B: effect 3B selector key for LP recovery
    LpRecovery = 0x2B,
    // 0x2C: effect 3B selector key for LP damage
    LpDamage = 0x2C,
    LastPlayedCard = 0x2D,
    // 0x2E: effect 35 counts units matching the search mode held in the parameter (Spike Seadra)
    MatchesModeInParameter = 0x2e,
    Graveyard = 0x2f,
    RandomButNotSelf = 0x30,
    Female = 0x31,
    // 0x32: magic 0D multiplies by the number of opponent cards on positions 1-10 (Just Desserts)
    PerOpponentCard = 0x32,
    ChooseTarget = 0x33,
    AllCardsExceptLeaders = 0x34,
    CardsInAttackPosition = 0x35,
    FaceUpTraps = 0x36,
    // 0x37: dragons with ATK <= parameter (Time Wizard)
    DragonsWithAttackLessOrEqual = 0x37,
    // 0x38: own leader monster type == parameter (Arsenal Bug)
    LeaderMonsterType = 0x38,
    MonstersWithDefenseGreaterOrEqual = 0x39,
    MonstersWithDefenseLessOrEqual = 0x3A,
    Immortal = 0x3B,
    FaceDownCards = 0x3C,
    // 0x3D: effect applies to the player or source square, no unit is targeted
    NoUnitTarget = 0x3D,
    // 0x3E: matches nothing, means no sacrifice in rituals
    None = 0x3E,
    // 0x3F: matches nothing, never read
    Unused_3F = 0x3F
}