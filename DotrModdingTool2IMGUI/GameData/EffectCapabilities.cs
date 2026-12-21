namespace DotrModdingTool2IMGUI;


public enum EffectContext
{
    MonsterAttack,
    MonsterMovement,
    MonsterNature,
    MonsterFlip,
    MonsterDestruction,
    Magic,
    TrapFullRange,
    TrapLimitedRange,
    PowerUp,
    Ritual
}

public enum EffectSupport
{
    Handled,
    NotHandled,
    NotUsedByContext
}


public static class EffectCapabilities
{
    static readonly Dictionary<EffectContext, HashSet<EffectId>> handled = new Dictionary<EffectContext, HashSet<EffectId>> {
        // 0x261F20 Manage_AtkEfc; 0x262190 Do_AtkEfc
        [EffectContext.MonsterAttack] = Ids(EffectId.GoddessOfWhim, EffectId.CancelPowerups, EffectId.DenyRevivalFromCombatDeath,
            EffectId.AlterLifePoints, EffectId.NoCombatDamage, EffectId.BonusVsMonsterType, EffectId.TerrainChange,
            EffectId.Destruction),
        // 0x24F830 Ta_Do_MoveEfc; 0x2464F0 GetMoveRange; 0x24B310 Chk_TrapA
        [EffectContext.MonsterMovement] = Ids(EffectId.TransformOnLab, EffectId.MoveOnLabAndMakeNormal, EffectId.TerrainChange,
            EffectId.LoseLPPerSquare, EffectId.IncreasedMovement, EffectId.LabMovement, EffectId.CantMove,
            EffectId.DontTriggerTraps),
        // 0x2660E0 Ta_GetParamOfs; 0x267C50 Ta_Do_StandbyPhase
        [EffectContext.MonsterNature] = Ids(EffectId.IncreasedMovement, EffectId.GrantImmunityToSpells, EffectId.Transform,
            EffectId.AlterLifePoints, EffectId.DenyMagicAndRitual, EffectId.StopTrapActivation, EffectId.DenyRitual,
            EffectId.APDPBuff, EffectId.APDPReduction, EffectId.SetSpellbindTimer, EffectId.BuffDP, EffectId.BoostPowerUps,
            EffectId.DenyRevoltOrSteal, EffectId.AlterLifePointRecovery, EffectId.TaintedWisdom, EffectId.CancelMovementBonus,
            EffectId.HideOwnCards_Unconfirmed, EffectId.DestroyCardAfterTimer, EffectId.PauseSpellboundTimer, EffectId.DenyRevive,
            EffectId.WeakenMonstersPerTurn, EffectId.BuffMonstersPerTurn, EffectId.JowlsOfDarkDemise,
            EffectId.RemoveGraveyardAndBuff, EffectId.MoveAllCardsTowardsMe, EffectId.DoubleSpellbindDuration,
            EffectId.ReduceSummoningPower, EffectId.DenyLeaderAbilities),
        // 0x263930 Ta_Manage_ActEfc
        [EffectContext.MonsterFlip] = Ids(EffectId.JowlsOfDarkDemise, EffectId.DiscardHands, EffectId.Transform,
            EffectId.DestroyCardAfterTimer, EffectId.TeleportOther, EffectId.Teleport, EffectId.RevoltOrSteal,
            EffectId.ReturnToDeck, EffectId.TransformCardAttribute, EffectId.TransformCardKind, EffectId.RevealTypes,
            EffectId.BuffAttackBasedOnTarget, EffectId.SummonAgain, EffectId.SetSummoningPower, EffectId.GrowStatsToValue,
            EffectId.SummonCopyOfCard, EffectId.Destruction, EffectId.Flip, EffectId.ShiftPosition, EffectId.Revive,
            EffectId.AlterLifePoints, EffectId.SetSpellbindTimer, EffectId.TimeWizard, EffectId.APDPReduction, EffectId.APDPBuff,
            EffectId.TerrainChange),
        // 0x2517D0 Ta_Manage_DestructionEfc
        [EffectContext.MonsterDestruction] = Ids(EffectId.Destruction, EffectId.SetSummoningPower, EffectId.JowlsOfDarkDemise,
            EffectId.SummonCopyOfCard, EffectId.BuffMonsterBy1kFor1kLP, EffectId.SummonAgain, EffectId.ReviveHighestAttackForCost,
            EffectId.Revive, EffectId.AlterLifePoints, EffectId.ReturnToDeck, EffectId.SetSpellbindTimer, EffectId.APDPReduction,
            EffectId.TerrainChange),
        // 0x252EC0 Ta_Do_Magic
        [EffectContext.Magic] = MagicIds(),
        [EffectContext.Ritual] = MagicIds(),
        // 0x26AB80 Ta_IsActiveTrapB; 0x26AC90 Ta_GetActiveTrapBUnit
        [EffectContext.TrapFullRange] = Ids(EffectId.ReversePowerups, EffectId.DenyTraps, EffectId.DenyRitual, EffectId.WhiteHole,
            EffectId.DenyRevive, EffectId.AntiRaigeki, EffectId.MirrorWall, EffectId.NegateAttack, EffectId.Destruction,
            EffectId.DenyMagicAndRitual, EffectId.FakeTrap, EffectId.GorgonsEye, EffectId.ShiftPosition, EffectId.StopAttackMove,
            EffectId.TurnHealIntoDamage, EffectId.ReflectSpellDamage),
    };

