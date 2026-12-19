using ImGuiNET;
using Color = System.Drawing.Color;
using ImGui = ImGuiNET.ImGui;

namespace DotrModdingTool2IMGUI;


public static class EffectOverridesEditor
{
    static readonly string[] SlotNames = { "Attack", "Movement", "Nature", "Flip", "Destruction" };

    public static void SetItemWidthFraction(float fraction = 1f)
    {
        ImGui.SetNextItemWidth(Math.Max(ImGui.GetContentRegionAvail().X * fraction, 1f));
    }

    static string IdLabel(int id)
    {
        return $"0x{id:X2} {(EffectId)id}";
    }

    public const int NoEffectId = 0xFF;
    public const string NoneLabel = "None (no effect)";

    const int StealPermanent = 255;

    public static bool DrawStealTurns(string id, Effect effect)
    {
        int turns = effect.EffectDataLower & 0xFF;
        bool permanent = turns == StealPermanent;
        bool changed = false;
        ImGui.Text("Steal turns");
        ImGui.SameLine();
        ImGui.BeginDisabled(permanent);
        SetItemWidthFraction(0.3f);
        if (ImGui.InputInt($"##StealTurns{id}", ref turns, 0))
        {
            turns = Math.Clamp(turns, 0, StealPermanent);
            changed = true;
        }
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Checkbox($"Permanent (255)##StealPerm{id}", ref permanent))
        {
            turns = permanent ? StealPermanent : 1;
            changed = true;
        }
        if (changed)
        {
            effect.EffectDataLower = (ushort)((effect.EffectDataLower & 0xFF00) | turns);
        }
        ImGui.TextColored(new System.Numerics.Vector4(0.7f, 0.7f, 0.7f, 1f),
            "0/1 = vanilla (returned at the next Standby).");
        return changed;
    }

    public static bool DrawIdCombo(string label, IEnumerable<EffectId> offered, string where, bool allowNone, ref int currentId)
    {
        bool changed = false;
        EffectId[] ids = offered.OrderBy(i => (byte)i).ToArray();
        bool currentAllowed = (allowNone && currentId == NoEffectId) || ids.Contains((EffectId)currentId);
        string preview = currentId == NoEffectId ? NoneLabel
            : currentAllowed ? IdLabel(currentId) : $"! {IdLabel(currentId)}";
        SetItemWidthFraction();
        if (ImGui.BeginCombo(label, preview))
        {
            if (!currentAllowed)
            {
                ImGui.Selectable(preview, true);
            }
            if (allowNone && ImGui.Selectable(NoneLabel, currentId == NoEffectId) && currentId != NoEffectId)
            {
                currentId = NoEffectId;
                changed = true;
            }
            foreach (EffectId id in ids)
            {
                if (ImGui.Selectable(IdLabel((byte)id), (byte)id == currentId) && (byte)id != currentId)
                {
                    currentId = (byte)id;
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }
        if (!currentAllowed)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.OrangeRed).value);
            ImGui.TextWrapped($"This id is not offered for {where}. It stays until you pick another one.");
            ImGui.PopStyleColor();
        }
        return changed;
    }

    public static bool DrawSlotIdCombo(string label, int slot, ref int currentId)
    {
        EffectContext context = EffectCapabilities.FromMonsterSlot((MonsterEffects.MonsterEffectType)slot);
        return DrawIdCombo(label, EffectCapabilities.OfferedIds(context), $"the {SlotNames[slot]} slot", true, ref currentId);
    }

    static void DrawAnimationCombo(string label, EffectOverrideEntry entry, (byte Cmd, string Name)[] choices)
    {
        string preview = entry.Animation == EffectOverrides.NoAnimation
            ? "Default animation"
            : choices.Where(c => c.Cmd == entry.Animation).Select(c => c.Name).DefaultIfEmpty($"0x{entry.Animation:X2} (not in this group)").First();
        SetItemWidthFraction(0.6f);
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

    static void DrawEntry(string title, bool isMagic, int row, EffectSlot slot, Effect effect)
    {
        (byte Cmd, string Name)[]? anims = EffectOverrides.AnimationChoices(effect.EffectId, effect.EffectDataUpper);
        bool targetsNoCard = effect.SearchMode == SearchMode.NoneCardTarget;
        bool spellSemanticsId = !isMagic && EffectOverrides.IsSpellSemanticsId(slot, effect.EffectId);
        bool spell = spellSemanticsId && !targetsNoCard && !EffectTargets.Routes(slot, effect);
        bool exclude = !isMagic && slot == EffectSlot.Flip &&
                       (spell || EffectCapabilities.GetSupport(EffectContext.MonsterFlip, effect) == EffectSupport.Handled &&
                        Array.IndexOf(EffectOverrides.FlipExcludeSelfIds, effect.EffectId) >= 0);
        bool natureBridged = !isMagic && EffectCapabilities.IsBridged(slot, effect.EffectId) && slot == EffectSlot.Nature;
        bool standbyClass = !isMagic && slot == EffectSlot.Nature && EffectCapabilities.UnifiedEffectsApplied &&
                            EffectOverrides.IsNatureStatusId(effect.EffectId);
        exclude |= natureBridged || standbyClass;
        if (anims == null && !spell && !exclude)
        {
            return;
        }
        EffectOverrideEntry? existing = EffectOverrides.Find(isMagic, row, (int)slot);
        EffectOverrideEntry entry = existing ?? new EffectOverrideEntry { IsMagic = isMagic, Row = (ushort)row, Slot = (byte)slot };
        bool tableFull = existing == null && EffectOverrides.Entries.Count >= EffectOverrides.MaxEntries;
        ImGui.Text(title);
        ImGui.PushID($"override{isMagic}{row}{slot}");
        if (tableFull)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.OrangeRed).value);
            ImGui.TextWrapped($"The override table is full ({EffectOverrides.MaxEntries}/{EffectOverrides.MaxEntries}). Clear another override first.");
            ImGui.PopStyleColor();
        }
        ImGui.BeginDisabled(tableFull);
        if (anims != null)
        {
            DrawAnimationCombo("Animation", entry, anims);
            DrawAnimationNote(entry);
        }
        if (spellSemanticsId && targetsNoCard)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Gray).value);
            ImGui.TextWrapped("Resolve as spell is not offered: this effect targets no card, so the native code runs it.");
            ImGui.PopStyleColor();
        }
        if (!isMagic && EffectTargets.Routes(slot, effect))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Gray).value);
            ImGui.TextWrapped("Runs as the spell: the native code has no version of this target (Unified Effects).");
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
            bool value = entry.FiresEachStandby;
            if (ImGui.Checkbox("Fires each Standby (one-shot at the start of the owner's turn)", ref value))
            {
                entry.FiresEachStandby = value;
            }
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Gray).value);
            ImGui.TextWrapped(value
                ? "Resolved as a spell every Standby Phase of the owner while face-up, instead of the continuous effect."
                : effect.EffectId == EffectId.SetSpellbindTimer
                    ? "One-shot at the opponent's Standby Phase, as in the vanilla game."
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
        ImGui.EndDisabled();
        ImGui.PopID();
        if (existing == null && !entry.IsDefault)
        {
            EffectOverrides.Entries.Add(entry);
        }
        else if (existing is { IsDefault: true })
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
        for (int slot = 0; slot < SlotNames.Length; slot++)
        {
            DrawEntry(SlotNames[slot], false, row, (EffectSlot)slot, Effects.MonsterEffectsList[row].Effects[slot]);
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
        DrawEntry("Animation", true, row, EffectSlot.Attack, Effects.NonMonsterEffectsList[row]);
    }
}
