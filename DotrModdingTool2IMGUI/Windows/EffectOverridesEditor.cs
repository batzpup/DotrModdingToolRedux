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

    /// <summary>Sets the next item's width to a fraction of the space left on the line, like the rest of the tool
    /// (GetContentRegionAvail), so it keeps its proportions at any window size or resolution.</summary>
    public static void SetItemWidthFraction(float fraction = 1f)
    {
        ImGui.SetNextItemWidth(Math.Max(ImGui.GetContentRegionAvail().X * fraction, 1f));
    }

    static string IdLabel(int id)
    {
        return $"0x{id:X2} {(EffectId)id}";
    }

    const int NatureSlot = 2;
    /// <summary>Id byte of an empty slot (the whole record is 0xFF); always allowed.</summary>
    public const int NoEffectId = 0xFF;
    public const string NoneLabel = "None (no effect)";

    const int DestructionSlot = 4;
    const int StealPermanent = 255;

    /// <summary>Steal turns live in the Extra Data lower value's low byte (UE_StealTurns). Read for every steal: Flip
    /// (native and bridged), Destruction and spells (Ta_Do_Magic). Not offered on Nature (user: not needed).</summary>
    public static bool HasStealTurns(int slot, Effect effect)
    {
        return EffectCapabilities.UnifiedEffectsApplied && slot is DestructionSlot or FlipSlot && effect.EffectId == EffectId.RevoltOrSteal;
    }

    /// <summary>Steal turns on a magic/trap table row (spells resolve through Ta_Do_Magic).</summary>
    public static bool HasMagicStealTurns(Effect effect)
    {
        return EffectCapabilities.UnifiedEffectsApplied && effect.EffectId == EffectId.RevoltOrSteal;
    }

    /// <summary>Steal turn count: 0/1 = vanilla (back at the next Standby), N = N of the stealer's turns, 255 = permanent.
    /// Keeps the high byte of the lower value. Returns true when the value changed.</summary>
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
            "0/1 = vanilla (returned at the next Standby). Destruction steals only; Flip/Nature steals stay vanilla.");
        return changed;
    }

    /// <summary>
    /// Effect id dropdown (D13) for a monster slot or a magic table row: lists only <paramref name="offered"/>, so no
    /// invalid id can be entered. A stored id outside the list (vanilla data, older mods) stays selected and is marked;
    /// it is never changed silently. Returns true when the user picked another id; the caller stores it.
    /// </summary>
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

    /// <summary>Monster slot id dropdown: ids the game runs in that slot (vanilla, plus bridged ones with the patch).</summary>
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
