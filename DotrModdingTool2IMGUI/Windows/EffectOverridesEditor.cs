using ImGuiNET;
using Color = System.Drawing.Color;
using ImGui = ImGuiNET.ImGui;

namespace DotrModdingTool2IMGUI;

/// <summary>
/// ImGui controls for the Unified Effects per-effect overrides (docs/unified-effects/phase2-design.md sections 3 to 7).
/// Everything here is shown only while the Unified Effects patch is applied.
/// </summary>
public static class EffectOverridesEditor
{
    static readonly string[] SlotNames = { "Attack", "Movement", "Nature", "Flip", "Destruction" };
    const int FlipSlot = 3;

    static string IdLabel(int id)
    {
        return $"0x{id:X2} {(EffectId)id}";
    }

    const int NatureSlot = 2;
    /// <summary>Id byte of an empty slot (the whole record is 0xFF); always allowed.</summary>
    public const int NoEffectId = 0xFF;
    const string NoneLabel = "None (no effect)";

    /// <summary>True when the slot gets an id combo instead of a number field (Nature, Flip, Destruction with the patch).</summary>
    public static bool HasIdCombo(int slot)
    {
        return EffectCapabilities.UnifiedEffectsApplied && EffectOverrides.AllowedIds(slot) != null;
    }

    /// <summary>Monster slot effect id combo (D13). Returns true when the id changed; the caller stores it.</summary>
    public static bool DrawSlotIdCombo(string label, int slot, ref int currentId)
    {
        bool changed = false;
        byte[] allowed = EffectOverrides.AllowedIds(slot)!;
        EffectContext context = EffectCapabilities.FromMonsterSlot((MonsterEffects.MonsterEffectType)slot);
        bool currentAllowed = currentId == NoEffectId || Array.IndexOf(allowed, (byte)currentId) >= 0;
        string preview = currentId == NoEffectId ? NoneLabel
            : currentAllowed ? IdLabel(currentId) : $"(current, not allowed) {IdLabel(currentId)}";
        ImGui.SetNextItemWidth(260);
        if (ImGui.BeginCombo(label, preview))
        {
            if (!currentAllowed)
            {
                ImGui.Selectable(preview, true);
            }
            if (ImGui.Selectable(NoneLabel, currentId == NoEffectId) && currentId != NoEffectId)
            {
                currentId = NoEffectId;
                changed = true;
            }
            foreach (byte id in allowed.OrderBy(i => i))
            {
                if (EffectCapabilities.GetSupport(context, new Effect(EffectBytes(id))) != EffectSupport.Handled)
                {
                    continue;
                }
                if (ImGui.Selectable(IdLabel(id), id == currentId))
                {
                    currentId = id;
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }
        if (!currentAllowed)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.OrangeRed).value);
            ImGui.TextWrapped($"This id is not offered for the {SlotNames[slot]} slot. It stays until you pick another one.");
            ImGui.PopStyleColor();
        }
        return changed;
    }

    static byte[] EffectBytes(byte id)
    {
        byte[] bytes = new byte[8];
        bytes[1] = id;
        return bytes;
    }

    static void DrawAnimationCombo(string label, EffectOverrideEntry entry, (byte Cmd, string Name)[] choices)
    {
        string preview = entry.Animation == EffectOverrides.NoAnimation
            ? "Default animation"
            : choices.Where(c => c.Cmd == entry.Animation).Select(c => c.Name).DefaultIfEmpty($"0x{entry.Animation:X2} (not in this group)").First();
        ImGui.SetNextItemWidth(260);
        if (ImGui.BeginCombo(label, preview))
        {
            if (ImGui.Selectable("Default animation", entry.Animation == EffectOverrides.NoAnimation))
            {
                entry.Animation = EffectOverrides.NoAnimation;
            }
            foreach ((byte cmd, string name) in choices)
            {
                if (ImGui.Selectable(name, entry.Animation == cmd))
                {
                    entry.Animation = cmd;
                }
            }
            ImGui.EndCombo();
        }
    }

    static void DrawAnimationNote(EffectOverrideEntry entry)
    {
        string? note = entry.Animation switch {
            0x04 => "Dark Hole also checks White Hole and Deny Traps, and deletes the targets itself.",
            0x05 => "Raigeki checks a full-range trap and Deny Traps, and animates from the source tile.",
            0x07 or 0x5A or 0x5C => "The animation handler's own checks apply.",
            _ => null
        };
        if (note != null)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Gray).value);
            ImGui.TextWrapped(note);
            ImGui.PopStyleColor();
        }
    }

    static void DrawEntry(string title, bool isMagic, int row, int slot, Effect effect)
    {
        (byte Cmd, string Name)[]? anims = EffectOverrides.AnimationChoices(effect.EffectId, effect.EffectDataUpper);
        bool battleRelative = (byte)effect.SearchMode is 0x1A or 0x3D;
        bool spell = !isMagic && slot == FlipSlot && EffectOverrides.IsSpellSemanticsId(effect.EffectId) && !battleRelative;
        bool exclude = !isMagic && slot == FlipSlot &&
                       (spell || EffectCapabilities.GetSupport(EffectContext.MonsterFlip, effect) == EffectSupport.Handled &&
                        ((byte)effect.EffectId is 0x04 or 0x1D or 0x20 or 0x21 or 0x22 or 0x27 or 0x28 or 0x49));
        bool natureBridged = !isMagic && slot == NatureSlot && EffectCapabilities.IsBridged(EffectContext.MonsterNature, effect);
        bool standbyClass = !isMagic && slot == NatureSlot && EffectCapabilities.UnifiedEffectsApplied &&
                            EffectOverrides.IsNatureStatusId(effect.EffectId);
        exclude |= natureBridged || standbyClass;
        if (anims == null && !spell && !exclude)
        {
            return;
        }
        EffectOverrideEntry entry = EffectOverrides.Find(isMagic, row, slot) ?? new EffectOverrideEntry { IsMagic = isMagic, Row = (byte)row, Slot = (byte)slot };
        ImGui.Text(title);
        ImGui.PushID($"override{isMagic}{row}{slot}");
        if (anims != null)
        {
            DrawAnimationCombo("Animation", entry, anims);
            DrawAnimationNote(entry);
        }
        if (!isMagic && slot == FlipSlot && battleRelative && EffectOverrides.IsSpellSemanticsId(effect.EffectId))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Gray).value);
            ImGui.TextWrapped("Resolve as spell is not offered: this effect targets the monster in the battle, which only the native flip code knows.");
            ImGui.PopStyleColor();
        }
        if (spell)
        {
            bool value = entry.SpellSemantics;
            if (ImGui.Checkbox("Resolve as spell (spell targeting and animation rules)", ref value))
            {
                entry.SpellSemantics = value;
            }
        }
        if (standbyClass)
        {
            bool value = entry.Class == 1;
            if (ImGui.Checkbox("Fires each Standby (one-shot at the start of the owner's turn)", ref value))
            {
                entry.Class = (byte)(value ? 1 : 0);
            }
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Gray).value);
            ImGui.TextWrapped(value
                ? "Resolved as a spell every Standby Phase of the owner while face-up, instead of the continuous effect."
                : "Continuous effect, as in the vanilla game.");
            ImGui.PopStyleColor();
        }
        if (exclude)
        {
            bool value = entry.ExcludeSelf;
            if (ImGui.Checkbox("Exclude self from targets", ref value))
            {
                entry.ExcludeSelf = value;
            }
        }
        ImGui.PopID();
        if (!entry.IsDefault && EffectOverrides.Find(isMagic, row, slot) == null)
        {
            if (EffectOverrides.Entries.Count < EffectOverrides.MaxEntries)
            {
                EffectOverrides.Entries.Add(entry);
            }
        }
        else if (entry.IsDefault)
        {
            EffectOverrides.Prune();
        }
    }

    public static void DrawMonsterOverrides(int row)
    {
        if (!EffectCapabilities.UnifiedEffectsApplied)
        {
            return;
        }
        ImGui.Separator();
        ImGui.Text($"Unified Effects overrides ({EffectOverrides.Entries.Count}/{EffectOverrides.MaxEntries} used)");
        ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Gray).value);
        ImGui.TextWrapped("Per effect row, shared by every card that uses it. Unticking the patch and saving deletes all overrides.");
        ImGui.PopStyleColor();
        for (int slot = 0; slot < 5; slot++)
        {
            DrawEntry(SlotNames[slot], false, row, slot, Effects.MonsterEffectsList[row].Effects[slot]);
        }
    }

    public static void DrawMagicOverrides(int row)
    {
        if (!EffectCapabilities.UnifiedEffectsApplied)
        {
            return;
        }
        ImGui.Separator();
        ImGui.Text($"Unified Effects overrides ({EffectOverrides.Entries.Count}/{EffectOverrides.MaxEntries} used)");
        DrawEntry("Animation", true, row, 0, Effects.NonMonsterEffectsList[row]);
    }
}
