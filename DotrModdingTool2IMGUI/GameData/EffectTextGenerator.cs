using System.Text;
using Slot = DotrModdingTool2IMGUI.EffectSlot;
using Ctx = DotrModdingTool2IMGUI.EffectEntryContext;
using static DotrModdingTool2IMGUI.EffectParameterInfo;
namespace DotrModdingTool2IMGUI;


public static class EffectTextGenerator
{
    public const int LineWidth = 34;

    const int EquipToonFlag = 49;
    const int ExceptionListLimit = 4;

    static readonly string[] MonsterSlotHeaders = { "<ATTACK>", "<MOVEMENT>", "<NATURE EFFECT>", "<FLIP>", "<DESTRUCTION>" };

    static readonly Dictionary<int, string> HardcodedLimitedTraps = new() {
        { 807, "destroys a triggering monster with ATK of 1000 or less" },
        { 808, "destroys a triggering monster with ATK of 1500 or less" },
        { 809, "destroys a triggering monster with ATK of 2000 or less" },
        { 810, "destroys a triggering monster with ATK of 3000 or less" },
        { 811, "destroys a triggering monster with ATK of 4000 or less" },
        { 812, "destroys every card in the 3x3 area around the triggering enemy card" },
        { 813, "destroys a triggering enemy SPELL Card" },
    };

    static readonly Dictionary<int, string> HardcodedMonsterText = new() {
        { 54, "Awards victory to the one who brings together all four limbs and Exodia the Forbidden One!" },
        { 55, "Awards victory to the one who brings together all four limbs and Exodia the Forbidden One!" },
        { 56, "Awards victory to the one who brings together all four limbs and Exodia the Forbidden One!" },
        { 57, "Awards victory to the one who brings together all four limbs and Exodia the Forbidden One!" },
        { 58, "As Leader, summons the four limbs from your deck to adjacent Summoning Areas. Start your next turn with them face-up and not spellbound to win!" },
    };

    static readonly HashSet<SearchMode> FieldGroupModes = new() { SearchMode.Monsters, SearchMode.Spells, SearchMode.AllCards, SearchMode.MonstersWithAttackGreaterOrEqual, SearchMode.MonstersWithAttackLessOrEqual, SearchMode.Female, SearchMode.CardsInAttackPosition, SearchMode.FaceUpTraps, SearchMode.DragonsWithAttackLessOrEqual, SearchMode.MonstersWithDefenseGreaterOrEqual, SearchMode.MonstersWithDefenseLessOrEqual, SearchMode.Immortal, SearchMode.FaceDownCards };

    static readonly HashSet<EffectId> NatureWithOwnTiming = new() { EffectId.SetSpellbindTimer, EffectId.Transform, EffectId.DestroyCardAfterTimer, EffectId.PauseSpellboundTimer, EffectId.MimicDeckLeaderStats, EffectId.RemoveGraveyardAndBuff, EffectId.MoveAllCardsTowardsMe };

    public static string Generate(int cardIndex)
    {
        if (cardIndex < 0 || cardIndex >= CardConstant.List.Count)
        {
            return "~";
        }

        CardConstant card = CardConstant.List[cardIndex];
        var sections = new List<(string Header, string Body)>();

        switch (card.Kind / 32)
        {
            case 0:
                AddMonsterSections(cardIndex, card, sections);
                break;
            case 1:
                AddTableEffect(card, Slot.Magic, "<MAGIC>", sections);
                break;
            case 2:
                AddEquipSection(cardIndex, sections);
                break;
            case 3:
                AddLimitedTrapSection(cardIndex, card, sections);
                break;
            case 4:
                AddTableEffect(card, Slot.FullTrap, "<TRAP(FULL RANGE)>", sections);
                break;
            case 5:
                AddRitualSection(cardIndex, card, sections);
                break;
        }

        if (sections.Count == 0)
        {
            return "~";
        }

        return string.Join("\n", sections.Select(s => s.Header.Length > 0 ? s.Header + "\n" + Wrap(s.Body) : Wrap(s.Body)));
    }

    #region Sections

    static void AddMonsterSections(int cardIndex, CardConstant card, List<(string, string)> sections)
    {
        if (card.EffectId < Effects.MonsterEffectsList.Count)
        {
            Effect[] effects = Effects.MonsterEffectsList[card.EffectId].Effects;
            int timerTurns = TimerTurns(effects);
            for (int slot = 0; slot < MonsterSlotHeaders.Length; slot++)
            {
                Effect effect = effects[slot];
                if (IsEmpty(effect))
                {
                    continue;
                }
                if (slot == (int)Slot.Flip && effect.EffectId is EffectId.Transform or EffectId.DestroyCardAfterTimer &&
                    effects[(int)Slot.Nature].Bytes.SequenceEqual(effect.Bytes))
                {
                    continue;
                }
                sections.Add((MonsterSlotHeaders[slot], Describe(effect, (Slot)slot, false, card.EffectId, timerTurns)));
            }
        }

        if (cardIndex < MonsterEnchantData.MonsterEnchantDataList.Count)
        {
            var flags = MonsterEnchantData.MonsterEnchantDataList[cardIndex].Flags;
            var special = new List<string>();
            if (flags.Length > EquipToonFlag && flags[EquipToonFlag])
            {
                special.Add("Strong in TOON terrain!");
            }
            for (int equip = 0; equip < EnchantData.EnchantIds.Count && equip < flags.Length && equip != EquipToonFlag; equip++)
            {
                if (flags[equip] && EnchantData.EnchantIds[equip] == (byte)EnchantId.Fusion_Equips)
                {
                    string random = EnchantData.EnchantScores[equip] == (ushort)EnchantScore.Insect_Imitation ? "Randomly transforms" : "Transforms";
                    special.Add($"{random} when powered up with {CardName(Card.EquipCardStartIndex + equip)}!");
                }
            }
            if (special.Count > 0)
            {
                sections.Add(("<SPECIAL POWER UP>", string.Join(" ", special)));
            }
        }

        if (sections.Count == 0 && card.EffectId == 0xFFFF && HardcodedMonsterText.TryGetValue(cardIndex, out string? hardcoded))
        {
            sections.Add(("", hardcoded));
        }
    }

    // 0x264EE4 Ta_Manage_ActEfc
    static int TimerTurns(Effect[] effects)
    {
        Effect nature = effects[(int)Slot.Nature], flip = effects[(int)Slot.Flip];
        if (IsEmpty(nature) || IsEmpty(flip))
        {
            return -1;
        }
        return nature.EffectId == flip.EffectId && flip.EffectId is EffectId.Transform or EffectId.DestroyCardAfterTimer
            ? flip.EffectDataUpper : -1;
    }

