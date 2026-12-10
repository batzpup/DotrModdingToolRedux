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
        return IsHandled(context, effect.EffectId) ? EffectSupport.Handled : EffectSupport.NotHandled;
    }

    /// <summary>The game (vanilla, or with the applied Unified Effects phases) runs this id in this context.</summary>
    public static bool IsHandled(EffectContext context, EffectId id)
    {
        return handled.TryGetValue(context, out HashSet<EffectId>? ids) && ids.Contains(id) || IsBridged(context, id);
    }

    /// <summary>
    /// D13 "allowed" filter: ids that are handled in a context but make no sense there. Empty until the user reviews
    /// a slot's list; a phase that opens a slot adds its exclusions here.
    /// </summary>
    static readonly Dictionary<EffectContext, HashSet<EffectId>> notOffered = new Dictionary<EffectContext, HashSet<EffectId>>();

    /// <summary>
    /// Ids the editor offers in its effect id dropdown for this context: handled and allowed (D13). The only list the
    /// editor uses, so it follows the patch state and every phase that widens <see cref="handled"/> or the bridges.
    /// Contexts where the game ignores the id (equip, limited traps) offer only <see cref="EffectId.HardcodedByCard"/>.
    /// </summary>
    public static IEnumerable<EffectId> OfferedIds(EffectContext context)
    {
        if (context is EffectContext.PowerUp or EffectContext.TrapLimitedRange)
        {
            return new[] { EffectId.HardcodedByCard };
        }
        notOffered.TryGetValue(context, out HashSet<EffectId>? excluded);
        return Enum.GetValues<EffectId>()
            .Where(id => IsHandled(context, id) && (excluded == null || !excluded.Contains(id)));
    }

    /// <summary>Effect ids whose handler searches units on the Field, so any unit selector makes sense.</summary>
    static readonly HashSet<EffectId> unitTargetIds = Ids(0x04, 0x12, 0x13, 0x17, 0x18, 0x1F, 0x24, 0x25, 0x36);

    /// <summary>Unit selectors: monster types, attributes, groups and stat filters. Not the special keys (LP selectors,
    /// graveyard, leader type, per-card multiplier, no-unit) and not the modes with no handler.</summary>
    static readonly byte[] unitModes = Enumerable.Range(0x00, 0x23).Select(i => (byte)i)
        .Concat(new byte[] { 0x24, 0x25, 0x2D, 0x30, 0x31, 0x33, 0x34, 0x35, 0x36, 0x37, 0x39, 0x3A, 0x3B, 0x3C }).ToArray();

    /// <summary>Effect ids that act on a group (all monsters / spells / cards); vanilla uses 1D/1E/1F/34.</summary>
    static readonly HashSet<EffectId> groupTargetIds = Ids(0x1E, 0x20, 0x21, 0x22, 0x23, 0x3E, 0x41, 0x43, 0x47, 0x49, 0x4A, 0x4D, 0x53);

    static readonly byte[] groupModes = { 0x1D, 0x1E, 0x1F, 0x34 };

    /// <summary>Every other id: only the search modes the vanilla tables use with it (Session 9 tally of both tables).
    /// Most of them ignore the target entirely (0x3D = no unit, 0x1B = self).</summary>
    static readonly Dictionary<EffectId, byte[]> vanillaModes = new Dictionary<EffectId, byte[]> {
        [(EffectId)0x01] = new byte[] { 0x1A }, [(EffectId)0x02] = new byte[] { 0x3D }, [(EffectId)0x05] = new byte[] { 0x1B },
        [(EffectId)0x06] = new byte[] { 0x0F, 0x1B }, [(EffectId)0x07] = new byte[] { 0x1B }, [(EffectId)0x08] = new byte[] { 0x1B },
        [(EffectId)0x09] = new byte[] { 0x1B }, [(EffectId)0x0A] = new byte[] { 0x01 }, [(EffectId)0x0B] = new byte[] { 0x00 },
        [(EffectId)0x0C] = new byte[] { 0x1B }, [(EffectId)0x0D] = new byte[] { 0x3D, 0x32 }, [(EffectId)0x0E] = new byte[] { 0x3D, 0x29 },
        [(EffectId)0x0F] = new byte[] { 0x3D }, [(EffectId)0x11] = new byte[] { 0x3D }, [(EffectId)0x14] = new byte[] { 0x1B, 0x1D, 0x1E, 0x1F },
        [(EffectId)0x16] = new byte[] { 0x1B }, [(EffectId)0x1A] = new byte[] { 0x3D }, [(EffectId)0x1B] = new byte[] { 0x1B },
        [(EffectId)0x1D] = new byte[] { 0x3D }, [(EffectId)0x26] = new byte[] { 0x3D }, [(EffectId)0x27] = new byte[] { 0x3D },
        [(EffectId)0x28] = new byte[] { 0x3D }, [(EffectId)0x29] = new byte[] { 0x3D }, [(EffectId)0x2A] = new byte[] { 0x3D },
        [(EffectId)0x2B] = new byte[] { 0x3D }, [(EffectId)0x2C] = new byte[] { 0x3D }, [(EffectId)0x2D] = new byte[] { 0x3D },
        [(EffectId)0x2E] = new byte[] { 0x3D }, [(EffectId)0x30] = new byte[] { 0x3D }, [(EffectId)0x31] = new byte[] { 0x3D },
        [(EffectId)0x32] = new byte[] { 0x1C }, [(EffectId)0x33] = new byte[] { 0x37 }, [(EffectId)0x34] = new byte[] { 0x2A },
        [(EffectId)0x35] = new byte[] { 0x22, 0x2E, 0x2F, 0x38 }, [(EffectId)0x37] = new byte[] { 0x14 }, [(EffectId)0x38] = new byte[] { 0x1C },
        [(EffectId)0x39] = new byte[] { 0x3D }, [(EffectId)0x3A] = new byte[] { 0x1A }, [(EffectId)0x3B] = new byte[] { 0x2B, 0x2C },
        [(EffectId)0x3C] = new byte[] { 0x1C }, [(EffectId)0x3D] = new byte[] { 0x3D }, [(EffectId)0x3F] = new byte[] { 0x1B },
        [(EffectId)0x42] = new byte[] { 0x1B }, [(EffectId)0x46] = new byte[] { 0x3D }, [(EffectId)0x48] = new byte[] { 0x3D },
        [(EffectId)0x4B] = new byte[] { 0x3D }, [(EffectId)0x4C] = new byte[] { 0x3D }, [(EffectId)0x4E] = new byte[] { 0x02 },
        [(EffectId)0x4F] = new byte[] { 0x1B }, [(EffectId)0x50] = new byte[] { 0x3D }, [(EffectId)0x51] = new byte[] { 0x3D },
        [(EffectId)0x52] = new byte[] { 0x3D }, [(EffectId)0x54] = new byte[] { 0x34 }, [(EffectId)0x55] = new byte[] { 0x3D },
        [(EffectId)0x56] = new byte[] { 0x3D }, [(EffectId)0x57] = new byte[] { 0x3D }, [(EffectId)0x58] = new byte[] { 0x3D },
    };

    /// <summary>
    /// Search modes the editor offers for an effect id: any unit selector for ids that search units, the group modes for
    /// group ids, otherwise the modes vanilla uses with that id. Null = not mapped (the editor offers every named mode).
    /// </summary>
    /// <summary>Scopes (side bits 0x00/0x40/0x80/0xC0) the vanilla tables use with each id, per slot: 0-4 = monster
    /// Attack/Movement/Nature/Flip/Destruction, 5 = the non-monster table (Session 10 tally of the vanilla ISO).</summary>
    static readonly Dictionary<(int Slot, int Id), byte[]> vanillaScopes = new Dictionary<(int Slot, int Id), byte[]> {
        [(0, 0x01)] = new byte[] { 0x80 }, [(0, 0x02)] = new byte[] { 0x00, 0xC0 }, [(0, 0x04)] = new byte[] { 0x80 },
        [(0, 0x05)] = new byte[] { 0x40 }, [(0, 0x0D)] = new byte[] { 0x40 }, [(0, 0x1B)] = new byte[] { 0x40, 0x80 },
        [(0, 0x3A)] = new byte[] { 0x80 }, [(0, 0x3F)] = new byte[] { 0x40 }, [(1, 0x02)] = new byte[] { 0x00 },
        [(1, 0x06)] = new byte[] { 0x40 }, [(1, 0x07)] = new byte[] { 0x40 }, [(1, 0x08)] = new byte[] { 0x40 },
        [(1, 0x09)] = new byte[] { 0x40 }, [(1, 0x0A)] = new byte[] { 0x40 }, [(1, 0x42)] = new byte[] { 0x40, 0x80 },
        [(1, 0x4F)] = new byte[] { 0x40 }, [(2, 0x06)] = new byte[] { 0xC0 }, [(2, 0x0B)] = new byte[] { 0x40 },
        [(2, 0x0C)] = new byte[] { 0x40 }, [(2, 0x0D)] = new byte[] { 0x40 }, [(2, 0x0E)] = new byte[] { 0xC0 },
        [(2, 0x0F)] = new byte[] { 0xC0 }, [(2, 0x12)] = new byte[] { 0x40, 0xC0 }, [(2, 0x13)] = new byte[] { 0xC0 },
        [(2, 0x17)] = new byte[] { 0x80, 0xC0 }, [(2, 0x22)] = new byte[] { 0x40 }, [(2, 0x34)] = new byte[] { 0xC0 },
        [(2, 0x39)] = new byte[] { 0xC0 }, [(2, 0x3B)] = new byte[] { 0xC0 }, [(2, 0x3D)] = new byte[] { 0x40 },
        [(2, 0x43)] = new byte[] { 0xC0 }, [(2, 0x46)] = new byte[] { 0xC0 }, [(2, 0x47)] = new byte[] { 0xC0 },
        [(2, 0x4D)] = new byte[] { 0x80 }, [(2, 0x4E)] = new byte[] { 0xC0 }, [(2, 0x52)] = new byte[] { 0xC0 },
        [(2, 0x53)] = new byte[] { 0xC0 }, [(2, 0x54)] = new byte[] { 0xC0 }, [(2, 0x55)] = new byte[] { 0xC0 },
        [(2, 0x56)] = new byte[] { 0x80, 0xC0 }, [(2, 0x58)] = new byte[] { 0x80 }, [(3, 0x02)] = new byte[] { 0x00, 0xC0 },
        [(3, 0x04)] = new byte[] { 0x80, 0xC0 }, [(3, 0x0C)] = new byte[] { 0x40 }, [(3, 0x0D)] = new byte[] { 0x40 },
        [(3, 0x12)] = new byte[] { 0x40, 0xC0 }, [(3, 0x13)] = new byte[] { 0x80 }, [(3, 0x14)] = new byte[] { 0x40, 0xC0 },
        [(3, 0x16)] = new byte[] { 0x40 }, [(3, 0x17)] = new byte[] { 0x40, 0x80 }, [(3, 0x18)] = new byte[] { 0x40, 0x80, 0xC0 },
        [(3, 0x1A)] = new byte[] { 0x40 }, [(3, 0x1E)] = new byte[] { 0x80 }, [(3, 0x1F)] = new byte[] { 0x80 },
        [(3, 0x23)] = new byte[] { 0xC0 }, [(3, 0x24)] = new byte[] { 0x40, 0x80 }, [(3, 0x25)] = new byte[] { 0x40, 0x80 },
        [(3, 0x26)] = new byte[] { 0x40 }, [(3, 0x33)] = new byte[] { 0xC0 }, [(3, 0x35)] = new byte[] { 0x40, 0xC0 },
        [(3, 0x36)] = new byte[] { 0x40, 0x80 }, [(3, 0x37)] = new byte[] { 0xC0 }, [(3, 0x38)] = new byte[] { 0x40 },
        [(3, 0x3C)] = new byte[] { 0x40 }, [(3, 0x46)] = new byte[] { 0xC0 }, [(3, 0x51)] = new byte[] { 0xC0 },
        [(3, 0x57)] = new byte[] { 0xC0 }, [(4, 0x02)] = new byte[] { 0xC0 }, [(4, 0x04)] = new byte[] { 0x80, 0xC0 },
        [(4, 0x0D)] = new byte[] { 0x80 }, [(4, 0x13)] = new byte[] { 0x80, 0xC0 }, [(4, 0x14)] = new byte[] { 0x40 },
        [(4, 0x17)] = new byte[] { 0x80 }, [(4, 0x1A)] = new byte[] { 0x80 }, [(4, 0x24)] = new byte[] { 0x40 },
        [(4, 0x26)] = new byte[] { 0x40 }, [(4, 0x38)] = new byte[] { 0x40 }, [(4, 0x3E)] = new byte[] { 0x40 },
        [(4, 0x41)] = new byte[] { 0x40 }, [(5, 0x00)] = new byte[] { 0x00 }, [(5, 0x02)] = new byte[] { 0xC0 },
        [(5, 0x04)] = new byte[] { 0x80, 0xC0 }, [(5, 0x0D)] = new byte[] { 0x40, 0x80 }, [(5, 0x0E)] = new byte[] { 0x80 },
        [(5, 0x11)] = new byte[] { 0x80 }, [(5, 0x12)] = new byte[] { 0xC0 }, [(5, 0x14)] = new byte[] { 0x80, 0xC0 },
        [(5, 0x17)] = new byte[] { 0xC0 }, [(5, 0x18)] = new byte[] { 0x80, 0xC0 }, [(5, 0x1D)] = new byte[] { 0x80 },
        [(5, 0x1E)] = new byte[] { 0x80 }, [(5, 0x1F)] = new byte[] { 0x80 }, [(5, 0x20)] = new byte[] { 0xC0 },
        [(5, 0x21)] = new byte[] { 0xC0 }, [(5, 0x22)] = new byte[] { 0x40 }, [(5, 0x23)] = new byte[] { 0x80 },
        [(5, 0x24)] = new byte[] { 0x40 }, [(5, 0x25)] = new byte[] { 0x40, 0xC0 }, [(5, 0x26)] = new byte[] { 0x40 },
        [(5, 0x27)] = new byte[] { 0xC0 }, [(5, 0x28)] = new byte[] { 0xC0 }, [(5, 0x29)] = new byte[] { 0xC0 },
        [(5, 0x2A)] = new byte[] { 0xC0 }, [(5, 0x2B)] = new byte[] { 0xC0 }, [(5, 0x2C)] = new byte[] { 0x80 },
        [(5, 0x2D)] = new byte[] { 0x80 }, [(5, 0x2E)] = new byte[] { 0x80 }, [(5, 0x30)] = new byte[] { 0x80 },
        [(5, 0x31)] = new byte[] { 0x80 }, [(5, 0x32)] = new byte[] { 0x40 }, [(5, 0x36)] = new byte[] { 0x40 },
        [(5, 0x48)] = new byte[] { 0xC0 }, [(5, 0x49)] = new byte[] { 0x80 }, [(5, 0x4A)] = new byte[] { 0x80 },
        [(5, 0x4B)] = new byte[] { 0x80 }, [(5, 0x4C)] = new byte[] { 0x80 }, [(5, 0x50)] = new byte[] { 0x80 },
    };

    /// <summary>Scopes the editor offers for an effect: the ones the vanilla tables use with this id in this slot (most
    /// handlers ignore the scope or only know those). An id resolved through the spell code (bridged) also gets the
    /// spell table's scopes. An id never used in the slot: all four. Alter LP (0D) has its own rules in the editor.</summary>
    public static byte[] OfferedScopes(EffectSlot slot, Effect effect)
    {
        byte[] all = { 0x00, 0x40, 0x80, 0xC0 };
        int key = slot <= EffectSlot.Destruction ? (int)slot : 5;
        int id = (byte)effect.EffectId;
        var offered = new HashSet<byte>();
        if (vanillaScopes.TryGetValue((key, id), out byte[]? own))
        {
            offered.UnionWith(own);
        }
        EffectContext? context = slot switch {
            EffectSlot.Nature => EffectContext.MonsterNature,
            EffectSlot.Flip => EffectContext.MonsterFlip,
            EffectSlot.Destruction => EffectContext.MonsterDestruction,
            _ => null
        };
        if (context is { } ctx && IsBridged(ctx, effect) && vanillaScopes.TryGetValue((5, id), out byte[]? spell))
        {
            offered.UnionWith(spell);
        }
        return offered.Count == 0 ? all : offered.OrderBy(b => b).ToArray();
    }

    public static byte[]? OfferedSearchModes(EffectId id)
    {
        if (unitTargetIds.Contains(id))
        {
            return unitModes;
        }
        if (groupTargetIds.Contains(id))
        {
            return groupModes;
        }
        return vanillaModes.TryGetValue(id, out byte[]? modes) ? modes : null;
    }

    /// <summary>What Unified Effects changes about one effect entry, for the editor notes and the text generator.
    /// All false / -1 when the patch is not applied, so vanilla text stays the same.</summary>
    public readonly record struct UeSemantics(bool Bridged, bool EachStandby, bool ExcludeSelf, bool SpellSemantics, int StealTurns);

    /// <summary>Monster entry: slot 0-4 of monster effect row <paramref name="row"/>. Magic entry: <paramref name="isMagic"/>
    /// with the non-monster row (slot ignored).</summary>
    public static UeSemantics Describe(Effect effect, EffectSlot slot, bool isMagic, int row)
    {
        if (!UnifiedEffectsApplied || effect.EffectId == (EffectId)0xFF)
        {
            return new UeSemantics(false, false, false, false, -1);
        }
        EffectOverrideEntry? entry = row is >= 0 and < 256 ? EffectOverrides.Find(isMagic, row, isMagic ? 0 : (int)slot) : null;
        EffectContext? context = isMagic ? null : slot switch {
            EffectSlot.Nature => EffectContext.MonsterNature,
            EffectSlot.Flip => EffectContext.MonsterFlip,
            EffectSlot.Destruction => EffectContext.MonsterDestruction,
            _ => null
        };
        bool bridged = context is { } ctx && IsBridged(ctx, effect);
        bool eachStandby = !isMagic && slot == EffectSlot.Nature &&
                           (bridged || EffectOverrides.IsNatureStatusId(effect.EffectId) && entry?.Class == 1);
        bool battleRelative = (byte)effect.SearchMode is 0x1A or 0x3D;
        bool spell = !isMagic && slot == EffectSlot.Flip && entry is { SpellSemantics: true } &&
                     EffectOverrides.IsSpellSemanticsId(effect.EffectId) && !battleRelative;
        // The Destruction bridge always leaves the dying monster out (forced self-exclusion)
        bool excludeSelf = entry is { ExcludeSelf: true } || !isMagic && slot == EffectSlot.Destruction && bridged;
        int stealTurns = effect.EffectId == EffectId.RevoltOrSteal && (isMagic || slot is EffectSlot.Flip or EffectSlot.Destruction)
            ? effect.EffectDataLower & 0xFF : -1;
        return new UeSemantics(bridged, eachStandby, excludeSelf, spell, stealTurns);
    }

    public static bool IsBridged(EffectContext context, Effect effect)
    {
        return IsBridged(context, effect.EffectId);
    }

    static bool IsBridged(EffectContext context, EffectId id)
    {
        if (!UnifiedEffectsApplied || handled.TryGetValue(context, out HashSet<EffectId>? ids) && ids.Contains(id))
        {
            return false;
        }
        return context switch {
            EffectContext.MonsterFlip => flipBridgeIds.Contains(id),
            EffectContext.MonsterDestruction or EffectContext.MonsterNature =>
                Array.IndexOf(EffectOverrides.SlotBridgeIds, (byte)id) >= 0,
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
