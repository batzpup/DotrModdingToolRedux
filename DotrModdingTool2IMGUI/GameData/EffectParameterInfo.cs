namespace DotrModdingTool2IMGUI;

/// <summary>Where an effect entry is used: the five monster slots in table order, then the non-monster card kinds</summary>
public enum EffectSlot
{
    Attack,
    Movement,
    Nature,
    Flip,
    Destruction,
    Magic,
    LimitedTrap,
    FullTrap,
    PowerUp
}

/// <summary>An effect entry decoded for one slot: byte0 = search mode | side &lt;&lt; 6, byte1 = id</summary>
public readonly record struct EffectEntryContext(EffectId Id, SearchMode Mode, int Side, int Lo, int Hi, EffectSlot Slot)
{
    public static EffectEntryContext From(Effect effect, EffectSlot slot)
    {
        return new EffectEntryContext((EffectId)effect.Bytes[1], (SearchMode)(effect.Bytes[0] & 0x3F), effect.Bytes[0] >> 6,
            effect.EffectDataLower, effect.EffectDataUpper, slot);
    }
}

/// <summary>
/// What an effect's upper and lower parameters mean for each effect id, slot and search mode.
/// Shared with <see cref="EffectTextGenerator"/>, which builds card text from the same meanings,
/// and used by the Card Editor to label the "Extra Data" values.
/// </summary>
public static class EffectParameterInfo
{
    /// <summary>What a parameter holds. Unknown means it is not known whether or how the game reads it.</summary>
    public enum Role
    {
        Unknown,
        Unused,
        Area,
        TerrainRadius,
        Destination,
        Points,
        Turns,
        CardNumber,
        LeaderCard,
        MonsterType,
        MonsterTypeFilter,
        Attribute,
        TerrainType,
        Operation,
        AddOrSubtract,
        IgnoredOperation,
        SearchMode,
        GraveyardCount,
        Threshold,
        Face,
        Position,
        SummoningPower,
        Count
    }

    public readonly record struct Param(Role Role, string Name);

    // Search modes that need a value (card number, threshold, type) rather than an area
    internal static readonly HashSet<SearchMode> ModesWithValue = new() { SearchMode.CardNumberMatchesExtraData, SearchMode.Leader, SearchMode.MonstersWithAttackGreaterOrEqual, SearchMode.MonstersWithAttackLessOrEqual, SearchMode.MatchesModeInParameter, SearchMode.DragonsWithAttackLessOrEqual, SearchMode.LeaderKind, SearchMode.MonstersWithDefenseGreaterOrEqual, SearchMode.MonstersWithDefenseLessOrEqual };

    // Search modes that pick one card, so an area does not apply
    internal static readonly HashSet<SearchMode> SingleTargetModes = new() { SearchMode.BattlingOpponent, SearchMode.Self, SearchMode.CardNumberMatchesExtraData, SearchMode.LowestAttackMonster, SearchMode.HighestAttackMonster, SearchMode.Leader, SearchMode.LastPlayedCard, SearchMode.RandomButNotSelf, SearchMode.ChooseTarget, SearchMode.NoUnitTarget };

    // Effects whose lower parameter holds the card number for search mode 0x1C
    static readonly HashSet<EffectId> CardNumberInLo = new() { EffectId.Ritual, EffectId.SummonCopyOfCard, EffectId.TeleportOther };

    static readonly Param Unknown = new(Role.Unknown, "");
    static readonly Param Unused = new(Role.Unused, "");

    #region Shared rules

    /// <summary>Card kind / 32 to the slot its effect table entry is read for</summary>
    public static EffectSlot SlotForKind(int kind)
    {
        return (kind / 32) switch {
            2 => EffectSlot.PowerUp,
            3 => EffectSlot.LimitedTrap,
            4 => EffectSlot.FullTrap,
            _ => EffectSlot.Magic
        };
    }