    static string TimerPhrase(Ctx c) => c.TimerTurns < 0
        ? "once its countdown ends (only a Flip effect with the same id starts it, so without one this never happens)"
        : $"after surviving {c.TimerTurns} {Plural(c.TimerTurns, "turn")} face-up in defense position";

    static void AddTableEffect(CardConstant card, Slot slot, string header, List<(string, string)> sections)
    {
        if (card.EffectId >= Effects.NonMonsterEffectsList.Count)
        {
            return;
        }
        Effect effect = Effects.NonMonsterEffectsList[card.EffectId];
        if (!IsEmpty(effect))
        {
            sections.Add((header, Describe(effect, slot, true, card.EffectId)));
        }
    }

    static void AddLimitedTrapSection(int cardIndex, CardConstant card, List<(string, string)> sections)
    {
        if (card.EffectId >= Effects.NonMonsterEffectsList.Count)
        {
            return;
        }
        Effect effect = Effects.NonMonsterEffectsList[card.EffectId];
        if (IsEmpty(effect))
        {
            return;
        }
        var c = Ctx.From(effect, Slot.LimitedTrap);
        int lo = c.Lo;
        int hi = c.Hi;
        string body;
        bool hardcoded = IsHardcodedLimitedTrap(c, out bool spellbind);

        if (spellbind)
        {
            body = $"Disposable trap that spellbinds the triggering enemy card {Turns(hi)}";
            if (lo > 0)
            {
                body += $", and reduces its strength by {lo} points";
            }
        }
        else if (hardcoded && HardcodedLimitedTraps.TryGetValue(cardIndex, out string? threshold))
        {
            body = $"Disposable trap that {threshold}";
        }
        else if (hardcoded)
        {
            body = "Disposable trap that destroys the triggering enemy card";
        }
        else
        {
            body = "Disposable trap: " + Describe(effect, Slot.LimitedTrap);
        }
        sections.Add(("<TRAP(LIMITED RANGE)>", Finish(body)));
    }

    static void AddEquipSection(int cardIndex, List<(string, string)> sections)
    {
        int equipIndex = cardIndex - Card.EquipCardStartIndex;
        if (equipIndex < 0 || equipIndex >= EnchantData.EnchantIds.Count || equipIndex >= EnchantData.EnchantScores.Count)
        {
            return;
        }

        int enchantId = EnchantData.EnchantIds[equipIndex];
        int score = EnchantData.EnchantScores[equipIndex];
        string transformTargets = JoinList(CompatibleMonsters(equipIndex).Select(c => CardName(c.Index)).ToList());
        if (transformTargets.Length == 0)
        {
            transformTargets = "compatible monsters";
        }

        string body = (EnchantId)enchantId switch {
            EnchantId.Stat_Buff when score == (ushort)EnchantScore.Riryoku => "Halves the opponent's LP and adds the amount to the power of the equipped monster",
            EnchantId.Stat_Buff => $"Increases the power of {DescribeEquipTargets(equipIndex)} by {score} points",
            EnchantId.Fusion_Equips => (EnchantScore)score switch {
                EnchantScore.Elegant_Egotist => $"Changes {transformTargets} into Harpie Lady Sisters",
                EnchantScore.Cocoon_Of_Evolution => $"Changes {transformTargets} into Larva of Moth",
                EnchantScore.Metalmorph => $"Transforms {transformTargets} into metal monsters",
                EnchantScore.Insect_Imitation => $"Randomly transforms {transformTargets} into another monster",
                _ => $"Transforms {transformTargets}"
            },
            EnchantId.Cursebreaker => "Cancels all spellbind and power increase/decrease effects. Does not cancel terrain or Leader ability bonuses",
            EnchantId.Paralyzing_Potion => "Eternally spellbinds the equipped monster unless it is a MACHINE monster",
            _ => (EnchantScore)score switch {
                EnchantScore.Riryoku => "Halves the opponent's LP and adds the amount to the power of the equipped monster",
                EnchantScore.Multiply => "Lets Kuriboh revive in any Summoning Area space other than the one it was destroyed in",
                EnchantScore.Sword_Of_Dragon_Soul => "WARRIOR monsters automatically destroy DRAGON monsters in battle, and enemy attack effects are ineffective",
                EnchantScore.Enchanted_Javelin => "FAIRY monsters automatically destroy FIEND monsters in battle, and enemy attack effects are ineffective",
                EnchantScore.Anti_Magic_Fragrance => "PLANT monsters automatically destroy SPELLCASTER monsters in battle, and enemy attack effects are ineffective",
                EnchantScore.Crush_Card => "Strengthens monsters with ATK of 1000 or less. " + Describe(CrushCardEffect, Slot.Destruction),
                _ => $"Special power up effect {score}"
            }
        };
        sections.Add(("<POWER UP>", Finish(body)));
    }

    static void AddRitualSection(int cardIndex, CardConstant card, List<(string, string)> sections)
    {
        int result = -1;
        if (card.EffectId < Effects.NonMonsterEffectsList.Count)
        {
            Effect effect = Effects.NonMonsterEffectsList[card.EffectId];
            if (!IsEmpty(effect) && effect.Bytes[1] == (byte)EffectId.Ritual)
            {
                result = effect.EffectDataLower;
            }
            else if (!IsEmpty(effect))
            {
                AddTableEffect(card, Slot.Magic, "<RITUAL>", sections);
                return;
            }
        }

        int ritualIndex = cardIndex - RitualData.RitualCardStartIndex;
        int[]? sacrifices = RitualData.IsEditableRitual(cardIndex) ? RitualData.Sacrifices[ritualIndex] : null;
        if (result < 0 && sacrifices == null)
        {
            return;
        }

        string summon = result >= 0 ? $"summon {CardName(result)}" : "perform the ritual";
        if (sacrifices == null)
        {
            sections.Add(("<RITUAL>", Finish($"Sacrifice monsters to {summon}")));
            return;
        }

        var groups = new List<(int Sacrifice, int Count)>();
        foreach (int sacrifice in sacrifices)
        {
            if (RitualData.GetSearchMode(sacrifice) == (SearchMode)RitualData.NoneSacrifice)
            {
                continue;
            }
            int existing = groups.FindIndex(g => g.Sacrifice == sacrifice);
            if (existing >= 0)
            {
                groups[existing] = (sacrifice, groups[existing].Count + 1);
            }
            else
            {
                groups.Add((sacrifice, 1));
            }
        }

        string list = groups.Count == 0 ? "nothing" : JoinList(groups.Select(g => SacrificePhrase(g.Sacrifice, g.Count)).ToList());
        sections.Add(("<RITUAL>", Finish($"Sacrifice {list} to {summon}")));
    }