    // 0x263930 Ta_Manage_ActEfc; 0x252EC0 Ta_Do_Magic
    static readonly HashSet<EffectId> flipBridgeIds = Ids(EffectId.RevealHand, EffectId.MagicalNeutralizingForceField,
        EffectId.SwapAllAttackAndDefense, EffectId.BuffDP, EffectId.StealSP, EffectId.EarthshakerEffect, EffectId.MagicalLab,
        EffectId.FlipAndSpellbind);

    public static bool UnifiedEffectsApplied { get; set; }

    static readonly Dictionary<(EffectContext, EffectId), string> caveats = new Dictionary<(EffectContext, EffectId), string> {
        [(EffectContext.Magic, EffectId.Destruction)] =
            "Destruction with Data Upper 0x12 (row/column) only works on Raigeki and Harpie's Feather Duster; on other cards it fizzles.",
        [(EffectContext.MonsterNature, EffectId.MimicDeckLeaderStats)] =
            "Effect 0x52 is never read. Only Shapesnatch copies the leader's stats, hardcoded by card number in Ta_GetParamOfs.",
    };

    static HashSet<EffectId> MagicIds()
    {
        return Ids(EffectId.Ritual, EffectId.EarthshakerEffect, EffectId.StealSP, EffectId.SummonAgain, EffectId.Teleport,
            EffectId.ReturnToDeck, EffectId.TransformCardKind, EffectId.ShiftPosition, EffectId.BuffDP,
            EffectId.SwapAllAttackAndDefense, EffectId.APDPBuff, EffectId.MagicalNeutralizingForceField, EffectId.RevoltOrSteal,
            EffectId.RevealTypes, EffectId.RevealHand, EffectId.Flip, EffectId.FlipAndSpellbind, EffectId.AlterLifePoints,
            EffectId.Destruction, EffectId.MagicalLab, EffectId.TerrainChange, EffectId.Revive, EffectId.SetSpellbindTimer);
    }

    static HashSet<EffectId> Ids(params EffectId[] ids)
    {
        return ids.ToHashSet();
    }

