using System.Drawing;
using System.Numerics;
using ImGuiNET;
namespace DotrModdingTool2IMGUI;

public class DestinyDrawEditorWindow : IImGuiWindow
{
    ImGuiTableFlags flags = ImGuiTableFlags.Resizable /* | ImGuiTableFlags.Reorderable */ | ImGuiTableFlags.Hideable |
                            ImGuiTableFlags.Sortable | ImGuiTableFlags.SortMulti |
                            ImGuiTableFlags.ScrollX | ImGuiTableFlags.ScrollY |
                            ImGuiTableFlags.RowBg | ImGuiTableFlags.Borders |
                            ImGuiTableFlags.NoSavedSettings /* imgui.ini prolly is too tech for end-users */ ;

    // No ScrollX/ScrollY: a scrolling table with no explicit height fills the rest of the child,
    // so its column borders ran past the last pool row. The child window scrolls instead.
    ImGuiTableFlags poolTableFlags = ImGuiTableFlags.Resizable | ImGuiTableFlags.Hideable |
                                     ImGuiTableFlags.RowBg | ImGuiTableFlags.Borders |
                                     ImGuiTableFlags.NoSavedSettings;

    const string VideoUrl = "https://www.youtube.com/watch?v=CLNU36NHis4";
    bool isExplainOpen = false;

    //TODO update to have its own or a general dropdown background or something
    Vector4 tableBgColour = UserSettings.FusionTableBgColour;
    Vector4 searchColour = UserSettings.FusionDropdownColour;

    string filter1Text = "";
    string filter2Text = "";
    string filter3Text = "";

    bool lowerFocusInput = true;
    bool higherFocusInput = true;
    bool resultFocusInput = true;