    #endregion

    #region Effect sentences

    // 0x248460 Enchant
    static Effect CrushCardEffect => new Effect(new byte[] { 0xFD, 0x02, 0x00, 0x00, 0x09, 0x00, 0x01, 0x00 });

    static string Describe(Effect effect, Slot slot, bool isMagic = false, int row = -1, int timerTurns = -1)
    {
        var semantics = EffectCapabilities.GetUnifiedSemantics(effect, slot, isMagic, row);
        var c = Ctx.From(effect, slot) with {
            ExcludeSelf = semantics.ExcludeSelf, StealTurns = semantics.StealTurns, TimerTurns = timerTurns
        };
        string sentence = Sentence(c with { Slot = c.Reader, ReadsAs = null });
        if (c.ReadsAs == Slot.Magic)
        {
            sentence = sentence.Replace("onto this card's space", "to a free space next to this card");
            sentence = FromMonster(c, sentence);
        }
        else if (slot == Slot.Magic && c.Id == EffectId.Destruction && c.Hi == (int)SearchArea.SameRowOrColumn)
        {
            // 0x25369C Ta_Do_Magic
            sentence += " (only works on Raigeki and Harpie's Feather Duster; any other card fizzles)";
        }
        string prefix = slot switch {
            Slot.Nature when semantics.EachStandby => "At the start of each of your turns while this card is face-up, ",
            Slot.Nature when !NatureWithOwnTiming.Contains(c.Id) => "While this card is face-up in defense position, ",
            Slot.Attack when c.ReadsAs != null => "Just before this card battles, ",
            Slot.Movement when c.ReadsAs != null => "After this card moves, ",
            Slot.Flip => "When flipped face-up, ",
            Slot.Destruction => "When destroyed in battle, ",
            _ => ""
        };
        return Finish(prefix.Length > 0 ? prefix + LowerFirst(sentence) : sentence);
    }

    static string FromMonster(Ctx c, string sentence)
    {
        return c.Id switch {
            EffectId.Revive when sentence.StartsWith("Select") =>
                sentence.Replace("in your Summoning Area", "next to your Leader") +
                (c.Slot == Slot.Movement ? " (only during your turn, when the move ends in an attack)" : " (only during your turn)"),
            EffectId.MagicalLab => "Swaps the terrain of a random LABYRINTH space with this card's space; this card stays, now on LABYRINTH",
            _ => sentence
        };
    }

    static string? FullTrapSentence(EffectId id)
    {
        return id switch {
            // 0x249808 Ta_FinishMove; 0x26B6C4 Ta_Eff_054_MirrorWall; 0x272330 Ta_RemoveObjFromFlagLst2
            EffectId.Destruction => "When an enemy monster finishes a move, destroys it (immune monsters are unaffected)",
            // 0x26B0E0 Ta_IsTrapBInDecideOperation; 0x275C60 Ta_Eff_071
            EffectId.ShiftPosition => "When an enemy monster in defense position acts, shifts it to attack position",
            // 0x26B004 Ta_IsTrapBInDecideOperation; 0x275C40 Ta_Eff_071
            EffectId.GorgonsEye => "When an enemy monster in defense position acts, spellbinds it permanently",
            _ => null
        };
    }

