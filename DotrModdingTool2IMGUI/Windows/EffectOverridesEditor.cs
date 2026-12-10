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

    /// <summary>Flip effect id combo (D13). Returns true when the id changed; the caller stores it.</summary>
    public static bool DrawFlipIdCombo(string label, ref int currentId)
    {
        bool changed = false;
        bool currentAllowed = EffectOverrides.IsFlipAllowed((EffectId)currentId);
        string preview = currentAllowed ? IdLabel(currentId) : $"(current, not allowed) {IdLabel(currentId)}";
        ImGui.SetNextItemWidth(260);
        if (ImGui.BeginCombo(label, preview))
        {
            if (!currentAllowed)
            {
                ImGui.Selectable(preview, true);
            }
            foreach (byte id in EffectOverrides.FlipAllowedIds.OrderBy(i => i))
            {
                if (EffectCapabilities.GetSupport(EffectContext.MonsterFlip, new Effect(EffectBytes(id))) != EffectSupport.Handled)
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
            ImGui.TextWrapped("This id is not offered for the Flip slot. It stays until you pick another one.");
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
