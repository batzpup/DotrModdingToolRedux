namespace DotrModdingTool2IMGUI;

/// <summary>
/// Where an effect record is read by the game. Monster contexts follow the MonsterEffectType slot order.
/// </summary>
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
    /// <summary>The game reads this effect id in this context (verified in Ghidra).</summary>
    Handled,
    /// <summary>No game code reads this effect id in this context; the effect does nothing.</summary>
    NotHandled,
    /// <summary>The game does not use the effect id to decide behaviour in this context.</summary>
    NotUsedByContext
}

/// <summary>
/// Which effect ids the vanilla game acts on in each context.
/// Source: Ghidra analysis recorded in docs/unified-effects/game-internals.md.
/// </summary>
public static class EffectCapabilities
{
    static readonly Dictionary<EffectContext, HashSet<EffectId>> handled = new Dictionary<EffectContext, HashSet<EffectId>> {
        // Manage_AtkEfc -> Do_AtkEfc
        [EffectContext.MonsterAttack] = Ids(0x3F, 0x01, 0x3A, 0x0D, 0x05, 0x1B, 0x02, 0x04),
        // Ta_Do_MoveEfc, GetMoveRange, Chk_TrapA
        [EffectContext.MonsterMovement] = Ids(0x09, 0x0A, 0x02, 0x42, 0x06, 0x08, 0x4F, 0x07),
        // Ta_SearchUncType* scanners, Ta_GetParamOfs, standby/end phase handlers and other continuous checks
        [EffectContext.MonsterNature] = Ids(0x06, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x11, 0x12, 0x13, 0x17, 0x22, 0x34, 0x39, 0x3B,
            0x3D, 0x43, 0x44, 0x46, 0x47, 0x4C, 0x4D, 0x4E, 0x51, 0x53, 0x54, 0x55, 0x56, 0x58),
        // Ta_Manage_ActEfc
        [EffectContext.MonsterFlip] = Ids(0x51, 0x57, 0x0C, 0x46, 0x3C, 0x25, 0x1F, 0x24, 0x37, 0x36, 0x1E, 0x35, 0x26, 0x1A,
            0x16, 0x38, 0x04, 0x18, 0x23, 0x14, 0x0D, 0x17, 0x33, 0x13, 0x12, 0x02),
        // Ta_Manage_DestructionEfc
        [EffectContext.MonsterDestruction] = Ids(0x04, 0x1A, 0x51, 0x38, 0x41, 0x26, 0x3E, 0x14, 0x0D, 0x24, 0x17, 0x13, 0x02),
        // Ta_Do_MagicEffect
        [EffectContext.Magic] = MagicIds(),
        [EffectContext.Ritual] = MagicIds(),
        // Ta_IsActiveTrapB / Ta_GetActiveTrapBUnit
        [EffectContext.TrapFullRange] = Ids(0x2B, 0x2E, 0x11, 0x2D, 0x4C, 0x50, 0x31, 0x30, 0x04, 0x0E, 0x4B, 0x4A, 0x23, 0x2C,
            0x2A, 0x29),
    };

    /// <summary>
    /// Spell-only ids the UnifiedEffects patch sends from Ta_Manage_ActEfc to Ta_Do_Magic.
    /// Must match BRIDGED_IDS in docs/unified-effects/tools/build_flip_bridge.py.
    /// </summary>
    static readonly HashSet<EffectId> flipBridgeIds = Ids(0x1D, 0x20, 0x21, 0x22, 0x27, 0x28, 0x49);

    /// <summary>
    /// Cached state of the UnifiedEffects patch in the loaded ISO. Set where gameplay patches are read from
    /// and written to the ISO, so the editor never reads the file per frame.
    /// </summary>
    public static bool UnifiedEffectsApplied { get; set; }

    static readonly Dictionary<(EffectContext, EffectId), string> caveats = new Dictionary<(EffectContext, EffectId), string> {
        [(EffectContext.Magic, (EffectId)0x04)] =
            "Destruction with Data Upper 0x12 (row/column) only works on Raigeki and Harpie's Feather Duster; on other cards it fizzles.",
        [(EffectContext.Magic, (EffectId)0x32)] = "Ritual: the sacrifices and result are set in the Ritual tab.",
        [(EffectContext.MonsterNature, (EffectId)0x52)] =
            "Effect 0x52 is never read. Only Shapesnatch copies the leader's stats, hardcoded by card number in Ta_GetParamOfs.",
    };

    static HashSet<EffectId> MagicIds()
    {
        return Ids(0x32, 0x28, 0x27, 0x26, 0x25, 0x24, 0x36, 0x23, 0x22, 0x21, 0x12, 0x20, 0x1F, 0x1E, 0x1D, 0x18, 0x49, 0x0D,
            0x04, 0x48, 0x02, 0x14, 0x17);
    }

    static HashSet<EffectId> Ids(params byte[] ids)
    {
        return ids.Select(id => (EffectId)id).ToHashSet();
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

    /// <summary>Context of a non-monster card, or null when the card is a monster.</summary>
    public static EffectContext? FromCardKind(CardKind kind)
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
        if (handled[context].Contains(effect.EffectId) || IsBridged(context, effect))
        {
            return EffectSupport.Handled;
        }
        return EffectSupport.NotHandled;
    }

    public static bool IsBridged(EffectContext context, Effect effect)
    {
        if (!UnifiedEffectsApplied || handled[context].Contains(effect.EffectId))
        {
            return false;
        }
        return context switch {
            EffectContext.MonsterFlip => flipBridgeIds.Contains(effect.EffectId),
            EffectContext.MonsterDestruction or EffectContext.MonsterNature =>
                Array.IndexOf(EffectOverrides.SlotBridgeIds, (byte)effect.EffectId) >= 0,
            _ => false
        };
    }

    /// <summary>One-line explanation for the editor, or null when there is nothing to say.</summary>
    public static string? Describe(EffectContext context, Effect effect)
    {
        if (BitConverter.ToUInt32(effect.Bytes) == Effect.NoEffect)
        {
            return null;
        }
        if (caveats.TryGetValue((context, effect.EffectId), out string? caveat))
        {
            return caveat;
        }
        if (IsBridged(context, effect) && context == EffectContext.MonsterDestruction)
        {
            return "Resolved as a spell when this monster is destroyed (Unified Effects). It never targets itself; it can hit the monster that destroyed it.";
        }
        if (IsBridged(context, effect) && context == EffectContext.MonsterNature)
        {
            return "Resolved as a spell at the start of each of the owner's turns (Standby Phase) while this monster is face-up (Unified Effects).";
        }
        if (IsBridged(context, effect))
        {
            return "Resolved as a spell by the Unified Monster and Magic Effects patch. The monster is included in its own targets when the target settings match it.";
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