    static string Sentence(Ctx c)
    {
        string t = Target(c, true);
        string tNoArea = Target(c, false);
        int lo = c.Lo;
        int hi = c.Hi;

        if (c.Slot == Slot.FullTrap && FullTrapSentence(c.Id) is { } trap)
        {
            return trap;
        }

        if (SubrRangeMatchesNothing(c))
        {
            return "Has no effect (this target finds no cards in that area)";
        }

        switch (c.Id)
        {
            case EffectId.CancelPowerups:
                return $"Cancels all power increases and decreases of {t}";
            case EffectId.TerrainChange:
                if (c.Slot == Slot.Movement)
                {
                    // 0x24F830 Ta_Do_MoveEfc
                    return hi == 0
                        ? $"Transforms each space it enters into {TerrainName(lo)} terrain"
                        : $"After each move, transforms all spaces within a range of {hi} of its new space into {TerrainName(lo)} terrain, LABYRINTH included";
                }
                if (c.Slot == Slot.Attack)
                {
                    // 0x2622CC, 0x2622F8 Do_AtkEfc
                    string around = hi == 0 ? "the attacking monster's space" : $"all spaces within a range of {hi} of the attacking monster";
                    return $"When engaging in battle, transforms {around} into {TerrainName(lo)} terrain (LABYRINTH spaces are not changed)";
                }
                return $"Transforms {TerrainArea(hi)} into {TerrainName(lo)} terrain";
            case EffectId.Destruction:
                if (c.Slot == Slot.Attack)
                {
                    // 0x262190 Do_AtkEfc
                    string who = c.Side == 2 ? "the monster it battles" : "this card";
                    return c.Mode <= SearchMode.WindAttributeMonsters
                        ? $"If {who} is {Article(ConditionName(c.Mode))} {ConditionName(c.Mode)} monster, destroys the monster it battles"
                        : "Has no effect";
                }
                if (c.Mode == SearchMode.BattlingOpponent)
                {
                    string filter = HasTypeFilter(c) ? $" if it is {Article(KindName(hi))} {KindName(hi)} monster" : "";
                    return c.Slot == Slot.Destruction ? $"Destroys the opposing monster as well{filter}" : $"Destroys the opposing monster{filter}";
                }
                if (c.Slot == Slot.Magic)
                {
                    // 0x2535F0, 0x253750, 0x253614 Ta_Do_Magic
                    if (hi == (int)SearchArea.TenRandomSpots)
                    {
                        return "Destroys the cards on 10 random spaces";
                    }
                    if (hi is not (0 or (int)SearchArea.SameRowOrColumn))
                    {
                        return "Has no effect (spells only accept the whole Field, row and column, or 10 random spaces)";
                    }
                }
                return $"Destroys {t}";
            case EffectId.NoCombatDamage:
                return "LP damage from this card's battles is reduced to 0";
            case EffectId.IncreasedMovement:
                if (c.Slot != Slot.Nature)
                {
                    return $"Can move {lo} {Plural(lo, "space")} at a time regardless of terrain";
                }
                if (c.StatusEngine)
                {
                    return $"Gives {t} a movement bonus of {lo} {Plural(lo, "space")}";
                }
                return $"{(c.Mode == SearchMode.Thunder ? "All THUNDER monsters" : "All cards")} on the Field gain a movement bonus of {lo} {Plural(lo, "space")}";
            case EffectId.DontTriggerTraps:
                return "Can move and attack without triggering enemy TRAP(LIMITED RANGE) Cards";
            case EffectId.LabMovement:
                return "Can move into LABYRINTH terrain";
            case EffectId.TransformOnLab:
                return $"Can move into LABYRINTH terrain, and transforms into {CardName(lo)} when it does";
            case EffectId.MoveOnLabAndMakeNormal:
                return "Can move into LABYRINTH terrain, and transforms it into NORMAL terrain";
            case EffectId.GrantImmunityToSpells:
                if (c.StatusEngine)
                {
                    return $"Makes {t} immune to the effects of enemy SPELL Cards";
                }
                // 0x267700 Ta_IsResistAll
                return c.Mode == SearchMode.Dragon
                    ? "All DRAGON monsters on the Field are immune to the effects of enemy SPELL Cards"
                    : "Has no effect (the game only reads this effect with the DRAGON target)";
            case EffectId.Transform:
                return c.Slot switch {
                    Slot.Nature => $"Transforms into {CardName(lo)} {TimerPhrase(c)}",
                    Slot.Flip => $"Starts its transformation countdown ({hi} {Plural(hi, "turn")}; needs the Nature transform effect)",
                    _ => $"Transforms {(c.Mode == SearchMode.Self ? "into" : tNoArea + " into")} {CardName(lo)}"
                };
            case EffectId.AlterLifePoints:
                return LifePoints(c);
            case EffectId.DenyMagicAndRitual:
                return c.Slot is Slot.FullTrap or Slot.LimitedTrap
                    ? "Cancels an activated enemy MAGIC or RITUAL Card"
                    : "All MAGIC and RITUAL Cards are rendered ineffective";
            case EffectId.StopTrapActivation:
                return "TRAP Cards cannot be triggered";
            case EffectId.DenyRitual:
                return "Nullifies any activated RITUAL Card";
            case EffectId.APDPBuff:
                // 0x263B44 Ta_Manage_ActEfc
                string onMountain = c.Slot == Slot.Flip && hi == (int)SearchArea.Mountain && !UpperIsTargetValue(c) ? " on MOUNTAIN terrain" : "";
                return $"Increases the power of {t}{onMountain} by {lo} points";
            case EffectId.APDPReduction:
                return c.Slot == Slot.Flip
                    ? $"Reduces the power of the opposing monster by {lo} points"
                    : $"Reduces the power of {t} by {lo} points";
            case EffectId.Revive:
                return Revive(c);
            case EffectId.GrowStatsToValue:
                return $"Adopts the ATK/DEF of {ModeNoun((SearchMode)hi, 3, 0)}";
            case EffectId.SetSpellbindTimer:
                if (lo == 0)
                {
                    return $"Releases {t} from spellbind";
                }
                return c.Slot == Slot.Nature
                    ? $"At the start of each of your opponent's turns while this card is face-up in defense position, spellbinds {t} {Turns(lo)}"
                    : $"Spellbinds {t} {Turns(lo)}";
            case EffectId.Flip:
                return $"Flips {t} face-{(lo == 0 ? "down" : "up")}{UntestedNote(lo)}";
            case EffectId.SetSummoningPower:
                string spOwner = c.Slot switch { Slot.Flip => "your", Slot.Destruction => "your opponent's", _ => Owner(c.Side) };
                return $"Sets {spOwner} Summoning Power to {(lo >= 12 ? "the maximum" : lo.ToString())}";
            case EffectId.BonusVsMonsterType:
                return hi >= 0x1A ? "Has no effect" : $"{lo}-point bonus in battles against {ConditionName((SearchMode)hi)} monsters";
            case EffectId.RevealHand:
                // 0x253DE8 Ta_Do_Magic
                return "Reveals your opponent's hand for 5 seconds";
            case EffectId.RevealTypes:
                return $"Reveals the card type of {t}";
            case EffectId.RevoltOrSteal:
                // 0x253EF0 Ta_Do_Magic
                if (c.Slot == Slot.Magic && c.Mode is not (SearchMode.HighestAttackMonster or SearchMode.ChooseTarget))
                {
                    return "Has no effect (spells only take control with the highest-ATK or choose-target targets)";
                }
                return HasTypeFilter(c)
                    ? $"Takes control of the opposing monster {StealDuration(c)} if it is {Article(KindName(hi))} {KindName(hi)} monster"
                    : $"Takes control of {t} {StealDuration(c)}";
            case EffectId.MagicalNeutralizingForceField:
                return "Cancels all spellbind and power increase/decrease effects, and destroys all face-up TRAP Cards";
            case EffectId.SwapAllAttackAndDefense:
                return $"Swaps the ATK and DEF of {t}";
            case EffectId.BuffDP:
                return $"Increases the DEF of {t} by {lo} points";
            case EffectId.ShiftPosition:
                return $"Shifts {t} to {(lo == 0 ? "attack" : "defense")} position{UntestedNote(lo)}";
            case EffectId.ReturnToDeck:
                if (c.Slot == Slot.Destruction || c.Slot == Slot.Flip && c.Mode == SearchMode.Self)
                {
                    return "Returns this card to the deck, which is then reshuffled";
                }
                if (c.Slot == Slot.Flip && c.Mode != SearchMode.BattlingOpponent)
                {
                    return "Has no effect";
                }
                return $"Returns {t} to the deck, which is then reshuffled";
            case EffectId.Teleport:
                if (c.Slot == Slot.Flip)
                {
                    return hi is (int)SearchArea.EnemySummoningArea or (int)SearchArea.AllySummoningArea
                        ? $"Teleports this card to {Destination(hi)}"
                        : "Has no effect";
                }
                // 0x254638 Ta_Do_Magic
                if (hi == (int)SearchArea.DiagonalOpposite)
                {
                    return $"Swaps {tNoArea} with the Leaders";
                }
                return SingleTargetModes.Contains(c.Mode)
                    ? $"Moves {tNoArea} onto this card's space"
                    : $"Moves one of {tNoArea} (the last one found) onto this card's space";
            case EffectId.SummonAgain when c.Slot == Slot.Nature:
                return "Has no effect (every turn already starts with a card playable from the hand)";
            case EffectId.SummonAgain:
                return "If a card has already been played from the hand this turn, another card can be played";
            case EffectId.StealSP:
                return "Absorbs all of the opponent's Summoning Power";
            case EffectId.EarthshakerEffect:
                return "Randomly shifts the cards and terrain on the Field, and changes all LABYRINTH spaces to NORMAL";
            case EffectId.ReflectSpellDamage:
                return "Reverses LP damage from an opponent's direct LP attack such as Riryoku";
            case EffectId.TurnHealIntoDamage:
                return "LP recovery instead reduces the opponent's LP by the same amount";
            case EffectId.ReversePowerups:
                return "Power-ups that increase ATK and DEF are reversed into decreases";
            case EffectId.StopAttackMove:
                return "When an enemy card finishes its move in attack position, cancels its actions and ends its move";
            case EffectId.WhiteHole:
                return "Protects all your cards from being destroyed by Dark Hole";
            case EffectId.DenyTraps:
                return "Nullifies any activated TRAP Card";
            case EffectId.NegateAttack:
                return "Cancels an enemy attack against your Leader or cards";
            case EffectId.MirrorWall:
                return "Reduces the ATK of enemies that attack your Leader or cards";
            case EffectId.Ritual:
                return $"Summons {CardName(lo)}";
            case EffectId.TimeWizard:
                return $"Transforms {t} into {CardName(lo)}";
            case EffectId.BoostPowerUps:
                return hi == (int)MathOperation.Subtract
                    ? $"The effect of all Power-up Cards is weakened by {lo} points"
                    : $"The effect of all Power-up Cards is boosted by an additional {lo} points";
            case EffectId.BuffAttackBasedOnTarget:
                return BuffFromCount(c);
            case EffectId.TransformCardKind:
                return SingleTargetModes.Contains(c.Mode)
                    ? $"Transforms {t} into {Article(KindName(lo))} {KindName(lo)} monster"
                    : $"Transforms {t} into {KindName(lo)} monsters";
            case EffectId.TransformCardAttribute:
                return SingleTargetModes.Contains(c.Mode)
                    ? $"Transforms {t} into {Article(AttributeName(lo))} {AttributeName(lo)} monster"
                    : $"Transforms {t} into {AttributeName(lo)} monsters";
            case EffectId.SummonCopyOfCard:
                return $"Summons a copy of {CardName(lo)} in {Destination(hi)}";
            case EffectId.DenyRevoltOrSteal:
                return "All effects that take control of a card are rendered ineffective";
            case EffectId.DenyRevivalFromCombatDeath:
                return "Monsters destroyed in battle against this card cannot be revived";
            case EffectId.AlterLifePointRecovery:
            {
                string what = c.Mode switch {
                    SearchMode.LpRecovery => "LP recovery",
                    SearchMode.LpDamage => "LP damage",
                    _ => $"LP changes for {t}"
                };
                return hi switch {
                    (int)MathOperation.Add => $"All {what} is increased by {lo} points",
                    (int)MathOperation.Subtract => $"All {what} is reduced by {lo} points",
                    (int)MathOperation.Multiply => lo == 2 ? $"All {what} is doubled" : $"All {what} is multiplied by {lo}",
                    (int)MathOperation.Divide => lo == 2 ? $"All {what} is halved" : $"All {what} is reduced by 1/{lo}",
                    _ => $"All {what} is changed by {lo} (operation {hi})"
                };
            }
            case EffectId.TeleportOther:
                return $"Teleports an adjacent {ModeNoun(c.Mode, 3, TargetValue(c)).Replace("all ", "")} to the enemy Summoning Area";
            case EffectId.TaintedWisdom:
                return "Face-down cards' CLASS effects during battle can be identified";
            case EffectId.ReviveHighestAttackForCost:
                // 0x268AD0 Ta_Eff_058
                return $"If your LP is above {lo}, pays {lo} LP and revives monsters next to your leader into your free monster slots, each the highest-ATK monster of your Graveyard, or of your opponent's when theirs is stronger";
            case EffectId.GoddessOfWhim:
                return $"ATK/DEF randomly increases or decreases by up to {lo} points when entering battle";
            case EffectId.BuffMonsterBy1kFor1kLP:
                // 0x252008 Ta_Manage_DestructionEfc
                return $"If your LP is above {hi}, {tNoArea} gain {lo} points and your LP is reduced by {lo}";
            case EffectId.LoseLPPerSquare:
                return c.Side is 1 or 2 ? $"Each move reduces {Owner(c.Side)} LP by {lo} points" : "Has no effect";
            case EffectId.CancelMovementBonus:
                return "Cancels all increased movement effects";
            case EffectId.DestroyCardAfterTimer:
                return c.Slot == Slot.Flip
                    ? $"Starts its self-destruct countdown ({hi} {Plural(hi, "turn")}; needs the Nature self-destruct effect)"
                    : $"{Cap(TimerPhrase(c))}, destroys all cards in the surrounding area";
            case EffectId.PauseSpellboundTimer:
                return "While face-up in defense position, spellbound cards' turn counts do not go down";
            case EffectId.MagicalLab:
                // overlay ISO 0x22B88DC; 0x1E2220 SzDuel_SetField
                return "Swaps the terrain of a random LABYRINTH space with this card's space, which becomes LABYRINTH";
            case EffectId.FlipAndSpellbind:
                return $"Flips {t} face-up and spellbinds them {Turns(lo)}";
            case EffectId.GorgonsEye:
                return $"When an enemy card finishes its move in defense position, cancels its move and spellbinds it {Turns(lo)}";
            case EffectId.FakeTrap:
                return "Nullifies an activated Harpie's Feather Duster";
            case EffectId.DenyRevive:
                return "Cancels the effect of any card revived from the Graveyard";
            case EffectId.WeakenMonstersPerTurn:
                return $"Reduces the power of {t} by {lo} points each turn";
            case EffectId.BuffMonstersPerTurn:
                return $"Increases the power of {t} by {lo} points each turn";
            case EffectId.CantMove:
                return "Cannot move";
            case EffectId.AntiRaigeki:
                return "Nullifies an activated Raigeki";
            case EffectId.JowlsOfDarkDemise:
                return "Takes control of the opposing card. When that card is destroyed in battle, this card is too";
            case EffectId.MimicDeckLeaderStats:
                return "ATK copies the enemy Leader's ATK when attacking, and DEF copies your Leader's DEF when defending";
            case EffectId.RemoveGraveyardAndBuff:
                return $"At the start of a turn face-up in defense position, removes all MONSTER Cards from the Graveyards and gains {lo} points for each";
            case EffectId.MoveAllCardsTowardsMe:
                return $"At the start of a turn face-up in defense position, draws {t} 1 space towards this card";
            case EffectId.DoubleSpellbindDuration:
                return "Spellbound cards' turn counts go down twice as fast";
            case EffectId.ReduceSummoningPower:
                return c.Side switch {
                    2 => "Your opponent recovers 1 less Summoning Power point each turn",
                    3 => "Each player recovers 1 extra Summoning Power point each turn",
                    _ => "Has no effect on its own side"
                };
            case EffectId.DiscardHands:
                // 0x264EF8 Ta_Manage_ActEfc
                return "Your opponent must discard their hand to the Graveyard";
            case EffectId.DenyLeaderAbilities:
                // 0x271740 Ta_IsLDAbl
                return "The opposing Leader's abilities are rendered ineffective";
            case EffectId.HideOwnCards_Unconfirmed:
                // 0x267380 Ta_IsUnitHide
                return c.Mode switch {
                    SearchMode.Monsters => "Hides your MONSTER Cards",
                    SearchMode.Spells => "Hides your non-monster cards",
                    _ => "Has no effect"
                };
            default:
                return $"Unknown effect 0x{(int)c.Id:X2} on {t} (values {lo}/{hi})";
        }
    }

