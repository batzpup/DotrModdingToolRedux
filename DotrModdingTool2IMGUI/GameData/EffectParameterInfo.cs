namespace DotrModdingTool2IMGUI;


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

public readonly record struct EffectEntryContext(EffectId Id, SearchMode Mode, int Side, int Lo, int Hi, EffectSlot Slot)
{
    public EffectSlot? ReadsAs { get; init; }

    public EffectSlot Reader => ReadsAs ?? Slot;

    public bool StatusEngine { get; init; }

    public bool Engine { get; init; }

    public bool ExcludeSelf { get; init; }

    public int StealTurns { get; init; } = -1;

    public int TimerTurns { get; init; } = -1;

    public static EffectEntryContext From(Effect effect, EffectSlot slot)
    {
        return new EffectEntryContext((EffectId)effect.Bytes[1], (SearchMode)(effect.Bytes[0] & 0x3F), effect.Bytes[0] >> 6,
            effect.EffectDataLower, effect.EffectDataUpper, slot) {
            ReadsAs = EffectTargets.ReadsAs(slot, effect), StatusEngine = EffectTargets.NeedsStatusEngine(slot, effect),
            Engine = EffectTargets.NeedsEngine(slot, effect)
        };
    }
}

public static class EffectParameterInfo
{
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
        Count,
        Choice
    }

    public readonly record struct Param(Role Role, string Name, (int Value, string Label)[]? Choices = null);

    internal static readonly HashSet<SearchMode> ModesWithValue = new() { SearchMode.CardNumberMatchesExtraData, SearchMode.Leader, SearchMode.MonstersWithAttackGreaterOrEqual, SearchMode.MonstersWithAttackLessOrEqual, SearchMode.MatchesModeInParameter, SearchMode.DragonsWithAttackLessOrEqual, SearchMode.LeaderKind, SearchMode.MonstersWithDefenseGreaterOrEqual, SearchMode.MonstersWithDefenseLessOrEqual };

    internal static readonly HashSet<SearchMode> SingleTargetModes = new() { SearchMode.BattlingOpponent, SearchMode.Self, SearchMode.CardNumberMatchesExtraData, SearchMode.LowestAttackMonster, SearchMode.HighestAttackMonster, SearchMode.Leader, SearchMode.LastPlayedCard, SearchMode.RandomButNotSelf, SearchMode.ChooseTarget, SearchMode.NoneCardTarget };

    static readonly HashSet<EffectId> CardNumberInLo = new() { EffectId.Ritual, EffectId.SummonCopyOfCard, EffectId.TeleportOther };

    static readonly Param Unknown = new(Role.Unknown, "");
    static readonly Param Unused = new(Role.Unused, "");

    #region Shared rules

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

    public static bool IsHardcodedLimitedTrap(EffectEntryContext c, out bool spellbind)
    {
        spellbind = c.Id == EffectId.HardcodedByCard && c.Mode == 0;
        return c.Slot == EffectSlot.LimitedTrap && c.Id == EffectId.HardcodedByCard;
    }

    public static bool TargetValueInLower(EffectEntryContext c)
    {
        return c.Mode == SearchMode.CardNumberMatchesExtraData && CardNumberInLo.Contains(c.Id);
    }

    public static bool UpperIsTargetValue(EffectEntryContext c)
    {
        return ModesWithValue.Contains(c.Mode) && !TargetValueInLower(c);
    }

    public static bool UpperIsTargetArea(EffectEntryContext c)
    {
        return !UpperIsTargetValue(c) && !SingleTargetModes.Contains(c.Mode);
    }

    // 0x25FB00 Ta_CalcLPinEffectSeq
    public const int LpSetExactly = 5;
    public const int LpNoEffect = -1;

    // 0x1DF490 SzDuel_CalcLP
    public static int LifePointOperation(EffectEntryContext c)
    {
        if (LpScopeHasNoEffect(c))
        {
            return LpNoEffect;
        }
        // 0x251B80 Ta_Manage_DestructionEfc; 0x253B4C Ta_Do_Magic; 0x25FB00 Ta_CalcLPinEffectSeq
        bool enemyApplies = c.Side == 2 && (c.Slot is EffectSlot.Magic or EffectSlot.FullTrap or EffectSlot.LimitedTrap or EffectSlot.Destruction
            || c.Slot == EffectSlot.Flip && EffectCapabilities.UnifiedEffectsApplied);
        bool selfDamage = c.Side == 1 && c.Slot is EffectSlot.Flip or EffectSlot.Destruction && EffectCapabilities.UnifiedEffectsApplied;
        return c.Slot switch {
            EffectSlot.Attack or EffectSlot.Movement => c.Hi == LpSetExactly ? LpNoEffect : c.Hi,
            // 0x25FB00 Ta_CalcLPinEffectSeq
            _ when c.Hi == LpSetExactly => EffectCapabilities.UnifiedEffectsApplied ? LpSetExactly
                : enemyApplies ? LpNoEffect : (int)MathOperation.Add,
            _ when c.Hi == (int)MathOperation.Set => c.Hi,
            _ when (enemyApplies || selfDamage) && c.Hi == (int)MathOperation.Subtract => (int)MathOperation.Subtract,
            _ => (int)MathOperation.Add
        };
    }

    // 0x253BC8 Ta_Do_Magic; 0x251B9C Ta_Manage_DestructionEfc
    static bool LpScopeHasNoEffect(EffectEntryContext c)
    {
        return c.Id == EffectId.AlterLifePoints && c.Reader is EffectSlot.Magic or EffectSlot.Destruction && c.Side is 0 or 3;
    }

    // 0x253B60 Ta_Do_Magic
    public static bool LpPerEnemyCard(EffectEntryContext c)
    {
        return c.Id == EffectId.AlterLifePoints && c.Mode == SearchMode.PerOpponentCard && c.Reader == EffectSlot.Magic;
    }

    // 0x264328, 0x264BA0 Ta_Manage_ActEfc; 0x252288 Ta_Manage_DestructionEfc
    public static bool HasTypeFilter(EffectEntryContext c)
    {
        if (c.Mode != SearchMode.BattlingOpponent)
        {
            return false;
        }
        return (c.Slot, c.Id) switch {
            (EffectSlot.Flip, EffectId.Destruction) => c.Hi == FlipDestroyZombieOnly,
            (EffectSlot.Flip, EffectId.RevoltOrSteal) => c.Hi == FlipStealMachineOnly,
            (EffectSlot.Destruction, EffectId.RevoltOrSteal) => c.Hi > 0,
            _ => false
        };
    }

    const int FlipDestroyZombieOnly = 2, FlipStealMachineOnly = 14;

    public static bool UpperIsSubrRange(EffectEntryContext c)
    {
        return (c.Reader, c.Id) is (EffectSlot.Flip, EffectId.Destruction) or (EffectSlot.Destruction, EffectId.Destruction)
                   or (EffectSlot.Destruction, EffectId.APDPReduction) && RolesCore(c).Upper.Role == Role.Area;
    }

    // 0x263B44 Ta_Manage_ActEfc
    public static bool SubrRangeMatchesNothing(EffectEntryContext c)
    {
        bool flipMountain = c.Reader == EffectSlot.Flip && c.Id == EffectId.APDPBuff && c.Hi == (int)SearchArea.Mountain &&
                            !UpperIsTargetValue(c);
        if (!flipMountain && !UpperIsSubrRange(c))
        {
            return false;
        }
        return c.Hi switch {
            (int)SearchArea.SameRowOrColumn => c.Mode is not (SearchMode.Monsters or SearchMode.Spells or SearchMode.AllCards),
            (int)SearchArea.Forest or (int)SearchArea.Mountain or (int)SearchArea.Meadow or (int)SearchArea.Sea or (int)SearchArea.Crush =>
                c.Mode is not (SearchMode.Monsters or SearchMode.AllCards or SearchMode.AllCardsExceptLeaders),
            _ => false
        };
    }

    static string SubrRangeName(int value, EffectEntryContext c)
    {
        string name = value switch {
            0 => "whole Field",
            >= 1 and <= 13 => $"range {value}",
            (int)SearchArea.SameRowOrColumn => "same row and column",
            (int)SearchArea.Forest or (int)SearchArea.Mountain or (int)SearchArea.Meadow or (int)SearchArea.Sea or (int)SearchArea.Crush =>
                $"cards on {TerrainName(value - (int)SearchArea.Forest)}",
            _ => "whole Field (any range of 14 or more)"
        };
        return SubrRangeMatchesNothing(c) ? $"{name}, finds nothing with this target" : name;
    }

    #endregion

    #region Parameter meanings

    public static (Param Upper, Param Lower) Roles(EffectEntryContext c)
    {
        var roles = RolesCore(c);
        if (UnifiedUpper(c) is { } upper)
        {
            roles = (upper, roles.Lower);
        }
        if (EngineValue(c) is { } value)
        {
            return EffectTargets.ThresholdInLower(c.Id) ? (roles.Upper, value) : (value, roles.Lower);
        }
        return roles;
    }

    static Param? UnifiedUpper(EffectEntryContext c)
    {
        if (!EffectCapabilities.UnifiedEffectsApplied)
        {
            return null;
        }
        const int tenRandom = (int)SearchArea.TenRandomSpots;
        (int, string) tenRandomInstead = (tenRandom, "10 random squares instead (as the spell)");
        (int, string)[] fieldAreas = new[] { (0, "Whole field") }
            .Concat(Enumerable.Range(1, 3).Select(r => (r, $"Range {r}")))
            .Concat(new[] {
                ((int)SearchArea.SameRowOrColumn, "Same row and column"), (tenRandom, "10 random squares"),
                ((int)SearchArea.Forest, "On Forest"), ((int)SearchArea.Mountain, "On Mountain"),
                ((int)SearchArea.Meadow, "On Meadow"), ((int)SearchArea.Sea, "On Sea"), ((int)SearchArea.Crush, "On Crush")
            }).ToArray();
        return (c.Slot, c.Id) switch {
            (EffectSlot.Attack, EffectId.Destruction) => new(Role.Choice, "Area", new[] { (0, "The monster it battles"), tenRandomInstead }),
            (EffectSlot.Flip, EffectId.Destruction) when c.Mode == SearchMode.BattlingOpponent => new(Role.MonsterTypeFilter, "Only if opponent is",
                new[] { (0, "Any type"), (FlipDestroyZombieOnly, KindName(FlipDestroyZombieOnly)), tenRandomInstead }),
            (EffectSlot.Flip, EffectId.Destruction) when c.Mode == SearchMode.RandomButNotSelf => new(Role.Choice, "Area",
                new[] { (0, "One random card"), tenRandomInstead }),
            (EffectSlot.Flip, EffectId.Destruction) => new(Role.Area, "Area", fieldAreas),
            (EffectSlot.Destruction, EffectId.Destruction) when c.Mode == SearchMode.BattlingOpponent => new(Role.Choice, "Area",
                new[] { (0, "The monster that destroyed it"), tenRandomInstead }),
            (EffectSlot.Destruction, EffectId.Destruction) when c.Mode == SearchMode.Spells => new(Role.Area, "Range",
                fieldAreas.Where(a => a.Item1 is >= 0 and <= 3 or (int)SearchArea.SameRowOrColumn or tenRandom).ToArray()),
            (EffectSlot.Flip, EffectId.Teleport) => new(Role.Choice, "Teleport", new[] {
                (0, "Targets teleport next to this card"), ((int)SearchArea.DiagonalOpposite, "Targets swap with the Leaders"),
                ((int)SearchArea.EnemySummoningArea, "This card to the Enemy Summoning Area"),
                ((int)SearchArea.AllySummoningArea, "This card to the Own Summoning Area")
            }),
            _ => null
        };
    }

    static Param? EngineValue(EffectEntryContext c)
    {
        if (!c.Engine)
        {
            return null;
        }
        Param value = ValueParam(c.Mode);
        return value.Role == Role.Unused ? null : value;
    }

    static (Param Upper, Param Lower) RolesCore(EffectEntryContext c)
    {
        if (c.ReadsAs is { } reader)
        {
            return RolesCore(c with { Slot = reader, ReadsAs = null });
        }
        return c.Slot switch {
            EffectSlot.Attack => AttackRoles(c),
            EffectSlot.Movement => MovementRoles(c),
            EffectSlot.Nature => NatureRoles(c),
            EffectSlot.Flip => FlipRoles(c),
            EffectSlot.Destruction => DestructionRoles(c),
            EffectSlot.Magic => SpellRoles(c),
            // 0x24B310 Chk_TrapA
            EffectSlot.LimitedTrap => IsHardcodedLimitedTrap(c, out bool spellbind)
                ? spellbind
                    ? (new(Role.Turns, "Spellbind turns"), new(Role.Points, "Strength reduction"))
                    : (U("destroy threshold is hardcoded by card"), U("destroy threshold is hardcoded by card"))
                : (U("set by the card"), U("set by the card")),
            // 0x26AB80 Ta_IsActiveTrapB; 0x26AC90 Ta_GetActiveTrapBUnit
            EffectSlot.FullTrap => (U("fixed by the effect id"), U("fixed by the effect id")),
            EffectSlot.PowerUp => (U("set in power up data"), U("set in power up data")),
            _ => (Unknown, Unknown)
        };
    }

    static Param U(string why) => new(Role.Unused, why);
    static readonly (Param, Param) NotRun = (U("not run in this slot"), U("not run in this slot"));
    static readonly (Param, Param) NotRead = (Unused, Unused);

    static (int, string)[] Areas(params SearchArea[] areas) => areas.Select(a => ((int)a, AreaChoiceName(a))).ToArray();

    static string AreaChoiceName(SearchArea a) => a switch {
        SearchArea.EnemySummoningArea => "Enemy Summoning Area",
        SearchArea.AllySummoningArea => "Own Summoning Area",
        SearchArea.Mountain => "Only on Mountain",
        SearchArea.WholeField => "Whole field",
        _ => a.ToString()
    };

    static readonly (Param, Param) LpNoEffectRoles = (U("no LP change with this scope"), U("no LP change with this scope"));

    static (Param Upper, Param Lower) LpRoles(EffectEntryContext c, Param operation)
    {
        return LpScopeHasNoEffect(c) ? LpNoEffectRoles : (operation, new(Role.Points, LpPerEnemyCard(c) ? "LP per enemy card" : "LP amount"));
    }

    // 0x252EC0 Ta_Do_Magic
    static (Param Upper, Param Lower) SpellRoles(EffectEntryContext c)
    {
        bool ue = EffectCapabilities.UnifiedEffectsApplied;
        return c.Id switch {
            EffectId.TerrainChange => (new(Role.TerrainRadius, "Terrain radius"), new(Role.TerrainType, "Terrain type")),
            EffectId.Destruction => (new(Role.Area, "Area"), Unused),
            EffectId.AlterLifePoints => LpRoles(c, new(c.Side == 2 || c.Hi is (int)MathOperation.Set or LpSetExactly ? Role.Operation : Role.IgnoredOperation, "LP operation")),
            EffectId.APDPBuff => (Unused, new(Role.Points, "ATK/DEF increase")),
            EffectId.SetSpellbindTimer => (Unused, new(Role.Turns, "Spellbind turns (0 = release)")),
            EffectId.Flip => (Unused, new(Role.Face, "Face")),
            EffectId.RevoltOrSteal => (Unused, ue ? new(Role.Count, "Steal turns (low byte)") : Unused),
            EffectId.BuffDP => (Unused, new(Role.Points, "DEF increase")),
            EffectId.ShiftPosition => (Unused, new(Role.Position, "Position")),
            // 0x254638 Ta_Do_Magic
            EffectId.Teleport => (new(Role.Choice, "Teleport kind", new[] { (0, "Teleport"), ((int)SearchArea.DiagonalOpposite, "Swap with the Leaders") }), Unused),
            EffectId.Ritual => (U("high half of the result card, keep 0"), new(Role.CardNumber, "Result card")),
            EffectId.TransformCardKind => (Unused, new(Role.MonsterType, "New monster type")),
            EffectId.FlipAndSpellbind => (Unused, new(Role.Turns, "Spellbind turns")),
            _ => EffectCapabilities.IsHandled(EffectContext.Magic, c.Id) ? NotRead : NotRun
        };
    }

    // 0x262190 Do_AtkEfc
    static (Param Upper, Param Lower) AttackRoles(EffectEntryContext c)
    {
        return c.Id switch {
            EffectId.TerrainChange => (new(Role.TerrainRadius, "Terrain radius"), new(Role.TerrainType, "Terrain type")),
            EffectId.AlterLifePoints => LpRoles(c, new(Role.Operation, "LP operation")),
            EffectId.BonusVsMonsterType => (new(Role.MonsterType, "Opponent type or attribute"), new(Role.Points, "Bonus points")),
            EffectId.GoddessOfWhim => (Unused, new(Role.Points, "Max ATK/DEF change")),
            EffectId.CancelPowerups or EffectId.Destruction or EffectId.NoCombatDamage or EffectId.DenyRevivalFromCombatDeath => NotRead,
            _ => NotRun
        };
    }

    // 0x24F830 Ta_Do_MoveEfc; 0x2464F0 GetMoveRange; 0x24B310 Chk_TrapA
    static (Param Upper, Param Lower) MovementRoles(EffectEntryContext c)
    {
        return c.Id switch {
            EffectId.TerrainChange => (new(Role.TerrainRadius, "Terrain radius"), new(Role.TerrainType, "Terrain type")),
            EffectId.IncreasedMovement => (Unused, new(Role.Count, "Spaces per move")),
            EffectId.TransformOnLab => (Unused, new(Role.CardNumber, "Transforms into")),
            EffectId.LoseLPPerSquare => (Unused, new(Role.Points, "LP lost per move")),
            EffectId.DontTriggerTraps or EffectId.LabMovement or EffectId.MoveOnLabAndMakeNormal or EffectId.CantMove => NotRead,
            _ => NotRun
        };
    }

    static (Param Upper, Param Lower) NatureRoles(EffectEntryContext c)
    {
        return c.Id switch {
            EffectId.IncreasedMovement => (Unused, new(Role.Count, "Movement bonus (spaces)")),
            // 0x264EE4 Ta_Manage_ActEfc
            EffectId.Transform => (U("turns come from the Flip row"), new(Role.CardNumber, "Transforms into")),
            EffectId.AlterLifePoints => LpRoles(c, new(Role.IgnoredOperation, "LP operation")),
            EffectId.APDPBuff => (Unused, new(Role.Points, "ATK/DEF increase")),
            EffectId.APDPReduction => (Unused, new(Role.Points, "ATK/DEF reduction")),
            EffectId.SetSpellbindTimer => (Unused, new(Role.Turns, "Spellbind turns")),
            EffectId.BuffDP => (Unused, new(Role.Points, "DEF increase")),
            // 0x248EA0 Ta_GetEnchantOfs
            EffectId.BoostPowerUps => (new(Role.AddOrSubtract, "Operation"), new(Role.Points, "Power up boost")),
            EffectId.AlterLifePointRecovery => (new(Role.Operation, "Operation"), new(Role.Points, c.Hi == (int)MathOperation.Divide ? "Operand (value - value/N)" : "Operand")),
            EffectId.DestroyCardAfterTimer => (U("turns come from the Flip row"), Unused),
            EffectId.WeakenMonstersPerTurn => (Unused, new(Role.Points, "Reduction per turn")),
            EffectId.BuffMonstersPerTurn => (Unused, new(Role.Points, "Increase per turn")),
            EffectId.RemoveGraveyardAndBuff => (Unused, new(Role.Points, "Points per removed card")),
            // 0x267CE0 Ta_Do_StandbyPhase; 0x24F3DC Ta_DelUnit
            EffectId.JowlsOfDarkDemise => NotRead,
            _ => EffectCapabilities.IsHandled(EffectContext.MonsterNature, c.Id) ? NotRead : NotRun
        };
    }

    // 0x263930 Ta_Manage_ActEfc
    static (Param Upper, Param Lower) FlipRoles(EffectEntryContext c)
    {
        bool battle = c.Mode == SearchMode.BattlingOpponent;
        Param steal = EffectCapabilities.UnifiedEffectsApplied ? new(Role.Count, "Steal turns (low byte)") : Unused;
        return c.Id switch {
            EffectId.TerrainChange => (new(Role.TerrainRadius, "Terrain radius"), new(Role.TerrainType, "Terrain type")),
            EffectId.Destruction when battle => (new(Role.MonsterTypeFilter, "Only if opponent is"), Unused),
            EffectId.Destruction when c.Mode == SearchMode.RandomButNotSelf => NotRead,
            EffectId.Destruction => (new(Role.Area, "Area"), Unused),
            EffectId.Transform => (new(Role.Count, "Turns before transform"), Unused),
            EffectId.DestroyCardAfterTimer => (new(Role.Count, "Turns before destroy"), Unused),
            EffectId.AlterLifePoints => LpRoles(c, FlipLpOperation(c)),
            EffectId.APDPBuff => (UpperIsTargetValue(c) ? TargetUpper(c) : new(Role.Choice, "Area", Areas(SearchArea.WholeField, SearchArea.Mountain)),
                new(Role.Points, "ATK/DEF increase")),
            EffectId.APDPReduction => (Unused, new(Role.Points, "ATK/DEF reduction")),
            // 0x263D90 Ta_Manage_ActEfc
            EffectId.Revive => NotRead,
            EffectId.GrowStatsToValue => (new(Role.SearchMode, "Search mode to copy",
                EffectTargets.GrowStatsSources.Select(m => ((int)m, $"0x{m:X2} {SearchModeName(m)}")).ToArray()), Unused),
            EffectId.SetSpellbindTimer => (Unused, new(Role.Turns, "Spellbind turns (0 = release)")),
            EffectId.Flip => (UpperIsTargetValue(c) ? TargetUpper(c) : Unused, new(Role.Face, "Face")),
            // 0x2646BC Ta_Manage_ActEfc
            EffectId.SetSummoningPower => (Unused, new(Role.SummoningPower, "Summoning Power")),
            EffectId.RevoltOrSteal when battle => (new(Role.MonsterTypeFilter, "Only if opponent is"), steal),
            EffectId.RevoltOrSteal => (Unused, steal),
            EffectId.ShiftPosition => (Unused, new(Role.Position, "Position")),
            EffectId.Teleport => (new(Role.Choice, "Destination", Areas(SearchArea.EnemySummoningArea, SearchArea.AllySummoningArea)), Unused),
            EffectId.TimeWizard => (UpperIsTargetValue(c) ? TargetUpper(c) : Unused, new(Role.CardNumber, "Transforms into")),
            EffectId.BuffAttackBasedOnTarget => (BuffFromCountUpper(c, TargetUpper(c)), new(Role.Points, c.Mode is SearchMode.Leader or SearchMode.LeaderKind ? "Bonus points" : "Points per card")),
            EffectId.TransformCardKind => (Unused, new(Role.MonsterType, "New monster type")),
            EffectId.TransformCardAttribute => (Unused, new(Role.Attribute, "New attribute")),
            EffectId.SummonCopyOfCard => (new(Role.Choice, "Destination", Areas(SearchArea.AllySummoningArea)), new(Role.CardNumber, "Card to copy")),
            EffectId.TeleportOther => (Unused, UpperIsTargetValue(c) || TargetValueInLower(c) ? ValueParam(c.Mode) : Unused),
            // 0x264F28, 0x264EF8 Ta_Manage_ActEfc
            EffectId.JowlsOfDarkDemise or EffectId.DiscardHands => NotRead,
            _ => EffectCapabilities.IsHandled(EffectContext.MonsterFlip, c.Id) ? NotRead : NotRun
        };
    }

    static Param FlipLpOperation(EffectEntryContext c)
    {
        bool honoured = c.Hi is (int)MathOperation.Set or LpSetExactly || EffectCapabilities.UnifiedEffectsApplied && c.Side is 1 or 2;
        return new(honoured ? Role.Operation : Role.IgnoredOperation, "LP operation");
    }

    // 0x2517D0 Ta_Manage_DestructionEfc
    static (Param Upper, Param Lower) DestructionRoles(EffectEntryContext c)
    {
        bool battle = c.Mode == SearchMode.BattlingOpponent;
        return c.Id switch {
            EffectId.TerrainChange => (new(Role.TerrainRadius, "Terrain radius"), new(Role.TerrainType, "Terrain type")),
            EffectId.Destruction when c.Mode == SearchMode.Spells => (new(Role.Area, "Range"), Unused),
            EffectId.Destruction => NotRead,
            EffectId.AlterLifePoints => LpRoles(c, new(c.Side == 2 || c.Hi is (int)MathOperation.Set or LpSetExactly || c.Side == 1 && EffectCapabilities.UnifiedEffectsApplied
                ? Role.Operation : Role.IgnoredOperation, "LP operation")),
            EffectId.APDPReduction when battle => (Unused, new(Role.Points, "ATK/DEF reduction")),
            EffectId.APDPReduction => (new(Role.Area, "Range"), new(Role.Points, "ATK/DEF reduction")),
            EffectId.SetSpellbindTimer => (Unused, new(Role.Turns, "Spellbind turns (0 = release)")),
            // 0x25224C Ta_Manage_DestructionEfc
            EffectId.SetSummoningPower => (Unused, new(Role.SummoningPower, "Summoning Power")),
            EffectId.RevoltOrSteal when battle => (new(Role.MonsterTypeFilter, "Only if opponent is"),
                EffectCapabilities.UnifiedEffectsApplied ? new(Role.Count, "Steal turns (low byte)") : Unused),
            EffectId.SummonCopyOfCard => (new(Role.Choice, "Destination", Areas(SearchArea.EnemySummoningArea, SearchArea.AllySummoningArea)), new(Role.CardNumber, "Card to copy")),
            // 0x251D70 Ta_Manage_DestructionEfc
            EffectId.ReviveHighestAttackForCost => (Unused, new(Role.Points, "LP must be above")),
            // 0x252008 Ta_Manage_DestructionEfc; 0x1DF470 SzDuel_GetLP
            EffectId.BuffMonsterBy1kFor1kLP => (new(Role.Points, "Own LP must be above"), new(Role.Points, "Points gained / LP cost")),
            EffectId.JowlsOfDarkDemise => (new(Role.Choice, "Destination", Areas(SearchArea.EnemySummoningArea, SearchArea.AllySummoningArea)), new(Role.CardNumber, "Card to summon")),
            _ => EffectCapabilities.IsHandled(EffectContext.MonsterDestruction, c.Id) ? NotRead : NotRun
        };
    }

    static Param ValueParam(SearchMode mode) => mode switch {
        SearchMode.CardNumberMatchesExtraData => new(Role.CardNumber, "Card number"),
        SearchMode.MonstersWithAttackGreaterOrEqual => new(Role.Threshold, "Min ATK"),
        SearchMode.MonstersWithAttackLessOrEqual => new(Role.Threshold, "Max ATK"),
        SearchMode.DragonsWithAttackLessOrEqual => new(Role.Threshold, "Max ATK of DRAGON"),
        SearchMode.MonstersWithDefenseGreaterOrEqual => new(Role.Threshold, "Min DEF"),
        SearchMode.MonstersWithDefenseLessOrEqual => new(Role.Threshold, "Max DEF"),
        _ => Unused
    };

    public static int TargetValue(EffectEntryContext c)
    {
        var (upper, lower) = Roles(c);
        bool IsValue(Param p) => p.Role is Role.Threshold or Role.CardNumber or Role.LeaderCard or Role.SearchMode ||
                                 p.Role == Role.MonsterType && c.Mode == SearchMode.LeaderKind;
        return IsValue(upper) ? c.Hi : TargetValueInLower(c) || IsValue(lower) && ModesWithValue.Contains(c.Mode) ? c.Lo : 0;
    }

    public static bool UpperIsArea(EffectEntryContext c) => Roles(c).Upper.Role == Role.Area;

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
            SearchMode.Graveyard => new(Role.GraveyardCount, "Counted in Graveyard"),
            SearchMode.MatchesModeInParameter => new(Role.SearchMode, "Counted search mode"),
            _ => target
        };
    }

    #endregion

    #region Labels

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

    public static bool IsIgnoredByGame(Effect effect, EffectSlot slot, bool upper)
    {
        if (IsEmpty(effect))
        {
            return false;
        }
        var (upperParam, lowerParam) = Roles(EffectEntryContext.From(effect, slot));
        return (upper ? upperParam : lowerParam).Role == Role.IgnoredOperation;
    }

    public static (string Upper, string Lower) Labels(Effect effect, EffectSlot slot)
    {
        if (IsEmpty(effect))
        {
            return ("Upper: Unused", "Lower: Unused");
        }
        var (upper, lower) = Roles(EffectEntryContext.From(effect, slot));
        var d = Describe(effect, slot);
        static string Short(Param p, string side, string name, string value) => p.Role switch {
            Role.Unused => $"{side}: Unused",
            Role.Unknown => $"{side} {UnknownMark}",
            _ => $"{name}: {value}"
        };
        return (Short(upper, "Upper", d.UpperName, d.UpperValue), Short(lower, "Lower", d.LowerName, d.LowerValue));
    }

    const string UnknownMark = "(unknown)";
    const string UntestedMark = "untested value";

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
            Role.Area when c.Id == EffectId.Destruction && c.Reader == EffectSlot.Magic
                && value is not (0 or (int)SearchArea.SameRowOrColumn or (int)SearchArea.TenRandomSpots) => "fizzles: spells only accept 0, 18 or 19",
            // 0x25369C Ta_Do_Magic
            Role.Area when c.Id == EffectId.Destruction && c.Slot == EffectSlot.Magic && value == (int)SearchArea.SameRowOrColumn
                => "same row and column, only Raigeki / Harpie's Feather Duster",
            Role.Area when UpperIsSubrRange(c) => SubrRangeName(value, c),
            Role.Area => AreaName(value),
            Role.TerrainRadius => value switch {
                0 when c.Slot == EffectSlot.Movement => "each space entered",
                0 => "occupied space",
                >= 1 and <= 15 => $"range {value}",
                (int)SearchArea.SameLine when c.Slot is not (EffectSlot.Attack or EffectSlot.Movement) => nameof(SearchArea.SameLine),
                _ => $"range {value}"
            },
            Role.Destination => value switch {
                0 => "activation space",
                _ => AreaName(value)
            },
            Role.Turns => value >= 255 ? "permanent" : "",
            Role.CardNumber or Role.LeaderCard => CardName(value),
            Role.MonsterType when c.Id == EffectId.BonusVsMonsterType && value is >= 0x14 and <= 0x19 => AttributeName(value - 0x14),
            Role.MonsterType when c.Id == EffectId.BonusVsMonsterType && value >= 0x1A => "never fires",
            Role.MonsterType => KindName(value),
            Role.MonsterTypeFilter when HasTypeFilter(c) => KindName(value),
            Role.MonsterTypeFilter => p.Choices?.FirstOrDefault(o => o.Value == value && value != 0).Label ?? "any type",
            Role.Attribute => AttributeName(value),
            Role.TerrainType => TerrainName(value),
            Role.Operation when c.Id == EffectId.AlterLifePoints && value == LpSetExactly => "Set exactly",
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
            Role.Choice => p.Choices?.FirstOrDefault(o => o.Value == value).Label ?? "does nothing",
            _ => ""
        };
        if (readable.Length == 0)
        {
            return value.ToString();
        }
        readable = char.ToUpperInvariant(readable[0]) + readable[1..];
        return readable.StartsWith("Range ") ? readable : $"{readable} ({value})";
    }

    public static bool IsLocked(Effect effect, EffectSlot slot, bool upper)
    {
        if (IsEmpty(effect))
        {
            return true;
        }
        var (hi, lo) = Roles(EffectEntryContext.From(effect, slot));
        return (upper ? hi : lo).Role is Role.Unused or Role.Unknown;
    }

    public static (int Value, string Label)[]? AreaOptions(Effect effect, EffectSlot slot, bool upper)
    {
        var options = AreaOptionsCore(effect, slot, upper);
        return options?.Where(o => DoesSomething(effect, slot, upper, o.Value)).ToArray();
    }

    static bool DoesSomething(Effect effect, EffectSlot slot, bool upper, int value)
    {
        ushort saved = upper ? effect.EffectDataUpper : effect.EffectDataLower;
        try
        {
            if (upper)
            {
                effect.EffectDataUpper = (ushort)value;
            }
            else
            {
                effect.EffectDataLower = (ushort)value;
            }
            var c = EffectEntryContext.From(effect, slot);
            if (upper && c.Id == EffectId.AlterLifePoints)
            {
                var reader = c with { Slot = c.Reader, ReadsAs = null };
                return LifePointOperation(reader) == value;
            }
            return !(upper && SubrRangeMatchesNothing(c));
        }
        finally
        {
            if (upper)
            {
                effect.EffectDataUpper = saved;
            }
            else
            {
                effect.EffectDataLower = saved;
            }
        }
    }

    static (int Value, string Label)[]? AreaOptionsCore(Effect effect, EffectSlot slot, bool upper)
    {
        if (IsEmpty(effect))
        {
            return null;
        }
        var c = EffectEntryContext.From(effect, slot);
        var (hi, lo) = Roles(c);
        Role role = (upper ? hi : lo).Role;
        var ranges = Enumerable.Range(1, 3).Select(r => (r, $"Range {r}"));
        if ((upper ? hi : lo).Choices is { } choices)
        {
            return choices;
        }
        switch (role)
        {
            case Role.Area when c.Id == EffectId.Destruction && c.Reader == EffectSlot.Magic:
                return new[] {
                    (0, "Whole field"), ((int)SearchArea.SameRowOrColumn, "Same row and column"),
                    ((int)SearchArea.TenRandomSpots, "10 random squares")
                };
            case Role.Area:
                return new[] { (0, "Whole field") }.Concat(ranges).Concat(new[] {
                    ((int)SearchArea.SameRowOrColumn, "Same row and column"),
                    ((int)SearchArea.Forest, "On Forest"), ((int)SearchArea.Mountain, "On Mountain"),
                    ((int)SearchArea.Meadow, "On Meadow"), ((int)SearchArea.Sea, "On Sea"), ((int)SearchArea.Crush, "On Crush")
                }).ToArray();
            case Role.TerrainRadius:
            {
                var options = new[] { (0, c.Slot == EffectSlot.Movement ? "Each square entered" : "Its own square") }.Concat(ranges);
                return (c.Slot is EffectSlot.Attack or EffectSlot.Movement
                    ? options
                    : options.Append(((int)SearchArea.SameLine, "Same row"))).ToArray();
            }
            case Role.Operation when c.Id == EffectId.AlterLifePoints:
            case Role.IgnoredOperation:
                // 0x1DF490 SzDuel_CalcLP
                return new[] {
                    ((int)MathOperation.Add, "Heal"), ((int)MathOperation.Subtract, "Damage"),
                    ((int)MathOperation.Set, c.Reader == EffectSlot.Attack ? "Set exactly" : "Raise to (if lower)"),
                    (LpSetExactly, "Set exactly")
                };
            case Role.Operation:
                return Enum.GetValues<MathOperation>().Select(o => ((int)o, o.ToString())).ToArray();
            case Role.AddOrSubtract:
                return new[] { ((int)MathOperation.Add, "Add"), ((int)MathOperation.Subtract, "Subtract") };
            case Role.MonsterType:
            {
                var types = CardKind.Kinds.Keys.Where(k => k < 32).OrderBy(k => k).Select(k => ((int)k, KindName(k)));
                // 0x2626F0 Do_Match_AtkEfcObj
                return (c.Id == EffectId.BonusVsMonsterType
                    ? types.Concat(Enumerable.Range(0, 6).Select(a => (0x14 + a, AttributeName(a))))
                    : types).ToArray();
            }
            case Role.MonsterTypeFilter when c.Slot == EffectSlot.Flip:
                return c.Id == EffectId.Destruction
                    ? new[] { (0, "Any type"), (FlipDestroyZombieOnly, KindName(FlipDestroyZombieOnly)) }
                    : new[] { (0, "Any type"), (FlipStealMachineOnly, KindName(FlipStealMachineOnly)) };
            case Role.MonsterTypeFilter:
                return new[] { (0, "Any type") }
                    .Concat(CardKind.Kinds.Keys.Where(k => k is > 0 and < 32).OrderBy(k => k).Select(k => ((int)k, KindName(k)))).ToArray();
            case Role.Attribute:
                return Enumerable.Range(0, CardAttribute.AttributeNames.Length).Select(a => (a, AttributeName(a))).ToArray();
            case Role.TerrainType:
                return Enum.GetValues<Terrain>().Select(t => ((int)t, TerrainName((int)t))).ToArray();
            default:
                return null;
        }
    }

    static string AreaName(int area)
    {
        if (area is >= 1 and <= 15)
        {
            return $"range {area}";
        }
        return area switch {
            (int)SearchArea.SameLine => "whole Field, same line only works for terrain changes",
            (int)SearchArea.Unknown_17 => "whole Field",
            (int)SearchArea.Wasteland_NotImplemented or >= (int)SearchArea.Dark_NotImplemented and <= (int)SearchArea.Labyrinth_NotImplemented
                => $"whole Field, {(SearchArea)area} filter",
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