    public void Render()
    {
        if (!DataAccess.Instance.IsIsoLoaded)
        {
            ImGui.Text("Please load ISO file");
            return;
        }
        
        ImGui.PushFont(FontManager.GetFont(FontManager.FontFamily.NotoSansJP, 30));
        ImGui.BeginChild("leftSide", new Vector2(ImGui.GetContentRegionAvail().X / 10 * 6, ImGui.GetContentRegionAvail().Y));
        ImGui.Indent(ImGui.GetContentRegionAvail().X / 128);
        ImGui.Dummy(new Vector2(0, ImageHelper.DefaultImageSize.Y * 0.15f));

        //ImGui.PushFont(FontManager.GetBestFitFont("Destiny Draw Table"));
        float titleX = ImGui.GetContentRegionAvail().X / 2 - ImGui.CalcTextSize("Destiny Draw Table").X / 2f;
        if (ImGui.Button("Explain This"))
        {
            isExplainOpen = true;
            ImGui.OpenPopup("How Destiny Draw Works");
        }
        RenderExplainPopup();
        ImGui.SameLine(titleX);
        ImGui.Text("Destiny Draw Table");
        //ImGui.PopFont();

        if (ImGui.BeginTable("DestinyTable", 4, poolTableFlags))
        {
            ImGui.TableSetupColumn(String.Empty, ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.NoReorder | ImGuiTableColumnFlags.NoSort, ImGui.CalcTextSize("Slot 1    ").X);
            ImGui.TableSetupColumn("Slot 1", ImGuiTableColumnFlags.WidthStretch | ImGuiTableColumnFlags.NoReorder | ImGuiTableColumnFlags.NoSort);
            ImGui.TableSetupColumn("Slot 2", ImGuiTableColumnFlags.WidthStretch | ImGuiTableColumnFlags.NoReorder | ImGuiTableColumnFlags.NoSort);
            ImGui.TableSetupColumn("Slot 3", ImGuiTableColumnFlags.WidthStretch | ImGuiTableColumnFlags.NoReorder | ImGuiTableColumnFlags.NoSort);

            ImGui.TableHeadersRow();

            for (var i = 0; i < DestinyDrawData.DestinyCardPools.Length; i++)
            {
                var pool = DestinyDrawData.DestinyCardPools[i];
                ImGui.TableNextRow();
                
                ImGui.TableSetColumnIndex(0);
                ImGui.Text($"Pool {i + 1}");
                
                ImGui.TableSetColumnIndex(1);
                
                ImGui.PushItemWidth(-1);
                if (ImGui.BeginCombo($"##slot1_{i}", Card.cardNameList[pool[0]].Current))
                {
                    if (lowerFocusInput)
                    {
                        ImGui.SetKeyboardFocusHere();
                        lowerFocusInput = false;
                    }
                    ImGui.PushStyleColor(ImGuiCol.FrameBg, searchColour);
                    ImGui.InputText($"##searchInputLower_{i}", ref filter1Text, 64);
                    ImGui.PopStyleColor();

                    List<ModdedStringName> filteredList = Card.cardNameList
                        .Where(cardName => cardName.Current.Contains(filter1Text, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    bool anyVisible = false;
                    foreach (var cardName in filteredList)
                    {
                        int index = Array.IndexOf(Card.cardNameList, cardName);
                        bool isSelected = pool[0] == index;
                        if (ImGui.Selectable(cardName.Current, isSelected))
                        {
                            pool[0] = index;
                            filter1Text = "";
                        }
                        if (ImGui.IsItemVisible())
                        {
                            anyVisible = true;
                        }
                        if (ImGui.IsItemHovered())
                        {
                            if (UserSettings.ToggleImageTooltips)
                            {
                                ImGui.BeginTooltip();
                                ImGui.Text("Card Preview");
                                ImGui.Image(GlobalImages.Instance.OriginalCards[cardName.Default], new Vector2(128, 128));
                                ImGui.EndTooltip();
                            }
                        }
                    }
                    if (!anyVisible)
                    {
                        filter1Text = "";
                        lowerFocusInput = true;
                    }
                    ImGui.EndCombo();
                }
                if (ImGui.IsItemHovered())
                {
                    
                    GlobalImgui.RenderTooltipCardImage(Card.cardNameList[pool[0]].Default);
                }
                ImGui.Image(GlobalImages.Instance.OriginalCards[Card.cardNameList[pool[0]].Default], ImageHelper.DefaultImageSize * 0.85f);
                ImGui.PopItemWidth();
                
                ImGui.TableSetColumnIndex(2);
                
                ImGui.PushItemWidth(-1);
                if (ImGui.BeginCombo($"##slot2_{i}", Card.cardNameList[pool[1]].Current))
                {
                    if (lowerFocusInput)
                    {
                        ImGui.SetKeyboardFocusHere();
                        lowerFocusInput = false;
                    }
                    ImGui.PushStyleColor(ImGuiCol.FrameBg, searchColour);
                    ImGui.InputText($"##searchInputLower_{i}", ref filter2Text, 64);
                    ImGui.PopStyleColor();

                    List<ModdedStringName> filteredList = Card.cardNameList
                        .Where(cardName => cardName.Current.Contains(filter2Text, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    bool anyVisible = false;
                    foreach (var cardName in filteredList)
                    {
                        int index = Array.IndexOf(Card.cardNameList, cardName);
                        bool isSelected = pool[1] == index;
                        if (ImGui.Selectable(cardName.Current, isSelected))
                        {
                            pool[1] = index;
                            filter2Text = "";
                        }
                        if (ImGui.IsItemVisible())
                        {
                            anyVisible = true;
                        }
                        if (ImGui.IsItemHovered())
                        {
                            if (UserSettings.ToggleImageTooltips)
                            {
                                ImGui.BeginTooltip();
                                ImGui.Text("Card Preview");
                                ImGui.Image(GlobalImages.Instance.OriginalCards[cardName.Default], new Vector2(128, 128));
                                ImGui.EndTooltip();
                            }
                        }
                    }
                    if (!anyVisible)
                    {
                        filter2Text = "";
                        lowerFocusInput = true;
                    }
                    ImGui.EndCombo();

                }
                if (ImGui.IsItemHovered())
                {
                    GlobalImgui.RenderTooltipCardImage(Card.cardNameList[pool[1]].Default);
                }
                ImGui.Image(GlobalImages.Instance.OriginalCards[Card.cardNameList[pool[1]].Default], ImageHelper.DefaultImageSize* 0.85f);
                ImGui.PopItemWidth();
                
                ImGui.TableSetColumnIndex(3);

                ImGui.PushItemWidth(-1);
                if (ImGui.BeginCombo($"##slot3_{i}", Card.cardNameList[pool[2]].Current))
                {
                    if (lowerFocusInput)
                    {
                        ImGui.SetKeyboardFocusHere();
                        lowerFocusInput = false;
                    }
                    ImGui.PushStyleColor(ImGuiCol.FrameBg, searchColour);
                    ImGui.InputText($"##searchInputLower_{i}", ref filter3Text, 64);
                    ImGui.PopStyleColor();

                    List<ModdedStringName> filteredList = Card.cardNameList
                        .Where(cardName => cardName.Current.Contains(filter3Text, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    bool anyVisible = false;
                    foreach (var cardName in filteredList)
                    {
                        int index = Array.IndexOf(Card.cardNameList, cardName);
                        bool isSelected = pool[2] == index;
                        if (ImGui.Selectable(cardName.Current, isSelected))
                        {
                            pool[2] = index;
                            filter3Text = "";
                        }
                        if (ImGui.IsItemVisible())
                        {
                            anyVisible = true;
                        }
                        if (ImGui.IsItemHovered())
                        {
                            if (UserSettings.ToggleImageTooltips)
                            {
                                ImGui.BeginTooltip();
                                ImGui.Text("Card Preview");
                                ImGui.Image(GlobalImages.Instance.OriginalCards[cardName.Default], new Vector2(128, 128));
                                ImGui.EndTooltip();
                            }
                        }
                    }
                    if (!anyVisible)
                    {
                        filter3Text = "";
                        lowerFocusInput = true;
                    }
                    ImGui.EndCombo();
                }
                if (ImGui.IsItemHovered())
                {
                    GlobalImgui.RenderTooltipCardImage(Card.cardNameList[pool[2]].Default);
                }
                ImGui.Image(GlobalImages.Instance.OriginalCards[Card.cardNameList[pool[2]].Default], ImageHelper.DefaultImageSize* 0.85f);
                ImGui.PopItemWidth();
            }

            ImGui.EndTable();
        }

        ImGui.Unindent(ImGui.GetContentRegionAvail().X / 128);
        ImGui.EndChild();
        ImGui.SameLine();
        ImGui.BeginChild("rightSide", ImGui.GetContentRegionAvail());

        ImGui.Dummy(new Vector2(0, ImageHelper.DefaultImageSize.Y * 0.15f));
        ImGui.SetCursorPosX(ImGui.GetContentRegionAvail().X / 2f - ImGui.CalcTextSize("Leader Type Modifiers").X / 2f);
        ImGui.Text("Leader Type Modifiers");
        float rowHeight = ImGui.GetTextLineHeightWithSpacing() + ImGui.GetStyle().CellPadding.Y;
        float tableHeight = rowHeight * 24.2f + ImGui.GetStyle().CellPadding.Y * 2;
        if (ImGui.BeginTable("KindModifiers", 3, flags, new Vector2(0, tableHeight)))
        {
            ImGui.TableSetupColumn("Kind", ImGuiTableColumnFlags.WidthStretch | ImGuiTableColumnFlags.NoReorder | ImGuiTableColumnFlags.NoSort );
            ImGui.TableSetupColumn("Slot 1 Bonus", ImGuiTableColumnFlags.WidthStretch | ImGuiTableColumnFlags.NoReorder | ImGuiTableColumnFlags.NoSort);
            ImGui.TableSetupColumn("Slot 2 Bonus", ImGuiTableColumnFlags.WidthStretch | ImGuiTableColumnFlags.NoReorder | ImGuiTableColumnFlags.NoSort);
            ImGui.TableHeadersRow();
            for (int i = 0; i <= 20; i++)
            {
                CardKind.CardKindEnum type = (CardKind.CardKindEnum)i;
                ImGui.TableNextRow();
                ImGui.TableSetColumnIndex(0);
                ImGui.Text($"{type}");

                ImGui.TableSetColumnIndex(1);
                ImGui.PushItemWidth(-1);
                if (ImGui.InputInt($"##card1{i}", ref DestinyDrawData.KindModifiers[i].Slot1, 0))
                {
                    DestinyDrawData.KindModifiers[i].Slot1 = Math.Clamp(DestinyDrawData.KindModifiers[i].Slot1, DestinyDrawData.MinWeight, DestinyDrawData.MaxWeight);
                }
                ImGui.PopItemWidth();

                ImGui.TableSetColumnIndex(2);
                ImGui.PushItemWidth(-1);
                if (ImGui.InputInt($"##card2{i}", ref DestinyDrawData.KindModifiers[i].Slot2, 0))
                {
                    DestinyDrawData.KindModifiers[i].Slot2 = Math.Clamp(DestinyDrawData.KindModifiers[i].Slot2, DestinyDrawData.MinWeight, DestinyDrawData.MaxWeight);
                }
                ImGui.PopItemWidth();

            }
            ImGui.EndTable();

        }
        
        ImGui.Text("General Bonuses");

        ImGui.Text("Slot 1 "); // Tiny padding
        ImGui.SameLine();
        ImGui.Text("Slot 2 "); // Tiny padding
        
        ImGui.PushItemWidth(ImGui.CalcTextSize("10000").X);
        if (ImGui.InputInt("##Slot1Bonus", ref DestinyDrawData.GeneralSlot1Bonus, 0))
        {
            DestinyDrawData.GeneralSlot1Bonus = Math.Clamp(DestinyDrawData.GeneralSlot1Bonus, DestinyDrawData.MinWeight, DestinyDrawData.MaxWeight);
        }
        ImGui.SameLine();
        if (ImGui.InputInt("##Slot2Bonus", ref DestinyDrawData.GeneralSlot2Bonus, 0))
        {
            DestinyDrawData.GeneralSlot2Bonus = Math.Clamp(DestinyDrawData.GeneralSlot2Bonus, DestinyDrawData.MinWeight, DestinyDrawData.MaxWeight);
        }
        ImGui.PopItemWidth();

        ImGui.EndChild();
        ImGui.PopFont();
    }

    void RenderExplainPopup()
    {
        Vector2 viewportSize = ImGui.GetMainViewport().Size;
        ImGui.SetNextWindowSize(new Vector2(viewportSize.X * 0.6f, viewportSize.Y * 0.75f), ImGuiCond.Appearing);
        if (!ImGui.BeginPopupModal("How Destiny Draw Works", ref isExplainOpen))
        {
            return;
        }

        ImGui.Text("Video explanation:");
        ImGui.SameLine();
        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.4f, 0.7f, 1f, 1f));
        ImGui.Text(VideoUrl);
        ImGui.PopStyleColor();
        if (ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            Vector2 min = ImGui.GetItemRectMin();
            Vector2 max = ImGui.GetItemRectMax();
            ImGui.GetWindowDrawList().AddLine(new Vector2(min.X, max.Y), max, ImGui.GetColorU32(new Vector4(0.4f, 0.7f, 1f, 1f)));
        }
        if (ImGui.IsItemClicked())
        {
            EditorWindow.OpenUrl(VideoUrl);
        }

        ImGui.Separator();
        ImGui.Dummy(new Vector2(0, ImGui.GetStyle().ItemSpacing.Y * 2));
        if (ImGui.BeginTabBar("DestinyExplainTabs"))
        {
            if (ImGui.BeginTabItem("How the pool is selected"))
            {
                ImGui.PushTextWrapPos(0);
                RenderPoolSelectionExplanation();
                ImGui.PopTextWrapPos();
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("How the slot is selected"))
            {
                ImGui.PushTextWrapPos(0);
                RenderSlotSelectionExplanation();
                ImGui.PopTextWrapPos();
                ImGui.EndTabItem();
            }
            ImGui.EndTabBar();
        }

        ImGui.Spacing();
        if (ImGui.Button("Close"))
        {
            isExplainOpen = false;
            ImGui.CloseCurrentPopup();
        }
        ImGui.EndPopup();
    }

    // Ta_IsDestinyDraw (standby phase) decides whether a destiny draw happens,
    // TaHand_IsDestinyCondition picks the pool (1-7), Ta_GetDestinyDraw rolls the slot.
    static void RenderPoolSelectionExplanation()
    {
        ImGui.TextUnformatted(
            "A Destiny Draw can only happen once per duel. It is checked at the start of each of your turns.");

        SectionHeading("1. Can a Destiny Draw happen?");
        ColouredText(FormulaColour,
            "  - Your LP is below 1000\n" +
            "  - Your deck leader has the Destiny Draw ability\n" +
            "  - You have not had a Destiny Draw yet this duel");
        ImGui.Spacing();
        ColouredText(NoteColour,
            "Leader abilities (including Destiny Draw) are switched off while the opponent controls a monster with the " +
            "Deny Leader Abilities effect. In the vanilla game that is only Moisture Creature.");

        SectionHeading("2. Which pool is used?");
        ImGui.TextUnformatted(
            "The game checks the conditions below in order. The first one that matches decides the pool:");
        ImGui.Spacing();

        if (ImGui.BeginTable("PoolConditions", 2, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg))
        {
            ImGui.TableSetupColumn("Pool", ImGuiTableColumnFlags.WidthFixed, ImGui.CalcTextSize("Pool 6 / 7  ").X);
            ImGui.TableSetupColumn("Condition", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableHeadersRow();
            PoolConditionRow("Pool 1",
                "The strongest monster on the field is an enemy Fiend within 2 tiles of your deck leader, " +
                "and the opponent controls 3 or more Fiends.");
            PoolConditionRow("Pool 2",
                "Your deck leader is an Insect and the opponent controls 3 or more monsters with 3000-3999 ATK " +
                "that are not powered up by Forest.");
            PoolConditionRow("Pool 3",
                "More than 30 of the 49 tiles are Labyrinth, there are at least 3 monsters on the field, and the " +
                "opponent controls 3 or more Labyrinth-walking monsters (ones that can move through Labyrinth walls) " +
                "while you control none.");
            PoolConditionRow("Pool 4",
                "The strongest monster on the field is the opponent's and has more ATK than the best monster in " +
                "your hand, but the gap is less than half the opponent's LP.");
            PoolConditionRow("Pool 5",
                "The strongest monster on the field is yours and the opponent has 4 or more Traps on the field.");
            PoolConditionRow("Pool 6 / 7",
                "None of Pools 1-5 match AND your LP is below 250: a 50/50 coin flip between Pool 6 and Pool 7.");
            ImGui.EndTable();
        }
        ImGui.Spacing();
        ColouredText(FormulaColour,
            "Pools 6 / 7 need lower LP (below 250) than the Destiny Draw itself (below 1000).");
        ImGui.TextUnformatted(
            "So with 250-999 LP, a Destiny Draw only happens if one of Pools 1-5 matches. Otherwise nothing happens " +
            "and it is checked again next turn.");

        SectionHeading("3. Yugi and Seto");
        ImGui.TextUnformatted(
            "Yugi and Seto are the only opponents that can Destiny Draw. For them, below 1000 LP is enough: they skip " +
            "the Pool 1-5 conditions and the 250 LP limit, and always get Pool 6 or Pool 7.");

        SectionHeading("4. Getting the card");
        ImGui.TextUnformatted(
            "The card is given when your hand refills, into the last empty hand slot. If your hand is already full " +
            "(5 cards) nothing is drawn and the Destiny Draw stays pending until a later turn.");
        ImGui.Spacing();
        ColouredText(NoteColour, "Once the pool is chosen, see the next tab for how the card inside it is picked.");
    }

    static void PoolConditionRow(string pool, string condition)
    {
        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ColouredText(HeadingColour, pool);
        ImGui.TableSetColumnIndex(1);
        ImGui.TextUnformatted(condition);
    }

    static readonly Vector4 HeadingColour = new(1f, 0.82f, 0.35f, 1f);   // gold: section headings
    static readonly Vector4 FormulaColour = new(0.55f, 0.85f, 1f, 1f);   // light blue: formulas and rules
    static readonly Vector4 NoteColour = new(0.7f, 0.7f, 0.7f, 1f);      // grey: side notes
    static readonly Vector4 Slot1Colour = new(0.45f, 0.9f, 0.45f, 1f);   // green
    static readonly Vector4 Slot2Colour = new(1f, 0.65f, 0.3f, 1f);      // orange
    static readonly Vector4 Slot3Colour = new(1f, 0.45f, 0.45f, 1f);     // red

    static void ColouredText(Vector4 colour, string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, colour);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
    }

    static void SectionHeading(string text)
    {
        ImGui.Spacing();
        ColouredText(HeadingColour, text);
        ImGui.Separator();
        ImGui.Dummy(new Vector2(0, ImGui.GetStyle().ItemSpacing.Y * 2));
    }

    static void RenderSlotSelectionExplanation()
    {
        ImGui.TextUnformatted(
            "Each pool holds 3 cards (Slot 1, Slot 2, Slot 3). The odds are not a flat 20% / 25% / 55%: " +
            "they depend on your deck leader's type and rank.");

        SectionHeading("1. Build the Slot 1 and Slot 2 numbers");
        ColouredText(FormulaColour,
            "  Slot 1 = Leader Type Modifier (Slot 1) + Rank Bonus x 80 + General Bonus (Slot 1, vanilla 10)\n" +
            "  Slot 2 = Leader Type Modifier (Slot 2) + Rank Bonus x 40 + General Bonus (Slot 2, vanilla 20)");
        ImGui.Spacing();
        ImGui.TextUnformatted(
            "- Leader Type Modifier: from the Leader Type Modifiers table, e.g. Dragon 0 / 0, Insect 10 / 5, " +
            "Immortal -5 / -2.\n" +
            "- Rank Bonus: how many ranks your deck leader is above RADM (rank - 8). RADM or lower counts as 0.\n" +
            "- General Bonus: the flat values under General Bonuses.");

        SectionHeading("2. Roll a number from 0 to 99");
        ColouredText(Slot1Colour, "  roll below Slot 1  ->  Slot 1 card");
        ColouredText(Slot2Colour, "  roll below Slot 1 + Slot 2  ->  Slot 2 card");
        ColouredText(Slot3Colour, "  anything higher  ->  Slot 3 card");
        ImGui.Spacing();
        ImGui.TextUnformatted(
            "So Slot 1's number is its % chance, Slot 2's number is its % chance, and Slot 3 gets whatever is left.");
        ColouredText(NoteColour,
            "If Slot 1 + Slot 2 goes over 100, Slot 2 only gets what is left after Slot 1 and Slot 3 gets nothing.");

        SectionHeading("Example 1: Insect deck leader at RADM (no rank bonus)");
        RenderSlotExample("Insect", 10, 5, 0);
        ColouredText(NoteColour,
            "This is where the commonly quoted 20% / 25% / 55% comes from, but it only holds for leader types " +
            "with a 10 / 5 modifier (Insect, Thunder, Rock, Plant).");

        SectionHeading("Example 2: Dragon deck leader at RADM (no rank bonus)");
        RenderSlotExample("Dragon", 0, 0, 0);
        ColouredText(NoteColour, "A Dragon leader gets only half the Slot 1 chance of an Insect leader.");

        SectionHeading("Example 3: Dragon deck leader at VADM (1 rank above RADM)");
        RenderSlotExample("Dragon", 0, 0, 1);
        ColouredText(NoteColour,
            "Above RADM, Slot 1 is likely but not guaranteed, and Slot 3 becomes impossible.");
    }

    /// Shows how one leader's Slot 1 / Slot 2 numbers are built and which rolls give which card.
    static void RenderSlotExample(string kindName, int kindSlot1, int kindSlot2, int ranksAboveRadm)
    {
        int rank1 = ranksAboveRadm * 80;
        int rank2 = ranksAboveRadm * 40;
        int total1 = kindSlot1 + rank1 + DestinyDrawData.VanillaGeneralSlot1Bonus;
        int total2 = kindSlot2 + rank2 + DestinyDrawData.VanillaGeneralSlot2Bonus;

        // Fixed-fit columns size to their text, so wrapping must be off inside these tables or every cell
        // collapses to one character wide. NoHostExtendX keeps each table only as wide as its columns.
        ImGui.PushTextWrapPos(-1f);
        ImGuiTableFlags exampleFlags = ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg |
                                       ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoHostExtendX;
        float gap = ImGui.GetStyle().ItemSpacing.X * 6;

        ImGui.Indent();
        if (ImGui.BeginTable($"ExampleParts_{kindName}_{ranksAboveRadm}", 3, exampleFlags))
        {
            ImGui.TableSetupColumn("How it is built");
            ImGui.TableSetupColumn("Slot 1");
            ImGui.TableSetupColumn("Slot 2");
            ImGui.TableHeadersRow();
            ExampleRow($"Leader Type ({kindName})", kindSlot1.ToString(), kindSlot2.ToString());
            ExampleRow($"Rank Bonus ({ranksAboveRadm} above RADM)", $"{ranksAboveRadm} x 80 = {rank1}", $"{ranksAboveRadm} x 40 = {rank2}");
            ExampleRow("General Bonus", DestinyDrawData.VanillaGeneralSlot1Bonus.ToString(),
                DestinyDrawData.VanillaGeneralSlot2Bonus.ToString());
            ExampleRow("Total", total1.ToString(), total2.ToString());
            ImGui.EndTable();
        }

        // Cumulative thresholds on a 0..99 roll: slot 1 below total1, slot 2 below total1 + total2.
        int end1 = Math.Clamp(total1, 0, 100);
        int end2 = Math.Clamp(total1 + total2, end1, 100);
        ImGui.SameLine(0, gap);
        if (ImGui.BeginTable($"ExampleRolls_{kindName}_{ranksAboveRadm}", 3, exampleFlags))
        {
            ImGui.TableSetupColumn("Card");
            ImGui.TableSetupColumn("Roll (0-99)");
            ImGui.TableSetupColumn("Chance");
            ImGui.TableHeadersRow();
            ImGui.PushStyleColor(ImGuiCol.Text, Slot1Colour);
            ExampleRow("Slot 1", RollRange(0, end1), $"{end1}%");
            ImGui.PopStyleColor();
            ImGui.PushStyleColor(ImGuiCol.Text, Slot2Colour);
            ExampleRow("Slot 2", RollRange(end1, end2), $"{end2 - end1}%");
            ImGui.PopStyleColor();
            ImGui.PushStyleColor(ImGuiCol.Text, Slot3Colour);
            ExampleRow("Slot 3", RollRange(end2, 100), $"{100 - end2}%");
            ImGui.PopStyleColor();
            ImGui.EndTable();
        }
        ImGui.Unindent();
        ImGui.PopTextWrapPos();
        ImGui.Spacing();
    }

    static string RollRange(int start, int end)
    {
        return end > start ? $"{start} - {end - 1}" : "impossible";
    }

    static void ExampleRow(string a, string b, string c)
    {
        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ImGui.TextUnformatted(a);
        ImGui.TableSetColumnIndex(1);
        ImGui.TextUnformatted(b);
        ImGui.TableSetColumnIndex(2);
        ImGui.TextUnformatted(c);
    }

    public void Free()
    {

    }
}