    static string LifePoints(Ctx c)
    {
        int operation = LifePointOperation(c);
        if (operation == LpNoEffect)
        {
            return "Has no effect";
        }
        string owner = c.Slot is Slot.Attack or Slot.Nature ? "your" : Owner(c.Side);
        string each = LpPerEnemyCard(c) ? ", multiplied by the number of enemies on the Field" : "";
        string timing = c.Slot switch {
            Slot.Nature => " at the start of each turn",
            Slot.Attack => " for every battle",
            Slot.Movement => " each time it moves",
            _ => ""
        };

        return operation switch {
            (int)MathOperation.Add => $"{Cap(owner)} LP increases by {c.Lo} points{each}{timing}",
            (int)MathOperation.Subtract when c.Side == 1 => $"Reduces your LP by {c.Lo} points{each}{timing}",
            (int)MathOperation.Subtract => $"Inflicts {c.Lo} points of damage to {owner} LP{each}{timing}",
            // 0x1DF490 SzDuel_CalcLP
            (int)MathOperation.Set when c.Slot == Slot.Attack => $"{Cap(owner)} LP becomes {c.Lo}{timing}",
            (int)MathOperation.Set => $"If {owner} LP is {c.Lo} or below, it is increased to {c.Lo}",
            LpSetExactly => $"{Cap(owner)} LP becomes {c.Lo}{timing}",
            _ => $"Changes {owner} LP by {c.Lo} points (operation {c.Hi}){each}{timing}"
        };
    }