    public static bool IsEmpty(Effect effect)
    {
        return effect.Bytes[0] == 0xFF && effect.Bytes[1] == 0xFF && effect.Bytes[2] == 0xFF && effect.Bytes[3] == 0xFF;
    }

    /// <summary>Limited range traps with id 0: search mode 0 spellbinds, anything else destroys</summary>
    public static bool IsHardcodedLimitedTrap(EffectEntryContext c, out bool spellbind)
    {
        spellbind = c.Id == EffectId.HardcodedByCard && c.Mode == 0;
        return c.Slot == EffectSlot.LimitedTrap && c.Id == EffectId.HardcodedByCard;
    }

    /// <summary>With search mode 0x1C, the card number is in the lower parameter for these effects</summary>
    public static bool TargetValueInLower(EffectEntryContext c)
    {
        return c.Mode == SearchMode.CardNumberMatchesExtraData && CardNumberInLo.Contains(c.Id);
    }

    /// <summary>The search mode needs a value (card number, threshold, type) and it is held in the upper parameter</summary>
    public static bool UpperIsTargetValue(EffectEntryContext c)
    {
        return ModesWithValue.Contains(c.Mode) && !TargetValueInLower(c);
    }

    /// <summary>The upper parameter is the search area of the target</summary>
    public static bool UpperIsTargetArea(EffectEntryContext c)
    {
        return !UpperIsTargetValue(c) && !SingleTargetModes.Contains(c.Mode);
    }

    /// <summary>
    /// The LP operation effect 0D actually performs. Only the attack, movement and destruction slots honour the upper value,
    /// flip and nature effects always heal unless it is Set, spells damage the enemy side and heal otherwise.
    /// </summary>
    public static int LifePointOperation(EffectEntryContext c)
    {
        // Verified (Session 9): Destruction (0x251B80) and Ta_Do_Magic (0x253B4C) build cmd 08 for Scope Own and cmd 09 for
        // Scope Enemy. cmd 08 always heals (upper read only for Set = 4); cmd 09 applies 0x25FB00(side, upper, lower), so
        // Enemy + upper 1 damages and Enemy + upper 0 heals the opponent. Native Flip only builds cmd 08; Unified Effects
        // sends Flip Enemy + upper 1 through Ta_Do_Magic (Flip burn).
        bool enemyApplies = c.Side == 2 && (c.Slot is EffectSlot.Magic or EffectSlot.FullTrap or EffectSlot.LimitedTrap or EffectSlot.Destruction
            || c.Slot == EffectSlot.Flip && EffectCapabilities.UnifiedEffectsApplied);
        // Unified Effects also lets Flip and Destruction damage their owner: Scope Own + upper 1 (no vanilla row uses it)
        bool selfDamage = c.Side == 1 && c.Slot is EffectSlot.Flip or EffectSlot.Destruction && EffectCapabilities.UnifiedEffectsApplied;
        return c.Slot switch {
            EffectSlot.Attack or EffectSlot.Movement => c.Hi,
            _ when c.Hi == (int)MathOperation.Set => c.Hi,
            _ when (enemyApplies || selfDamage) && c.Hi == (int)MathOperation.Subtract => (int)MathOperation.Subtract,
            _ => (int)MathOperation.Add
        };
    }

    /// <summary>The monster type filter of effects against the battling opponent, 0 means any type</summary>
    public static bool HasTypeFilter(EffectEntryContext c)
    {
        return c.Mode == SearchMode.BattlingOpponent && c.Hi > 0;
    }

    #endregion

    #region Parameter meanings

