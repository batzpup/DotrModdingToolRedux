namespace DotrModdingTool2IMGUI;

/// <summary>
/// One row of the Unified Effects override table. Layout and meaning: docs/unified-effects/phase2-design.md section 2.
/// </summary>
public class EffectOverrideEntry
{
    public bool IsMagic;
    public byte Row;
    public byte Slot;
    public byte Animation = EffectOverrides.NoAnimation;
    public bool SpellSemantics;
    public bool ExcludeSelf;
    public byte Class;

    public ushort Key => (ushort)(Row | (Slot << 8) | (IsMagic ? 0x1000 : 0));

    public bool IsDefault => Animation == EffectOverrides.NoAnimation && !SpellSemantics && !ExcludeSelf && Class == 0;

    public uint ToWord()
    {
        return Key | (uint)(Animation << 16) | (SpellSemantics ? 1u << 24 : 0) | (ExcludeSelf ? 1u << 25 : 0) | (uint)((Class & 3) << 26);
    }

    public static EffectOverrideEntry? FromWord(uint word)
    {
        if ((word & 0xE800) != 0 || (word & 0xF0000000) != 0 || (word & 0x700) > 0x400)
        {
            return null;
        }
        return new EffectOverrideEntry {
            Row = (byte)(word & 0xFF),
            Slot = (byte)((word >> 8) & 7),
            IsMagic = (word & 0x1000) != 0,
            Animation = (byte)(word >> 16),
            SpellSemantics = (word & (1u << 24)) != 0,
            ExcludeSelf = (word & (1u << 25)) != 0,
            Class = (byte)((word >> 26) & 3)
        };
    }
}

/// <summary>
/// The per-effect override table the UnifiedEffects patch reads from the SLUS extension.
/// </summary>
public static class EffectOverrides
{
    public const int RamAddress = 0x01FFCC00;
    public const int ByteSize = 1024;
    public const int MaxEntries = ByteSize / 4 - 1;
    public const byte NoAnimation = 0xFF;
    public const uint Terminator = 0xFFFFFFFF;

    public static List<EffectOverrideEntry> Entries = new List<EffectOverrideEntry>();

    /// <summary>Flip IDs that may resolve through Ta_Do_Magic (design section 4).</summary>
    public static readonly byte[] SpellSemanticsIds = { 0x04, 0x0D, 0x12, 0x24, 0x02, 0x17, 0x18, 0x1E, 0x23, 0x26, 0x36 };

    /// <summary>Flip IDs the editor offers (design section 7): 26 native flip IDs and the 7 bridged spell IDs.</summary>
    public static readonly byte[] FlipAllowedIds = {
        0x02, 0x04, 0x0C, 0x0D, 0x12, 0x13, 0x14, 0x16, 0x17, 0x18, 0x1A, 0x1E, 0x1F, 0x23, 0x24, 0x25, 0x26, 0x33, 0x35, 0x36, 0x37,
        0x38, 0x3C, 0x46, 0x51, 0x57, 0x1D, 0x20, 0x21, 0x22, 0x27, 0x28, 0x49
    };

    public static readonly (byte Cmd, string Name)[] DestroyAnimations = {
        (0x15, "Destroy (default)"), (0x04, "Dark Hole"), (0x06, "Heavy Storm"), (0x10, "Eternal Rest"), (0x11, "Stain Storm"),
        (0x12, "Exile of the Wicked"), (0x13, "Dust Tornado"), (0x14, "Cold Wave"), (0x17, "Last Day of Witch")
    };

    public static readonly (byte Cmd, string Name)[] RowColumnAnimations = {
        (0x05, "Raigeki"), (0x07, "Harpie's Feather Duster")
    };

    public static readonly (byte Cmd, string Name)[] BuffAnimations = {
        (0x1D, "Buff (default)"), (0x5A, "Rain of Mercy"), (0x5C, "Windstorm of Etaqua")
    };

    public static bool IsSpellSemanticsId(EffectId id)
    {
        return Array.IndexOf(SpellSemanticsIds, (byte)id) >= 0;
    }

    public static bool IsFlipAllowed(EffectId id)
    {
        return Array.IndexOf(FlipAllowedIds, (byte)id) >= 0;
    }