    static string Revive(Ctx c)
    {
        if (c.Slot == Slot.Destruction)
        {
            return "Revives this card next to your Leader";
        }
        bool works = c.Slot == Slot.Flip
            ? c.Mode == SearchMode.Spells && c.Side is 1 or 3
            : c.Mode is SearchMode.Monsters or SearchMode.Spells or SearchMode.AllCards && c.Side != 0;
        if (!works)
        {
            return "Has no effect";
        }
        if (c.Mode == SearchMode.Self)
        {
            return "Revives in your Summoning Area, other than its current space";
        }
        string kind = c.Mode switch {
            SearchMode.Monsters => "MONSTER Card",
            SearchMode.Spells => "SPELL Card",
            _ => "card"
        };
        string graveyard = c.Side switch {
            1 => "your Graveyard",
            2 => "your opponent's Graveyard",
            _ => "either Graveyard"
        };
        return $"Select and revive 1 {kind} from {graveyard} in your Summoning Area";
    }

    static string BuffFromCount(Ctx c)
    {
        return c.Mode switch {
            SearchMode.Graveyard => $"Gains {c.Lo} points for each {(c.Hi == (int)SearchMode.Monsters ? "monster" : c.Hi == (int)SearchMode.CardNumberMatchesExtraData ? $"{CardName(60)} and {CardName(87)}" : "matching card")} in {(c.Side == 1 ? "your Graveyard" : "all Graveyards")}",
            SearchMode.MatchesModeInParameter => c.Hi switch {
                <= (int)SearchMode.Plant => $"Gains {c.Lo} points for each {KindName(c.Hi)} monster on the Field",
                <= (int)SearchMode.WindAttributeMonsters => $"Gains {c.Lo} points for each {AttributeName(c.Hi - (int)SearchMode.LightAttributeMonsters)} monster on the Field",
                _ => $"Gains {c.Lo} points for each of {ModeNoun((SearchMode)c.Hi, 3, 0)} on the Field"
            },
            SearchMode.Leader => $"Gains {c.Lo} points if your Leader is {CardName(c.Hi)}",
            SearchMode.LeaderKind => $"Gains {c.Lo} points if your Leader is {Article(KindName(c.Hi))} {KindName(c.Hi)} monster",
            _ => $"Gains {c.Lo} points for each of {Target(c, true)}"
        };
    }

    #endregion

    #region Targets

    static string Target(Ctx c, bool withArea)
    {
        int value = TargetValue(c);
        string noun = ModeNoun(c.Mode, c.Side, value, c.ExcludeSelf);

        bool hiUsedForValue = ModesWithValue.Contains(c.Mode);
        bool groupMode = c.Slot is Slot.Magic or Slot.FullTrap or Slot.LimitedTrap && (c.Mode <= SearchMode.WindAttributeMonsters || FieldGroupModes.Contains(c.Mode));
        if (withArea && UpperIsArea(c))
        {
            string area = UpperIsSubrRange(c) ? SubrAreaSuffix(c.Hi) : AreaSuffix(c.Hi);
            noun += area.Length == 0 && groupMode ? " on the Field" : area;
        }
        else if (groupMode && hiUsedForValue)
        {
            noun += " on the Field";
        }
        return noun;
    }

    static string ExtremeNoun(int side, string which) => side switch {
        1 => $"your monster with the {which} ATK",
        2 => $"the enemy monster with the {which} ATK",
        _ => $"the monster with the {which} ATK on the Field"
    };