    /// <summary>What the upper and lower parameters of an effect mean</summary>
    public static (Param Upper, Param Lower) Roles(EffectEntryContext c)
    {
        if (c.Slot == EffectSlot.PowerUp && c.Id == EffectId.HardcodedByCard)
        {
            // Power up cards are driven by EnchantData, not by the effect table
            return (new(Role.Unused, "set in power up data"), new(Role.Unused, "set in power up data"));
        }
        if (IsHardcodedLimitedTrap(c, out bool spellbind))
        {
            return spellbind
                ? (new(Role.Turns, "Spellbind turns"), new(Role.Points, "Strength reduction"))
                : (new(Role.Unused, "destroy threshold is hardcoded by card"), new(Role.Unused, "destroy threshold is hardcoded by card"));
        }

        Param target = TargetUpper(c);
        Param lo = TargetValueInLower(c) ? new(Role.CardNumber, "Card number") : Unknown;

        switch (c.Id)
        {
            case EffectId.CancelPowerups:
            case EffectId.GrantImmunityToSpells:
            case EffectId.RevealTypes:
            case EffectId.SwapAllAttackAndDefense:
            case EffectId.ReturnToDeck:
            case EffectId.MoveAllCardsTowardsMe:
                return (target, lo);
            case EffectId.TerrainChange:
                return (new(Role.TerrainRadius, "Terrain radius"), new(Role.TerrainType, "Terrain type"));
            case EffectId.Destruction:
                return (c.Mode == SearchMode.BattlingOpponent ? new(Role.MonsterTypeFilter, "Monster type filter") : target, lo);
            case EffectId.RevoltOrSteal:
                return (c.Mode == SearchMode.BattlingOpponent ? new(Role.MonsterTypeFilter, "Monster type filter") : target,
                    EffectCapabilities.UnifiedEffectsApplied && c.Slot is EffectSlot.Flip or EffectSlot.Destruction or EffectSlot.Magic
                        ? new(Role.Count, "Steal turns (low byte)") : lo);
            case EffectId.IncreasedMovement:
                return c.Mode == SearchMode.Self ? (Unknown, new(Role.Count, "Spaces per move")) : (target, new(Role.Count, "Movement bonus (spaces)"));
            case EffectId.TransformOnLab:
                return (Unknown, new(Role.CardNumber, "Transforms into"));
            case EffectId.Transform:
                if (c.Slot == EffectSlot.Nature)
                {
                    return (new(Role.Count, "Turns to survive"), new(Role.CardNumber, "Transforms into"));
                }
                return (UpperIsTargetValue(c) ? target : Unknown, new(Role.CardNumber, "Transforms into"));
            case EffectId.AlterLifePoints:
            {
                bool honoured = c.Slot is EffectSlot.Attack or EffectSlot.Movement || c.Hi == (int)MathOperation.Set ||
                                c.Side == 2 && (c.Slot != EffectSlot.Flip || EffectCapabilities.UnifiedEffectsApplied) ||
                                c.Side == 1 && c.Slot is EffectSlot.Flip or EffectSlot.Destruction && EffectCapabilities.UnifiedEffectsApplied;
                return (new(honoured ? Role.Operation : Role.IgnoredOperation, "LP operation"),
                    new(Role.Points, c.Mode == SearchMode.PerOpponentCard ? "LP per enemy card" : "LP amount"));
            }
            case EffectId.DenyMagicAndRitual when c.Slot == EffectSlot.Nature:
                // Temple of Skulls: the nature scanner reads neither value
                return (Unused, Unused);
            case EffectId.APDPBuff:
                return (target, new(Role.Points, "ATK/DEF increase"));
            case EffectId.APDPReduction:
                return (target, new(Role.Points, "ATK/DEF reduction"));
            case EffectId.GrowStatsToValue:
                return (new(Role.SearchMode, "Search mode to copy"), lo);
            case EffectId.SetSpellbindTimer:
                return (target, new(Role.Turns, "Spellbind turns (0 = release)"));
            case EffectId.Flip:
                return (target, new(Role.Face, "Face"));
            case EffectId.SetSummoningPower:
                return (Unknown, new(Role.SummoningPower, "Summoning Power"));
            case EffectId.BonusVsMonsterType:
                return (new(Role.MonsterType, "Monster type"), new(Role.Points, "Bonus points"));
            case EffectId.BuffDP:
                return (target, new(Role.Points, "DEF increase"));
            case EffectId.ShiftPosition:
                return (target, new(Role.Position, "Position"));
            case EffectId.Teleport:
                return (new(Role.Destination, "Destination"), lo);
            case EffectId.Ritual:
                return (Unknown, new(Role.CardNumber, "Result card"));
            case EffectId.TimeWizard:
                return (target, new(Role.CardNumber, "Transforms into"));
            case EffectId.BoostPowerUps:
                // Ta_GetEnchantOfs: upper 0 adds, 1 subtracts, the search mode is not read
                return (new(Role.AddOrSubtract, "Operation"), new(Role.Points, "Power up boost"));
            case EffectId.BuffAttackBasedOnTarget:
                return (BuffFromCountUpper(c, target), new(Role.Points, c.Mode is SearchMode.Leader or SearchMode.LeaderKind ? "Bonus points" : "Points per card"));
            case EffectId.TransformCardKind:
                return (target, new(Role.MonsterType, "New monster type"));
            case EffectId.TransformCardAttribute:
                return (target, new(Role.Attribute, "New attribute"));
            case EffectId.SummonCopyOfCard:
                return (new(Role.Destination, "Destination"), new(Role.CardNumber, "Card to copy"));
            case EffectId.AlterLifePointRecovery:
                // The game computes value - value / lower for Divide
                return (new(Role.Operation, "Operation"), new(Role.Points, c.Hi == (int)MathOperation.Divide ? "Operand (value - value/N)" : "Operand"));
            case EffectId.TeleportOther:
                return (new(Role.Destination, "Destination"), new(Role.CardNumber, "Card to teleport"));
            case EffectId.ReviveHighestAttackForCost:
                return (Unknown, new(Role.Points, "LP must be above"));
            case EffectId.GoddessOfWhim:
                return (Unknown, new(Role.Points, "Max ATK/DEF change"));
            case EffectId.BuffMonsterBy1kFor1kLP:
                return (new(Role.Points, "Points gained / LP cost"), new(Role.Points, "LP must be above"));
            case EffectId.LoseLPPerSquare:
                return (Unknown, new(Role.Points, "LP lost per move"));
            case EffectId.DestroyCardAfterTimer:
                // The upper value is the turn count, the lower value is not read
                return (new(Role.Count, "Turns to survive"), Unused);
            case EffectId.FlipAndSpellbind:
                return (target, new(Role.Turns, "Spellbind turns"));
            case EffectId.GorgonsEye:
                return (Unknown, new(Role.Turns, "Spellbind turns"));
            case EffectId.WeakenMonstersPerTurn:
                return (target, new(Role.Points, "Reduction per turn"));
            case EffectId.BuffMonstersPerTurn:
                return (target, new(Role.Points, "Increase per turn"));
            case EffectId.RemoveGraveyardAndBuff:
                return (Unknown, new(Role.Points, "Points per removed card"));
            case EffectId.HideOwnCards_Unconfirmed:
            case EffectId.MimicDeckLeaderStats:
            case EffectId.ReduceSummoningPower:
                // Never read: 44 only checks the search mode, 52 is hardcoded by card number, 56 is +-1 from the side
                return (Unused, Unused);
            default:
                return (Unknown, Unknown);
        }
    }

