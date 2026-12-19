namespace DotrModdingTool2IMGUI;


public class EffectOverrideEntry
{
    public bool IsMagic;
    public ushort Row;
    public byte Slot;
    public byte Animation = EffectOverrides.NoAnimation;
    public bool SpellSemantics;
    public bool ExcludeSelf;
    public byte Class;
    public bool EngineTargets;
    public bool ThresholdInLower;

    public bool FiresEachStandby
    {
        get => Class == 1;
        set => Class = (byte)(value ? 1 : 0);
    }

    public ushort Key => (ushort)((Row & 0xFF) | (Slot << 8) | (IsMagic ? 0x1000 : 0) | ((Row >> 8) << 13));

    public bool IsDefault => Animation == EffectOverrides.NoAnimation && !SpellSemantics && !ExcludeSelf && Class == 0 && !EngineTargets && !ThresholdInLower;

    public uint ToWord()
    {
        return Key | (uint)(Animation << 16) | (SpellSemantics ? 1u << 24 : 0) | (ExcludeSelf ? 1u << 25 : 0) | (uint)((Class & 3) << 26) |
            (EngineTargets ? 1u << 28 : 0) | (ThresholdInLower ? 1u << 29 : 0);
    }

    public static EffectOverrideEntry? FromWord(uint word)
    {
        if ((word & 0x8800) != 0 || (word & 0xC0000000) != 0 || (word & 0x700) > 0x400 || ((word & 0x1000) != 0 && (word & 0x6000) != 0))
        {
            return null;
        }
        int row = (int)(word & 0xFF) | (int)((word >> 13) & 3) << 8;
        if (row >= DataAccess.MonsterEffectsTotalCount)
        {
            return null;
        }
        return new EffectOverrideEntry {
            Row = (ushort)row,
            Slot = (byte)((word >> 8) & 7),
            IsMagic = (word & 0x1000) != 0,
            Animation = (byte)(word >> 16),
            SpellSemantics = (word & (1u << 24)) != 0,
            ExcludeSelf = (word & (1u << 25)) != 0,
            Class = (byte)((word >> 26) & 3),
            EngineTargets = (word & (1u << 28)) != 0,
            ThresholdInLower = (word & (1u << 29)) != 0
        };
    }
}

public static class EffectOverrides
{
    public const int RamAddress = 0x01FFCC00;
    public const int ByteSize = 1024;
    public const int MaxEntries = ByteSize / 4 - 1;
    public const byte NoAnimation = 0xFF;
    public const uint Terminator = 0xFFFFFFFF;

    public static List<EffectOverrideEntry> Entries = new List<EffectOverrideEntry>();

    // 0x263930 Ta_Manage_ActEfc
    public static readonly EffectId[] SpellSemanticsIds = {
        EffectId.Destruction, EffectId.AlterLifePoints, EffectId.APDPBuff, EffectId.ReturnToDeck, EffectId.TerrainChange,
        EffectId.SetSpellbindTimer, EffectId.Flip, EffectId.RevealTypes, EffectId.ShiftPosition, EffectId.SummonAgain,
        EffectId.TransformCardKind, EffectId.Revive, EffectId.Teleport
    };