    static string ModeNoun(SearchMode mode, int side, int value, bool excludeSelf = false)
    {
        string all = excludeSelf ? "all other" : "all";
        string adj = side switch {
            1 => excludeSelf ? "your other" : "your",
            2 => "enemy",
            _ => all
        };

        string noun = mode switch {
            <= SearchMode.Plant => $"{adj} {KindName((int)mode)} monsters",
            >= SearchMode.LightAttributeMonsters and <= SearchMode.WindAttributeMonsters => $"{adj} {AttributeName(mode - SearchMode.LightAttributeMonsters)} monsters",
            SearchMode.BattlingOpponent => "the opposing monster",
            SearchMode.Self => "this card",
            SearchMode.CardNumberMatchesExtraData => $"{adj} {CardName(value)} cards",
            SearchMode.Monsters => $"{adj} monsters",
            SearchMode.Spells => $"{adj} SPELL Cards",
            SearchMode.AllCards => $"{adj} cards",
            SearchMode.LowestAttackMonster => ExtremeNoun(side, "lowest"),
            SearchMode.HighestAttackMonster => ExtremeNoun(side, "highest"),
            SearchMode.Leader => side == 2 ? "the enemy Leader" : "your Leader",
            SearchMode.MonstersWithAttackGreaterOrEqual => $"{adj} monsters with ATK of {value} or more",
            SearchMode.MonstersWithAttackLessOrEqual => $"{adj} monsters with ATK of {value} or less",
            SearchMode.LastPlayedCard => side == 2 ? "the last card played by the opponent" : "the last card played",
            SearchMode.MatchesModeInParameter => value != (int)SearchMode.MatchesModeInParameter
                ? ModeNoun((SearchMode)value, side, 0, excludeSelf)
                : $"{adj} matching cards",
            SearchMode.Graveyard => "cards in the Graveyards",
            SearchMode.RandomButNotSelf => "a random card other than this one",
            SearchMode.Female => $"{adj} female monsters",
            SearchMode.ChooseTarget => side == 2 ? "a chosen enemy card" : "a chosen card",
            SearchMode.AllCardsExceptLeaders => $"{all} cards except the Leaders",
            SearchMode.CardsInAttackPosition => $"{adj} cards in attack position",
            SearchMode.FaceUpTraps => $"{adj} face-up TRAP Cards",
            SearchMode.DragonsWithAttackLessOrEqual => $"{adj} DRAGON monsters with ATK of {value} or less",
            SearchMode.LeaderKind => $"{adj} cards with a {KindName(value)} Leader",
            SearchMode.MonstersWithDefenseGreaterOrEqual => $"{adj} monsters with DEF of {value} or more",
            SearchMode.MonstersWithDefenseLessOrEqual => $"{adj} monsters with DEF of {value} or less",
            SearchMode.Immortal => $"{adj} IMMORTAL monsters",
            SearchMode.FaceDownCards => $"{adj} face-down cards",
            SearchMode.NoneCardTarget => "the occupied space",
            SearchMode.Unused_3F => $"{adj} cards",
            _ => $"{adj} targets (search 0x{(int)mode:X2})"
        };
        return noun.Replace("all all ", "all ");
    }

    static string AreaSuffix(int area)
    {
        return area switch {
            (int)SearchArea.WholeField => "",
            >= 1 and <= 15 => $" within a range of {area}",
            (int)SearchArea.SameLine or (int)SearchArea.Unknown_17
                or (int)SearchArea.Wasteland_NotImplemented
                or >= (int)SearchArea.Dark_NotImplemented and <= (int)SearchArea.Labyrinth_NotImplemented => "",
            (int)SearchArea.SameRowOrColumn => " in vertical and horizontal lines",
            (int)SearchArea.TenRandomSpots => " on 10 random spaces",
            >= (int)SearchArea.Forest and <= (int)SearchArea.Crush => $" located in {TerrainName(area - (int)SearchArea.Forest)} terrain",
            (int)SearchArea.EnemySummoningArea => " in the enemy Summoning Area",
            (int)SearchArea.AllySummoningArea => " in your Summoning Area",
            _ => $" (area {area})"
        };
    }

    static string SubrAreaSuffix(int area)
    {
        return area switch {
            >= 1 and <= 13 => $" within a range of {area}",
            (int)SearchArea.SameRowOrColumn => " in vertical and horizontal lines",
            (int)SearchArea.Forest or (int)SearchArea.Mountain or (int)SearchArea.Meadow or (int)SearchArea.Sea or (int)SearchArea.Crush =>
                $" located in {TerrainName(area - (int)SearchArea.Forest)} terrain",
            _ => ""
        };
    }

    static string TerrainArea(int area)
    {
        return area switch {
            (int)SearchArea.WholeField => "the occupied space",
            >= 1 and <= 15 => $"all spaces within a range of {area}",
            (int)SearchArea.SameLine => "the spaces in the same row",
            _ => "the spaces" + AreaSuffix(area)
        };
    }

    static string Destination(int area)
    {
        return area switch {
            (int)SearchArea.WholeField => "the space where this card was activated",
            (int)SearchArea.EnemySummoningArea => "the enemy Summoning Area",
            (int)SearchArea.AllySummoningArea => "your Summoning Area",
            (int)SearchArea.DiagonalOpposite => "the diagonally opposite space",
            _ => "a new space" + AreaSuffix(area)
        };
    }

    static string ConditionName(SearchMode mode)
    {
        return mode <= SearchMode.Plant ? KindName((int)mode) : AttributeName(mode - SearchMode.LightAttributeMonsters);
    }

    static string Owner(int side)
    {
        return side switch {
            2 => "your opponent's",
            3 => "each player's",
            _ => "your"
        };
    }

    static string SacrificePhrase(int sacrifice, int count)
    {
        SearchMode mode = RitualData.GetSearchMode(sacrifice);
        int value = RitualData.GetParameter(sacrifice);

        if (mode == SearchMode.CardNumberMatchesExtraData)
        {
            return count > 1 ? $"{count}x {CardName(value)}" : CardName(value);
        }

        string monster = count > 1 ? "monsters" : "monster";
        string phrase = mode switch {
            <= SearchMode.Plant => $"{KindName((int)mode)} {monster}",
            >= SearchMode.LightAttributeMonsters and <= SearchMode.WindAttributeMonsters => $"{AttributeName(mode - SearchMode.LightAttributeMonsters)} {monster}",
            SearchMode.Monsters => monster,
            SearchMode.LowestAttackMonster => "the weakest monster",
            SearchMode.HighestAttackMonster => "the strongest monster",
            SearchMode.MonstersWithAttackGreaterOrEqual => $"{monster} with ATK of {value} or more",
            SearchMode.MonstersWithAttackLessOrEqual => $"{monster} with ATK of {value} or less",
            SearchMode.DragonsWithAttackLessOrEqual => $"DRAGON {monster} with ATK of {value} or less",
            SearchMode.MonstersWithDefenseGreaterOrEqual => $"{monster} with DEF of {value} or more",
            SearchMode.MonstersWithDefenseLessOrEqual => $"{monster} with DEF of {value} or less",
            SearchMode.Immortal => $"IMMORTAL {monster}",
            _ => $"{monster} (search 0x{(int)mode:X2})"
        };
        return mode is SearchMode.LowestAttackMonster or SearchMode.HighestAttackMonster ? phrase : $"{count} {phrase}";
    }