    /// <summary>The upper parameter of an effect that targets cards through its search mode</summary>
    static Param TargetUpper(EffectEntryContext c)
    {
        if (UpperIsTargetValue(c))
        {
            return c.Mode switch {
                SearchMode.CardNumberMatchesExtraData => new(Role.CardNumber, "Card number"),
                SearchMode.Leader => new(Role.LeaderCard, "Leader card"),
                SearchMode.MonstersWithAttackGreaterOrEqual => new(Role.Threshold, "Min ATK"),
                SearchMode.MonstersWithAttackLessOrEqual => new(Role.Threshold, "Max ATK"),
                SearchMode.DragonsWithAttackLessOrEqual => new(Role.Threshold, "Max ATK of DRAGON"),
                SearchMode.MonstersWithDefenseGreaterOrEqual => new(Role.Threshold, "Min DEF"),
                SearchMode.MonstersWithDefenseLessOrEqual => new(Role.Threshold, "Max DEF"),
                SearchMode.MatchesModeInParameter => new(Role.SearchMode, "Search mode"),
                SearchMode.LeaderKind => new(Role.MonsterType, "Leader monster type"),
                _ => Unknown
            };
        }
        return UpperIsTargetArea(c) ? new(Role.Area, "Area") : Unknown;
    }

    static Param BuffFromCountUpper(EffectEntryContext c, Param target)
    {
        return c.Mode switch {
            // Only 0x1D (own monsters) and 0x1C (Dark Magician + Dark Magician Girl, hardcoded) are counted
            SearchMode.Graveyard => new(Role.GraveyardCount, "Counted in Graveyard"),
            SearchMode.MatchesModeInParameter => new(Role.SearchMode, "Counted search mode"),
            _ => target
        };
    }