    /// <summary>
    /// Spell ids the Phase 3 bridges send to Ta_Do_Magic from the Destruction and Nature slots: every id it handles except
    /// Ritual 0x32 and Magical Lab 0x48 (D8a, Q9) and Revive 0x14 (needs a second command buffer). Must match MAGIC_IDS minus
    /// BLOCKED_IDS in docs/unified-effects/tools/build_unified_effects.py.
    /// </summary>
    public static readonly byte[] SlotBridgeIds = {
        0x02, 0x04, 0x0D, 0x12, 0x17, 0x18, 0x1D, 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x36, 0x49
    };

    /// <summary>Nature ids that are continuous in vanilla; they fire each Standby only with Class = action (NATURE_STATUS_IDS).</summary>
    public static readonly byte[] NatureStatusIds = { 0x12, 0x17, 0x22 };

    static readonly byte[] NativeDestructionIds = { 0x04, 0x1A, 0x51, 0x38, 0x41, 0x26, 0x3E, 0x14, 0x0D, 0x24, 0x17, 0x13, 0x02 };

    static readonly byte[] NativeNatureIds = {
        0x06, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x11, 0x12, 0x13, 0x17, 0x22, 0x34, 0x39, 0x3B, 0x3D, 0x43, 0x44, 0x46, 0x47, 0x4C,
        0x4D, 0x4E, 0x51, 0x53, 0x54, 0x55, 0x56, 0x58
    };

    /// <summary>Ids the editor offers for a monster slot with an id combo (D13): Nature, Flip, Destruction.</summary>
    public static byte[]? AllowedIds(int slot)
    {
        return slot switch {
            2 => NativeNatureIds.Union(SlotBridgeIds).ToArray(),
            3 => FlipAllowedIds,
            4 => NativeDestructionIds.Union(SlotBridgeIds).ToArray(),
            _ => null
        };
    }

    public static bool IsNatureStatusId(EffectId id)
    {
        return Array.IndexOf(NatureStatusIds, (byte)id) >= 0;
    }

    /// <summary>Animation choices for an effect, or null when the effect has none.</summary>
    public static (byte Cmd, string Name)[]? AnimationChoices(EffectId id, ushort extraDataUpper)
    {
        if (id == EffectId.Destruction)
        {
            return extraDataUpper == 0 ? DestroyAnimations : extraDataUpper == 0x12 ? RowColumnAnimations : null;
        }
        return (byte)id == 0x12 ? BuffAnimations : null;
    }

    public static EffectOverrideEntry? Find(bool isMagic, int row, int slot)
    {
        return Entries.FirstOrDefault(e => e.IsMagic == isMagic && e.Row == row && e.Slot == slot);
    }

    /// <summary>Returns the entry for editing; call Prune afterwards so default entries are not stored.</summary>
    public static EffectOverrideEntry GetOrCreate(bool isMagic, int row, int slot)
    {
        EffectOverrideEntry? entry = Find(isMagic, row, slot);
        if (entry == null)
        {
            entry = new EffectOverrideEntry { IsMagic = isMagic, Row = (byte)row, Slot = (byte)slot };
            Entries.Add(entry);
        }
        return entry;
    }

    public static void Prune()
    {
        Entries.RemoveAll(e => e.IsDefault);
    }

    public static byte[] ToBytes()
    {
        byte[] bytes = new byte[ByteSize];
        int count = Math.Min(Entries.Count, MaxEntries);
        for (int i = 0; i < count; i++)
        {
            BitConverter.GetBytes(Entries[i].ToWord()).CopyTo(bytes, i * 4);
        }
        BitConverter.GetBytes(Terminator).CopyTo(bytes, count * 4);
        return bytes;
    }

    /// <summary>Parses a table read from the ISO; anything that is not a valid table loads as empty.</summary>
    public static void LoadFromBytes(byte[] bytes)
    {
        Entries = new List<EffectOverrideEntry>();
        List<EffectOverrideEntry> parsed = new List<EffectOverrideEntry>();
        for (int i = 0; i < ByteSize / 4; i++)
        {
            uint word = BitConverter.ToUInt32(bytes, i * 4);
            if (word == Terminator)
            {
                Entries = parsed;
                return;
            }
            EffectOverrideEntry? entry = EffectOverrideEntry.FromWord(word);
            if (entry == null)
            {
                return;
            }
            parsed.Add(entry);
        }
    }
}
