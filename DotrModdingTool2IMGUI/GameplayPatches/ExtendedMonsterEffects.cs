using DotrModdingTool2IMGUI;
namespace GameplayPatches;

public class ExtendedMonsterEffects : Patch
{
    public const int StubRam = 0x01FFB530;
    public const int TableRam = 0x01FFB580;
    public const int ExtraRows = DataAccess.MonsterEffectsTotalCount - DataAccess.MonsterEffectsCount;
    public const int RowByteSize = DataAccess.EffectByteCount * DataAccess.MonsterEffectsTypeCount;
    public const int TableByteSize = ExtraRows * RowByteSize;
    const int FirstSpellCardNo = 683;

    public static bool Enabled { get; private set; }

    static int StubCode = SlusExtension.RamToIso(StubRam);
    public static int Table = SlusExtension.RamToIso(TableRam);
    // 0x1DCD70 SzDuel_InitCardInfo
    static int SzDuel_InitCardInfo_TableBase = 0x001DD078 - DataAccess.IsoSlusRamOffset;
    // 0x1E0B3C effect row lookup before SzDuel_GetUnitEffect
    static int EffectLookup_TableBase = 0x001E0B3C - DataAccess.IsoSlusRamOffset;

    static byte[] StubCodePatched = { 0x00, 0x28, 0x83, 0x2C, 0x03, 0x00, 0x60, 0x10, 0x2D, 0x00, 0x03, 0x3C, 0x08, 0x00, 0xE0, 0x03, 0xF0, 0x9D, 0x63, 0x24, 0xFF, 0x01, 0x03, 0x3C, 0x08, 0x00, 0xE0, 0x03, 0x80, 0x8D, 0x63, 0x34, 0x00, 0x28, 0x83, 0x2C, 0x03, 0x00, 0x60, 0x10, 0x2D, 0x00, 0x03, 0x3C, 0x03, 0x00, 0x00, 0x10, 0xF0, 0x9D, 0x63, 0x24, 0xFF, 0x01, 0x03, 0x3C, 0x80, 0x8D, 0x63, 0x34, 0x21, 0x18, 0x64, 0x00, 0xC0, 0x10, 0x05, 0x00, 0x08, 0x00, 0xE0, 0x03, 0x21, 0x10, 0x43, 0x00, 0x00, 0x00, 0x00, 0x00 };
    static byte[] InitCardInfoHookPatched = { 0x4C, 0xED, 0x7F, 0x0C, 0x00, 0x00, 0x00, 0x00 };
    static byte[] InitCardInfoHookVanilla = { 0x2D, 0x00, 0x03, 0x3C, 0xF0, 0x9D, 0x63, 0x24 };
    static byte[] EffectLookupHookPatched = { 0x54, 0xED, 0x7F, 0x08, 0x00, 0x00, 0x00, 0x00 };
    static byte[] EffectLookupHookVanilla = { 0x2D, 0x00, 0x03, 0x3C, 0xF0, 0x9D, 0x63, 0x24 };

    static readonly (int Site, byte[] Patched, byte[] Vanilla)[] Hooks = {
        (SzDuel_InitCardInfo_TableBase, InitCardInfoHookPatched, InitCardInfoHookVanilla),
        (EffectLookup_TableBase, EffectLookupHookPatched, EffectLookupHookVanilla),
    };

    public override bool IsApplied()
    {
        return SlusExtension.IsInstalled() &&
               dataAccess.CheckIfPatchApplied(StubCode, StubCodePatched) &&
               Hooks.All(h => dataAccess.CheckIfPatchApplied(h.Site, h.Patched));
    }

    public static List<CardConstant> CardsUsingExtendedRows()
    {
        return CardConstant.List.Take(FirstSpellCardNo)
            .Where(c => c.EffectId >= DataAccess.MonsterEffectsCount && c.EffectId != 0xFFFF).ToList();
    }

    static MonsterEffects BlankRow()
    {
        MonsterEffects row = new MonsterEffects();
        for (int slot = 0; slot < DataAccess.MonsterEffectsTypeCount; slot++)
        {
            row.Effects[slot] = new Effect(Enumerable.Repeat((byte)0xFF, DataAccess.EffectByteCount).ToArray());
        }
        return row;
    }

    public static MonsterEffects RowFromBytes(byte[] bytes, int offset)
    {
        MonsterEffects row = new MonsterEffects();
        for (int slot = 0; slot < DataAccess.MonsterEffectsTypeCount; slot++)
        {
            row.Effects[slot] = new Effect(bytes.AsSpan(offset + slot * DataAccess.EffectByteCount, DataAccess.EffectByteCount).ToArray());
        }
        return row;
    }

    public static void LoadedFromIso(bool applied)
    {
        Enabled = applied;
    }

    public static bool SetEditorRows(bool extended)
    {
        if (extended)
        {
            while (Effects.MonsterEffectsList.Count < DataAccess.MonsterEffectsTotalCount)
            {
                Effects.MonsterEffectsList.Add(BlankRow());
            }
            Enabled = true;
            return true;
        }
        List<CardConstant> users = CardsUsingExtendedRows();
        if (users.Count > 0)
        {
            EditorWindow._modalPopup.Show($"{users.Count} monster card(s) use effect rows {DataAccess.MonsterEffectsCount}-" +
                $"{DataAccess.MonsterEffectsTotalCount - 1} ({string.Join(", ", users.Take(5).Select(c => c.Name))}). " +
                "Give them another effect row first. Extended monster effects stay on.", "Extended monster effects");
            return false;
        }
        if (Effects.MonsterEffectsList.Count > DataAccess.MonsterEffectsCount)
        {
            Effects.MonsterEffectsList.RemoveRange(DataAccess.MonsterEffectsCount,
                Effects.MonsterEffectsList.Count - DataAccess.MonsterEffectsCount);
        }
        EffectOverrides.Entries.RemoveAll(e => !e.IsMagic && e.Row >= DataAccess.MonsterEffectsCount);
        Enabled = false;
        return true;
    }

    static byte[] TableBytes()
    {
        return Effects.MonsterEffectsList.Skip(DataAccess.MonsterEffectsCount).Take(ExtraRows)
            .SelectMany(row => row.Effects.SelectMany(e => e.Bytes)).ToArray();
    }

    protected override void Apply()
    {
        if (!SlusExtension.IsInstalled())
        {
            EditorWindow._modalPopup.Show("Extended monster effects needs the SLUS Extension, which is not installed. " +
                "The patch was not applied.", "SLUS extension");
            return;
        }
        SetEditorRows(true);
        dataAccess.ApplyPatch(Table, TableBytes());
        dataAccess.ApplyPatch(StubCode, StubCodePatched);
        foreach ((int site, byte[] patched, _) in Hooks)
        {
            dataAccess.ApplyPatch(site, patched);
        }
    }

    protected override void Remove()
    {
        if (!SetEditorRows(false))
        {
            return;
        }
        foreach ((int site, _, byte[] vanilla) in Hooks)
        {
            dataAccess.ApplyPatch(site, vanilla);
        }
        if (SlusExtension.IsInstalled())
        {
            dataAccess.ApplyPatch(StubCode, new byte[TableRam - StubRam + TableByteSize]);
        }
    }
}