    #endregion

    #region Labels

    /// <summary>Names and readable values for an effect's upper and lower parameters, e.g. ("Monster type", "FIEND (7)")</summary>
    public static (string UpperName, string UpperValue, string LowerName, string LowerValue) Describe(Effect effect, EffectSlot slot)
    {
        if (IsEmpty(effect))
        {
            return ("Upper", "Unused (no effect)", "Lower", "Unused (no effect)");
        }
        var c = EffectEntryContext.From(effect, slot);
        var (upper, lower) = Roles(c);
        return (Name(upper, "Upper"), Value(upper, c.Hi, c), Name(lower, "Lower"), Value(lower, c.Lo, c));
    }

    /// <summary>One-line labels for the card editor, e.g. "Monster type: FIEND (7)"</summary>
    public static (string Upper, string Lower) Labels(Effect effect, EffectSlot slot)
    {
        var d = Describe(effect, slot);
        return ($"{d.UpperName}: {d.UpperValue}", $"{d.LowerName}: {d.LowerValue}");
    }

    const string UnknownMark = "(unknown)";
    const string UntestedMark = "untested value";

    /// <summary>The label has no confirmed meaning (unknown parameter or untested value), so the editor highlights it</summary>
    public static bool IsUncertain(string label)
    {
        return label.Contains(UnknownMark) || label.Contains(UntestedMark, StringComparison.OrdinalIgnoreCase);
    }

    static string Name(Param p, string side)
    {
        return p.Role switch {
            Role.Unknown => $"{side} {UnknownMark}",
            Role.Unused => side,
            _ => p.Name
        };
    }