    public static EffectContext FromMonsterSlot(MonsterEffects.MonsterEffectType slot)
    {
        return slot switch {
            MonsterEffects.MonsterEffectType.Attack => EffectContext.MonsterAttack,
            MonsterEffects.MonsterEffectType.Movement => EffectContext.MonsterMovement,
            MonsterEffects.MonsterEffectType.Nature => EffectContext.MonsterNature,
            MonsterEffects.MonsterEffectType.Flip => EffectContext.MonsterFlip,
            MonsterEffects.MonsterEffectType.Destruction => EffectContext.MonsterDestruction,
            _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, null)
        };
    }

    public static EffectContext? FromSlot(EffectSlot slot)
    {
        return slot switch {
            EffectSlot.Attack => EffectContext.MonsterAttack,
            EffectSlot.Movement => EffectContext.MonsterMovement,
            EffectSlot.Nature => EffectContext.MonsterNature,
            EffectSlot.Flip => EffectContext.MonsterFlip,
            EffectSlot.Destruction => EffectContext.MonsterDestruction,
            _ => null
        };
    }

    public static EffectContext? TypeFromKind(CardKind kind)
    {
        return (kind.Id >> 5) switch {
            1 => EffectContext.Magic,
            2 => EffectContext.PowerUp,
            3 => EffectContext.TrapLimitedRange,
            4 => EffectContext.TrapFullRange,
            5 => EffectContext.Ritual,
            _ => null
        };
    }

    public static EffectSupport GetSupport(EffectContext context, Effect effect)
    {
        if (context is EffectContext.PowerUp or EffectContext.TrapLimitedRange)
        {
            return EffectSupport.NotUsedByContext;
        }
        return IsHandled(context, effect.EffectId) ? EffectSupport.Handled : EffectSupport.NotHandled;
    }

    public static bool IsHandled(EffectContext context, EffectId id)
    {
        return handled.TryGetValue(context, out HashSet<EffectId>? ids) && ids.Contains(id) || IsBridged(context, id) ||
               RunsFlipProducer(context, id) || RunsDestructionProducer(context, id);
    }

    // 0x268430 Ta_Do_StandbyPhase; 0x25EF04 Ta_Eff_033
    static bool PointlessInContext(EffectContext context, EffectId id)
    {
        return context == EffectContext.MonsterNature && id == EffectId.SummonAgain;
    }

    public static IEnumerable<EffectId> OfferedIds(EffectContext context)
    {
        if (context is EffectContext.PowerUp or EffectContext.TrapLimitedRange)
        {
            return new[] { EffectId.HardcodedByCard };
        }
        return Enum.GetValues<EffectId>().Where(id => IsHandled(context, id) && !PointlessInContext(context, id));
    }

    public readonly record struct UnifiedSemantics(bool EachStandby, bool ExcludeSelf, int StealTurns)
    {
        public static readonly UnifiedSemantics None = new(false, false, -1);
    }

    public static UnifiedSemantics GetUnifiedSemantics(Effect effect, EffectSlot slot, bool isMagic, int row)
    {
        if (!UnifiedEffectsApplied || effect.EffectId == (EffectId)0xFF)
        {
            return UnifiedSemantics.None;
        }
        EffectOverrideEntry? entry = row >= 0 && row < (isMagic ? 256 : DataAccess.MonsterEffectsTotalCount) ? EffectOverrides.Find(isMagic, row, isMagic ? 0 : (int)slot) : null;
        bool bridged = !isMagic && (IsBridged(slot, effect.EffectId) || RunsFlipProducer(slot, effect.EffectId) ||
                                    RunsDestructionProducer(slot, effect.EffectId));
        bool eachStandby = !isMagic && slot == EffectSlot.Nature &&
                           (bridged || EffectOverrides.FiresEachStandby(entry, effect.EffectId) || EffectTargets.Routes(slot, effect));
        bool excludeSelf = entry is { ExcludeSelf: true } || !isMagic && slot == EffectSlot.Destruction && bridged;
        int stealTurns = HasStealTurns(effect, slot, isMagic) ? effect.EffectDataLower & 0xFF : -1;
        return new UnifiedSemantics(eachStandby, excludeSelf, stealTurns);
    }

    public static bool HasStealTurns(Effect effect, EffectSlot slot, bool isMagic)
    {
        return UnifiedEffectsApplied && effect.EffectId == EffectId.RevoltOrSteal &&
               (isMagic || slot is EffectSlot.Attack or EffectSlot.Movement or EffectSlot.Flip or EffectSlot.Destruction);
    }

    public static bool IsBridged(EffectSlot slot, EffectId id)
    {
        return FromSlot(slot) is { } context && IsBridged(context, id);
    }

    public static bool IsBridged(EffectContext context, EffectId id)
    {
        if (!UnifiedEffectsApplied || handled.TryGetValue(context, out HashSet<EffectId>? ids) && ids.Contains(id))
        {
            return false;
        }
        return context switch {
            EffectContext.MonsterFlip => flipBridgeIds.Contains(id),
            EffectContext.MonsterDestruction or EffectContext.MonsterNature =>
                Array.IndexOf(EffectOverrides.SlotBridgeIds, id) >= 0,
            EffectContext.MonsterAttack => Array.IndexOf(EffectOverrides.AttackBridgeIds, id) >= 0,
            EffectContext.MonsterMovement => Array.IndexOf(EffectOverrides.MoveBridgeIds, id) >= 0,
            _ => false
        };
    }

    public static bool RunsFlipProducer(EffectSlot slot, EffectId id)
    {
        return FromSlot(slot) is { } context && RunsFlipProducer(context, id);
    }

    // 0x263930 Ta_Manage_ActEfc
    public static bool RunsFlipProducer(EffectContext context, EffectId id)
    {
        if (!UnifiedEffectsApplied)
        {
            return false;
        }
        EffectId[]? ids = context switch {
            EffectContext.MonsterAttack => EffectOverrides.AttackFlipProducerIds,
            EffectContext.MonsterMovement => EffectOverrides.MoveFlipProducerIds,
            EffectContext.MonsterNature => EffectOverrides.NatureFlipProducerIds,
            EffectContext.MonsterDestruction => EffectOverrides.DestructionFlipProducerIds,
            _ => null
        };
        return ids != null && Array.IndexOf(ids, id) >= 0;
    }

    public static bool RunsDestructionProducer(EffectSlot slot, EffectId id)
    {
        return FromSlot(slot) is { } context && RunsDestructionProducer(context, id);
    }

    // 0x2517D0 Ta_Manage_DestructionEfc
    public static bool RunsDestructionProducer(EffectContext context, EffectId id)
    {
        if (!UnifiedEffectsApplied)
        {
            return false;
        }
        EffectId[]? ids = context switch {
            EffectContext.MonsterAttack => EffectOverrides.AttackDestructionProducerIds,
            EffectContext.MonsterMovement => EffectOverrides.MoveDestructionProducerIds,
            EffectContext.MonsterNature => EffectOverrides.NatureDestructionProducerIds,
            EffectContext.MonsterFlip => EffectOverrides.FlipDestructionProducerIds,
            _ => null
        };
        return ids != null && Array.IndexOf(ids, id) >= 0;
    }

    public static bool ScopeSelectsProducer(EffectSlot slot, EffectId id)
    {
        return FromSlot(slot) is { } context && ScopeSelectsProducer(context, id);
    }

    public static bool ScopeSelectsProducer(EffectContext context, EffectId id)
    {
        return RunsFlipProducer(context, id) && RunsDestructionProducer(context, id);
    }

    public static EffectSlot? Producer(EffectSlot slot, Effect effect)
    {
        return FromSlot(slot) is { } context ? Producer(context, effect) : null;
    }

    // 0x2646A4 Ta_Manage_ActEfc; 0x252228 Ta_Manage_DestructionEfc
    public static EffectSlot? Producer(EffectContext context, Effect effect)
    {
        if (ScopeSelectsProducer(context, effect.EffectId))
        {
            return effect.SearchModeTargeting == SearchModeTargeting.Enemy ? EffectSlot.Destruction : EffectSlot.Flip;
        }
        if (RunsFlipProducer(context, effect.EffectId))
        {
            return EffectSlot.Flip;
        }
        return RunsDestructionProducer(context, effect.EffectId) ? EffectSlot.Destruction : null;
    }

    public static string? Warning(EffectContext context, Effect effect)
    {
        if (BitConverter.ToUInt32(effect.Bytes) == Effect.NoEffect)
        {
            return null;
        }
        if (caveats.TryGetValue((context, effect.EffectId), out string? caveat))
        {
            return caveat;
        }
        if (Producer(context, effect) != null || IsBridged(context, effect.EffectId))
        {
            return null;
        }
        switch (GetSupport(context, effect))
        {
            case EffectSupport.NotHandled:
                return $"The game does not read effect 0x{(byte)effect.EffectId:X2} in the {context} slot. It will do nothing.";
            case EffectSupport.NotUsedByContext:
                return context == EffectContext.PowerUp
                    ? "Power-ups are applied from the enchant tables by card number; the effect id does not drive them."
                    : "Limited-range traps are dispatched by card, not by effect id.";
        }
        return null;
    }
}