    static List<CardConstant> CompatibleMonsters(int equipIndex)
    {
        var compatible = new List<CardConstant>();
        for (int i = 0; i < CardConstant.List.Count && i < MonsterEnchantData.MonsterEnchantDataList.Count; i++)
        {
            var flags = MonsterEnchantData.MonsterEnchantDataList[i].Flags;
            if (CardConstant.List[i].Kind / 32 == 0 && equipIndex < flags.Length && flags[equipIndex])
            {
                compatible.Add(CardConstant.List[i]);
            }
        }
        return compatible;
    }

    static List<CardConstant> EquippableMonsters()
    {
        var statEquips = Enumerable.Range(0, EnchantData.EnchantIds.Count)
            .Where(e => e != EquipToonFlag && EnchantData.EnchantIds[e] == (byte)EnchantId.Stat_Buff)
            .ToList();
        var monsters = new List<CardConstant>();
        for (int i = 0; i < CardConstant.List.Count && i < MonsterEnchantData.MonsterEnchantDataList.Count; i++)
        {
            var flags = MonsterEnchantData.MonsterEnchantDataList[i].Flags;
            if (CardConstant.List[i].Kind / 32 == 0 && statEquips.Any(e => e < flags.Length && flags[e]))
            {
                monsters.Add(CardConstant.List[i]);
            }
        }
        return monsters;
    }

    static string DescribeEquipTargets(int equipIndex)
    {
        var compatible = CompatibleMonsters(equipIndex);
        if (compatible.Count == 0)
        {
            return "no monsters";
        }

        var compatibleSet = compatible.Select(c => c.Index).ToHashSet();
        var monsters = EquippableMonsters();
        monsters.AddRange(compatible.Where(c => !monsters.Any(m => m.Index == c.Index)));

        var kinds = compatible.Select(c => (int)c.Kind).Distinct().OrderBy(k => k).ToList();
        var attributes = compatible.Select(c => (int)c.Attribute).Distinct().OrderBy(a => a).ToList();
        var candidates = new List<(string Label, List<CardConstant> Missing)> {
            ("every monster", monsters.Where(m => !compatibleSet.Contains(m.Index)).ToList()),
            ($"{JoinList(attributes.Select(AttributeName).ToList())} monsters", monsters.Where(m => attributes.Contains(m.Attribute) && !compatibleSet.Contains(m.Index)).ToList()),
            ($"{JoinList(kinds.Select(KindName).ToList())} monsters", monsters.Where(m => kinds.Contains(m.Kind) && !compatibleSet.Contains(m.Index)).ToList()),
        };
        var best = candidates.OrderBy(c => c.Missing.Count).First();
        if (best.Missing.Count == 0)
        {
            return best.Label;
        }
        if (best.Missing.Count <= ExceptionListLimit)
        {
            return $"{best.Label} except {JoinList(best.Missing.Select(m => CardName(m.Index)).ToList())}";
        }

        var parts = new List<string>();
        var fullKinds = new List<string>();
        var leftovers = new List<string>();
        foreach (var kindGroup in compatible.GroupBy(c => (int)c.Kind).OrderBy(g => g.Key))
        {
            var ofKind = monsters.Where(m => m.Kind == kindGroup.Key).ToList();
            if (ofKind.All(m => compatibleSet.Contains(m.Index)))
            {
                fullKinds.Add(KindName(kindGroup.Key));
                continue;
            }
            var kindAttributes = kindGroup.Select(c => (int)c.Attribute).Distinct().OrderBy(a => a).ToList();
            if (kindGroup.Count() > 1 && ofKind.Where(m => kindAttributes.Contains(m.Attribute)).All(m => compatibleSet.Contains(m.Index)))
            {
                parts.Add($"{KindName(kindGroup.Key)} monsters of {JoinList(kindAttributes.Select(AttributeName).ToList())}");
                continue;
            }
            leftovers.AddRange(kindGroup.Select(c => CardName(c.Index)));
        }

        if (fullKinds.Count > 0)
        {
            parts.Insert(0, $"{JoinList(fullKinds)} monsters");
        }
        if (leftovers.Count > 0)
        {
            string others = parts.Count > 0 ? "other " : "";
            parts.Add(leftovers.Count <= ExceptionListLimit ? JoinList(leftovers) : $"{leftovers.Count} {others}specific monsters");
        }
        return JoinList(parts);
    }

    #endregion

    #region Helpers

    static string UntestedNote(int value)
    {
        return value is 0 or 1 ? "" : " (untested value)";
    }

    static string StealDuration(Ctx c)
    {
        return c.StealTurns switch {
            >= 255 => "permanently",
            >= 2 => $"for {c.StealTurns} turns",
            _ => "for one turn"
        };
    }

    static string Turns(int turns)
    {
        return turns >= 255 ? "permanently" : $"for {turns} {Plural(turns, "turn")}";
    }

    static string Article(string word)
    {
        return word.Length > 0 && "AEIOUaeiou".Contains(word[0]) ? "an" : "a";
    }

    static string Plural(int count, string word)
    {
        return count == 1 ? word : word + "s";
    }

    static string JoinList(List<string> items)
    {
        return items.Count switch {
            0 => "",
            1 => items[0],
            _ => string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1]
        };
    }

    static string Cap(string text)
    {
        return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
    }

    static string LowerFirst(string text)
    {
        return text.Length > 1 && char.IsUpper(text[0]) && char.IsLower(text[1]) ? char.ToLowerInvariant(text[0]) + text[1..] : text;
    }

    static string Finish(string sentence)
    {
        sentence = sentence.Trim();
        return sentence.EndsWith('!') || sentence.EndsWith('.') ? sentence : sentence + "!";
    }

    public static string Wrap(string text)
    {
        var lines = new List<string>();
        var line = new StringBuilder();
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > LineWidth)
            {
                lines.Add(line.ToString());
                line.Clear();
            }
            if (line.Length > 0)
            {
                line.Append(' ');
            }
            line.Append(word);
        }
        if (line.Length > 0)
        {
            lines.Add(line.ToString());
        }
        return string.Join("\n", lines);
    }

    #endregion
}