    static string Value(Param p, int value, EffectEntryContext c)
    {
        string readable = p.Role switch {
            Role.Unused => p.Name.Length > 0 ? $"unused, {p.Name}" : "unused",
            // Spell 04 only accepts the whole Field, same row or column and 10 random spaces, anything else fizzles
            Role.Area when c.Id == EffectId.Destruction && c.Slot == EffectSlot.Magic
                && value is not (0 or (int)SearchArea.SameRowOrColumn or (int)SearchArea.TenRandomSpots) => "fizzles: spells only accept 0, 18 or 19",
            Role.Area => AreaName(value),
            Role.TerrainRadius => value switch {
                0 when c.Slot == EffectSlot.Movement => "each space entered",
                0 => "occupied space",
                >= 1 and <= 15 => $"range {value}",
                (int)SearchArea.SameLine => nameof(SearchArea.SameLine),
                // The terrain handler treats any other code as a Manhattan range
                _ => $"range {value}"
            },
            Role.Destination => value switch {
                0 => "activation space",
                _ => AreaName(value)
            },
            Role.Turns => value >= 255 ? "permanent" : "",
            Role.CardNumber or Role.LeaderCard => CardName(value),
            Role.MonsterType => KindName(value),
            Role.MonsterTypeFilter => value == 0 ? "any type" : KindName(value),
            Role.Attribute => AttributeName(value),
            Role.TerrainType => TerrainName(value),
            Role.Operation => Enum.IsDefined(typeof(MathOperation), value) ? ((MathOperation)value).ToString() : "no effect",
            Role.AddOrSubtract => value switch {
                (int)MathOperation.Add => nameof(MathOperation.Add),
                (int)MathOperation.Subtract => nameof(MathOperation.Subtract),
                _ => "no effect"
            },
            Role.IgnoredOperation => c.Slot is EffectSlot.Magic or EffectSlot.LimitedTrap or EffectSlot.FullTrap
                ? $"ignored, spells {(c.Side == 2 ? "damage the enemy" : "heal")} unless Set"
                : "ignored, always heals unless Set",
            Role.SearchMode => SearchModeName(value),
            Role.GraveyardCount => value switch {
                (int)SearchMode.Monsters => "monsters",
                (int)SearchMode.CardNumberMatchesExtraData => $"{CardName(60)} + {CardName(87)}, hardcoded",
                _ => "no effect"
            },
            // Vanilla data only uses 0 and 1, what the game does with other values is not known
            Role.Face => value switch {
                0 => "face-down",
                1 => "face-up",
                _ => UntestedMark
            },
            Role.Position => value switch {
                0 => "attack",
                1 => "defense",
                _ => UntestedMark
            },
            Role.SummoningPower => value >= 12 ? "maximum" : "",
            _ => ""
        };
        if (readable.Length == 0)
        {
            return value.ToString();
        }
        readable = char.ToUpperInvariant(readable[0]) + readable[1..];
        // Ranges already show the number
        return readable.StartsWith("Range ") ? readable : $"{readable} ({value})";
    }

    static string AreaName(int area)
    {
        if (area is >= 1 and <= 15)
        {
            return $"range {area}";
        }
        return area switch {
            // Same line only works for terrain changes, and these terrain filters were never implemented,
            // so the game's search falls through to a range that covers the whole Field
            (int)SearchArea.SameLine => "whole Field, same line only works for terrain changes",
            (int)SearchArea.Unknown_17 => "whole Field",
            (int)SearchArea.Wasteland_NotImplemented or >= (int)SearchArea.Dark_NotImplemented and <= (int)SearchArea.Labyrinth_NotImplemented
                => $"whole Field, {(SearchArea)area} filter",
            // Undefined codes fall through to a Manhattan range in the game's search
            _ => Enum.IsDefined(typeof(SearchArea), area) ? ((SearchArea)area).ToString() : $"range {area}"
        };
    }

    static string SearchModeName(int mode)
    {
        return mode is >= 0 and <= 0x3F && Enum.IsDefined(typeof(SearchMode), (byte)mode) ? ((SearchMode)mode).ToString() : "not a search mode";
    }

    #endregion

    #region Names

    internal static string CardName(int index)
    {
        return index >= 0 && index < Card.TotalCardCount ? Card.GetNameByIndex(index).Current.Trim() : $"card #{index}";
    }

    internal static string KindName(int kind)
    {
        return CardKind.Kinds.TryGetValue((byte)kind, out string? name) && kind < 32 ? name.ToUpperInvariant() : $"TYPE {kind}";
    }

    internal static string AttributeName(int attribute)
    {
        return attribute >= 0 && attribute < CardAttribute.AttributeNames.Length
            ? CardAttribute.AttributeNames[attribute].ToUpperInvariant()
            : $"ATTRIBUTE {attribute}";
    }

    internal static string TerrainName(int terrain)
    {
        return terrain >= 0 && terrain <= (int)Terrain.Crush ? Enum.GetName((Terrain)terrain)!.ToUpperInvariant() : $"TERRAIN {terrain}";
    }

    #endregion
}