    // 0x2517D0 Ta_Manage_DestructionEfc
    public static readonly EffectId[] DestructionSpellSemanticsIds = {
        EffectId.TerrainChange, EffectId.Destruction, EffectId.AlterLifePoints, EffectId.Revive, EffectId.SetSpellbindTimer,
        EffectId.ReturnToDeck, EffectId.SummonAgain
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

    public static bool IsSpellSemanticsId(EffectSlot slot, EffectId id)
    {
        return slot switch {
            EffectSlot.Flip => Array.IndexOf(SpellSemanticsIds, id) >= 0,
            EffectSlot.Destruction => Array.IndexOf(DestructionSpellSemanticsIds, id) >= 0,
            _ => false
        };
    }

    public static bool HasSpellSemantics(EffectOverrideEntry? entry, EffectSlot slot, EffectId id)
    {
        return entry is { SpellSemantics: true } && IsSpellSemanticsId(slot, id);
    }

    public static bool FiresEachStandby(EffectOverrideEntry? entry, EffectId id)
    {
        return entry is { FiresEachStandby: true } && IsNatureStatusId(id);
    }

    // 0x252EC0 Ta_Do_Magic
    public static readonly EffectId[] SlotBridgeIds = {
        EffectId.TerrainChange, EffectId.Destruction, EffectId.AlterLifePoints, EffectId.APDPBuff, EffectId.Revive,
        EffectId.SetSpellbindTimer, EffectId.Flip, EffectId.RevealHand, EffectId.RevealTypes, EffectId.RevoltOrSteal,
        EffectId.MagicalNeutralizingForceField, EffectId.SwapAllAttackAndDefense, EffectId.BuffDP, EffectId.ShiftPosition,
        EffectId.ReturnToDeck, EffectId.Teleport, EffectId.SummonAgain, EffectId.StealSP, EffectId.EarthshakerEffect,
        EffectId.TransformCardKind, EffectId.MagicalLab, EffectId.FlipAndSpellbind
    };

    // 0x252EC0 Ta_Do_Magic
    public static readonly EffectId[] AttackBridgeIds = {
        EffectId.APDPBuff, EffectId.Revive, EffectId.SetSpellbindTimer, EffectId.Flip, EffectId.RevealHand, EffectId.RevealTypes,
        EffectId.RevoltOrSteal, EffectId.MagicalNeutralizingForceField, EffectId.SwapAllAttackAndDefense, EffectId.BuffDP,
        EffectId.ShiftPosition, EffectId.ReturnToDeck, EffectId.Teleport, EffectId.SummonAgain, EffectId.StealSP,
        EffectId.EarthshakerEffect, EffectId.TransformCardKind, EffectId.MagicalLab, EffectId.FlipAndSpellbind
    };

    // 0x252EC0 Ta_Do_Magic
    public static readonly EffectId[] MoveBridgeIds = {
        EffectId.Destruction, EffectId.AlterLifePoints, EffectId.APDPBuff, EffectId.Revive, EffectId.SetSpellbindTimer,
        EffectId.Flip, EffectId.RevealHand, EffectId.RevealTypes, EffectId.RevoltOrSteal, EffectId.MagicalNeutralizingForceField,
        EffectId.SwapAllAttackAndDefense, EffectId.BuffDP, EffectId.ShiftPosition, EffectId.ReturnToDeck, EffectId.Teleport,
        EffectId.SummonAgain, EffectId.StealSP, EffectId.EarthshakerEffect, EffectId.TransformCardKind, EffectId.MagicalLab,
        EffectId.FlipAndSpellbind
    };

    // 0x263930 Ta_Manage_ActEfc
    public static readonly EffectId[] AttackFlipProducerIds = {
        EffectId.TimeWizard, EffectId.TeleportOther, EffectId.DiscardHands, EffectId.GrowStatsToValue,
        EffectId.TransformCardAttribute, EffectId.BuffAttackBasedOnTarget, EffectId.SummonCopyOfCard,
        EffectId.SetSummoningPower
    };

    // 0x263930 Ta_Manage_ActEfc
    public static readonly EffectId[] MoveFlipProducerIds = {
        EffectId.TimeWizard, EffectId.TeleportOther, EffectId.DiscardHands, EffectId.GrowStatsToValue,
        EffectId.TransformCardAttribute, EffectId.BuffAttackBasedOnTarget, EffectId.SummonCopyOfCard,
        EffectId.SetSummoningPower
    };

    // 0x263930 Ta_Manage_ActEfc
    public static readonly EffectId[] NatureFlipProducerIds = {
        EffectId.TimeWizard, EffectId.TeleportOther, EffectId.DiscardHands, EffectId.GrowStatsToValue,
        EffectId.TransformCardAttribute, EffectId.BuffAttackBasedOnTarget, EffectId.SummonCopyOfCard,
        EffectId.SetSummoningPower
    };

    // 0x263930 Ta_Manage_ActEfc; 0x263180 Ta_Eff_064
    public static readonly EffectId[] DestructionFlipProducerIds = {
        EffectId.TimeWizard, EffectId.TeleportOther, EffectId.DiscardHands, EffectId.TransformCardAttribute
    };

    // 0x2517D0 Ta_Manage_DestructionEfc
    public static readonly EffectId[] AttackDestructionProducerIds = {
        EffectId.ReviveHighestAttackForCost, EffectId.BuffMonsterBy1kFor1kLP, EffectId.SetSummoningPower
    };

    // 0x2517D0 Ta_Manage_DestructionEfc
    public static readonly EffectId[] MoveDestructionProducerIds = {
        EffectId.ReviveHighestAttackForCost, EffectId.BuffMonsterBy1kFor1kLP, EffectId.SetSummoningPower
    };

    // 0x2517D0 Ta_Manage_DestructionEfc
    public static readonly EffectId[] NatureDestructionProducerIds = {
        EffectId.ReviveHighestAttackForCost, EffectId.BuffMonsterBy1kFor1kLP, EffectId.SetSummoningPower
    };

    // 0x2517D0 Ta_Manage_DestructionEfc
    public static readonly EffectId[] FlipDestructionProducerIds = {
        EffectId.ReviveHighestAttackForCost, EffectId.BuffMonsterBy1kFor1kLP
    };

    public static readonly EffectId[] FlipExcludeSelfIds = {
        EffectId.Destruction, EffectId.RevealHand, EffectId.MagicalNeutralizingForceField, EffectId.SwapAllAttackAndDefense,
        EffectId.BuffDP, EffectId.StealSP, EffectId.EarthshakerEffect, EffectId.FlipAndSpellbind
    };

    public static readonly EffectId[] NatureStatusIds = {
        EffectId.APDPBuff, EffectId.SetSpellbindTimer, EffectId.BuffDP
    };

    public static bool IsNatureStatusId(EffectId id)
    {
        return Array.IndexOf(NatureStatusIds, id) >= 0;
    }

    public static (byte Cmd, string Name)[]? AnimationChoices(EffectId id, ushort extraDataUpper)
    {
        if (id == EffectId.Destruction)
        {
            return extraDataUpper == 0 ? DestroyAnimations : extraDataUpper == 0x12 ? RowColumnAnimations : null;
        }
        return id == EffectId.APDPBuff ? BuffAnimations : null;
    }

    public static EffectOverrideEntry? Find(bool isMagic, int row, int slot)
    {
        return Entries.FirstOrDefault(e => e.IsMagic == isMagic && e.Row == row && e.Slot == slot);
    }

    public static EffectOverrideEntry GetOrCreate(bool isMagic, int row, int slot)
    {
        EffectOverrideEntry? entry = Find(isMagic, row, slot);
        if (entry == null)
        {
            entry = new EffectOverrideEntry { IsMagic = isMagic, Row = (ushort)row, Slot = (byte)slot };
            Entries.Add(entry);
        }
        return entry;
    }

    public static void SyncEngineBits()
    {
        foreach (EffectOverrideEntry e in Entries)
        {
            e.EngineTargets = e.ThresholdInLower = false;
        }
        for (int row = 0; row < Effects.MonsterEffectsList.Count && row < DataAccess.MonsterEffectsTotalCount; row++)
        {
            Effect[] slots = Effects.MonsterEffectsList[row].Effects;
            for (int slot = 0; slot < slots.Length && slot <= (int)EffectSlot.Destruction; slot++)
            {
                SetEngineBits(false, row, slot, (EffectSlot)slot, slots[slot]);
            }
        }
        for (int row = 0; row < Effects.NonMonsterEffectsList.Count && row < 256; row++)
        {
            SetEngineBits(true, row, 0, EffectTargets.MagicRowSlot(row), Effects.NonMonsterEffectsList[row]);
        }
        Prune();
    }

    static void SetEngineBits(bool isMagic, int row, int slot, EffectSlot effectSlot, Effect effect)
    {
        if (!EffectTargets.NeedsEngine(effectSlot, effect))
        {
            return;
        }
        if (Find(isMagic, row, slot) == null && Entries.Count >= MaxEntries)
        {
            return;
        }
        EffectOverrideEntry entry = GetOrCreate(isMagic, row, slot);
        entry.EngineTargets = true;
        entry.ThresholdInLower = EffectTargets.ThresholdInLower(effect.EffectId);
    }

    public static void Prune()
    {
        Entries.RemoveAll(e => e.IsDefault);
    }

    public static byte[] ToBytes()
    {
        SyncEngineBits();
        byte[] bytes = new byte[ByteSize];
        int count = Math.Min(Entries.Count, MaxEntries);
        for (int i = 0; i < count; i++)
        {
            BitConverter.GetBytes(Entries[i].ToWord()).CopyTo(bytes, i * 4);
        }
        BitConverter.GetBytes(Terminator).CopyTo(bytes, count * 4);
        return bytes;
    }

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
