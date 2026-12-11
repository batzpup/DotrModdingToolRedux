using System.Text;
using Slot = DotrModdingTool2IMGUI.EffectSlot;
using Ctx = DotrModdingTool2IMGUI.EffectEntryContext;
using static DotrModdingTool2IMGUI.EffectParameterInfo;
namespace DotrModdingTool2IMGUI;

/// <summary>
/// Builds draft card text from a card's effect data, in the style of the vanilla card text:
/// a section header such as &lt;FLIP&gt; followed by a sentence wrapped to the in-game line width.
/// Parameter meanings were worked out by comparing every vanilla card's effect data with its text,
/// so cards using effects the vanilla game never uses only get a generic description.
/// Which parameter holds what is shared with <see cref="EffectParameterInfo"/>, which labels the values in the Card Editor.
/// </summary>
public static class EffectTextGenerator
{
    public const int LineWidth = 34;

    const int EquipToonFlag = 49;
    const int ExceptionListLimit = 4;

    static readonly string[] MonsterSlotHeaders = { "<ATTACK>", "<MOVEMENT>", "<NATURE EFFECT>", "<FLIP>", "<DESTRUCTION>" };

    // Limited range traps whose destroy threshold is hardcoded by card number in the game
    static readonly Dictionary<int, string> HardcodedLimitedTraps = new() {
        { 807, "destroys a triggering monster with ATK of 1000 or less" },
        { 808, "destroys a triggering monster with ATK of 1500 or less" },
        { 809, "destroys a triggering monster with ATK of 2000 or less" },
        { 810, "destroys a triggering monster with ATK of 3000 or less" },
        { 811, "destroys a triggering monster with ATK of 4000 or less" },
        { 812, "destroys every card in the 3x3 area around the triggering enemy card" },
        { 813, "destroys a triggering enemy SPELL Card" },
    };

    // Monsters whose abilities are hardcoded by card number and have no effect data
    static readonly Dictionary<int, string> HardcodedMonsterText = new() {
        { 54, "Awards victory to the one who brings together all four limbs and Exodia the Forbidden One!" },
        { 55, "Awards victory to the one who brings together all four limbs and Exodia the Forbidden One!" },
        { 56, "Awards victory to the one who brings together all four limbs and Exodia the Forbidden One!" },
        { 57, "Awards victory to the one who brings together all four limbs and Exodia the Forbidden One!" },
        { 58, "As Leader, summons the four limbs from your deck to adjacent Summoning Areas. Start your next turn with them face-up and not spellbound to win!" },
    };

    // Search modes that cover a group of cards, so "on the Field" reads naturally after them
    static readonly HashSet<SearchMode> FieldGroupModes = new() { SearchMode.Monsters, SearchMode.Spells, SearchMode.AllCards, SearchMode.MonstersWithAttackGreaterOrEqual, SearchMode.MonstersWithAttackLessOrEqual, SearchMode.Female, SearchMode.CardsInAttackPosition, SearchMode.FaceUpTraps, SearchMode.DragonsWithAttackLessOrEqual, SearchMode.MonstersWithDefenseGreaterOrEqual, SearchMode.MonstersWithDefenseLessOrEqual, SearchMode.Immortal, SearchMode.FaceDownCards };

    // Nature effects whose sentence already says when it happens
    static readonly HashSet<EffectId> NatureWithOwnTiming = new() { EffectId.Transform, EffectId.DestroyCardAfterTimer, EffectId.PauseSpellboundTimer, EffectId.MimicDeckLeaderStats, EffectId.RemoveGraveyardAndBuff, EffectId.MoveAllCardsTowardsMe };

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
            for (int slot = 0; slot < MonsterSlotHeaders.Length; slot++)
            {
                Effect effect = effects[slot];
                if (IsEmpty(effect))
                {
                    continue;
                }
                // Vanilla timed transforms repeat the nature effect in the flip slot to start the timer
                if (slot == (int)Slot.Flip && !IsEmpty(effects[(int)Slot.Nature]) && effects[(int)Slot.Nature].Bytes.SequenceEqual(effect.Bytes))
                {
                    continue;
                }
                sections.Add((MonsterSlotHeaders[slot], Describe(effect, (Slot)slot, false, card.EffectId)));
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
            // Power ups that transform the monster instead of raising its stats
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

        // Group identical sacrifices while keeping their order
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

    // Enchant (0x248460) writes this into the equipped monster's destruction slot for Crush Card:
    // type 0x2FD (TerrainChange, both sides, NoUnitTarget), data 0x00010009 (CRUSH, range 1)
    static Effect CrushCardEffect => new Effect(new byte[] { 0xFD, 0x02, 0x00, 0x00, 0x09, 0x00, 0x01, 0x00 });

    // Unified Effects semantics of the entry being described (EffectCapabilities.Describe); default = vanilla
    static EffectCapabilities.UeSemantics ue = new(false, false, false, false, -1);

    static string Describe(Effect effect, Slot slot, bool isMagic = false, int row = -1)
    {
        ue = EffectCapabilities.Describe(effect, slot, isMagic, row);
        var c = Ctx.From(effect, slot);
        // Bridged ids and "resolve as spell" run the spell code, so they read like the spell
        string sentence = Sentence(ue.Bridged || ue.SpellSemantics ? c with { Slot = Slot.Magic } : c);
        bool eachStandby = ue.EachStandby;
        ue = new(false, false, false, false, -1);

        string prefix = slot switch {
            Slot.Nature when eachStandby => "At the start of each of your turns while this card is face-up, ",
            Slot.Nature when !NatureWithOwnTiming.Contains(c.Id) => "While this card is face-up in defense position, ",
            Slot.Flip => "When flipped face-up, ",
            Slot.Destruction => "When destroyed in battle, ",
            _ => ""
        };
        return Finish(prefix.Length > 0 ? prefix + LowerFirst(sentence) : sentence);
    }

    /// <summary>Full-trap ids whose target is hardcoded by the trigger site; null = use the normal sentence.</summary>
    static string? FullTrapSentence(EffectId id)
    {
        return id switch {
            // Ta_FinishMove 0x249808 -> cmd 36 (0x26B6C4): the mover, unless immune (0x272330)
            EffectId.Destruction => "When an enemy monster finishes a move, destroys it (immune monsters are unaffected)",
            // Ta_IsTrapBInDecideOperation 0x26B0E0 -> cmd 47 flag 0: clears isShowingDefense/isInDefense (0x275C60)
            EffectId.ShiftPosition => "When an enemy monster in defense position acts, shifts it to attack position",
            // 0x26B004 -> cmd 47 flag 1: Ta_SetUnitCurseRest(unit, 0xFF) (0x275C40)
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

        // Full traps never read Target/Scope/Extra Data: the trigger and the unit it hits are hardcoded per id
        if (c.Slot == Slot.FullTrap && FullTrapSentence(c.Id) is { } trap)
        {
            return trap;
        }

        switch (c.Id)
        {
            case EffectId.CancelPowerups:
                return $"Cancels all power increases and decreases of {t}";
            case EffectId.TerrainChange:
                if (c.Slot == Slot.Movement && hi == 0)
                {
                    return $"Transforms each space it enters into {TerrainName(lo)} terrain";
                }
                return $"Transforms {TerrainArea(hi)} into {TerrainName(lo)} terrain{(c.Slot == Slot.Attack ? " when engaging in battle" : "")}";
            case EffectId.Destruction:
                if (c.Mode == SearchMode.BattlingOpponent)
                {
                    // The upper value filters the opposing monster by type, 0 means any type
                    string filter = HasTypeFilter(c) ? $" if it is {Article(KindName(hi))} {KindName(hi)} monster" : "";
                    return c.Slot == Slot.Destruction ? $"Destroys the opposing monster as well{filter}" : $"Destroys the opposing monster{filter}";
                }
                if (c.Slot == Slot.Attack)
                {
                    return $"Destroys {t} outright in battle";
                }
                return $"Destroys {t}";
            case EffectId.NoCombatDamage:
                return "LP damage from this card's battles is reduced to 0";
            case EffectId.IncreasedMovement:
                return c.Mode == SearchMode.Self
                    ? $"Can move {lo} {Plural(lo, "space")} at a time regardless of terrain"
                    : $"{Cap(t)} gain a movement bonus of {lo} {Plural(lo, "space")}";
            case EffectId.DontTriggerTraps:
                return "Can move and attack without triggering enemy TRAP(LIMITED RANGE) Cards";
            case EffectId.LabMovement:
                return "Can move into LABYRINTH terrain";
            case EffectId.TransformOnLab:
                return $"Can move into LABYRINTH terrain, and transforms into {CardName(lo)} when it does";
            case EffectId.MoveOnLabAndMakeNormal:
                return "Can move into LABYRINTH terrain, and transforms it into NORMAL terrain";
            case EffectId.GrantImmunityToSpells:
                return $"{Cap(t)} are immune to the effects of enemy SPELL Cards";
            case EffectId.Transform:
                return c.Slot == Slot.Nature
                    ? $"Transforms into {CardName(lo)} after surviving {hi} {Plural(hi, "turn")} face-up in defense position"
                    : $"Transforms {(c.Mode == SearchMode.Self ? "into" : tNoArea + " into")} {CardName(lo)}";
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
                return $"Increases the power of {t} by {lo} points";
            case EffectId.APDPReduction:
                return $"Reduces the power of {t} by {lo} points";
            case EffectId.Revive:
                return Revive(c);
            case EffectId.GrowStatsToValue:
                return $"Adopts the ATK/DEF of {ModeNoun((SearchMode)hi, c.Side, 0)}";
            case EffectId.SetSpellbindTimer:
                if (lo == 0)
                {
                    return $"Releases {t} from spellbind";
                }
                // Nature effects reapply every turn, so their duration does not matter
                return c.Slot == Slot.Nature ? $"Spellbinds {t}" : $"Spellbinds {t} {Turns(lo)}";
            case EffectId.Flip:
                return $"Flips {t} face-{(lo == 0 ? "down" : "up")}{UntestedNote(lo)}";
            case EffectId.SetSummoningPower:
                return $"Sets {Owner(c.Side)} Summoning Power to {(lo >= 12 ? "the maximum" : lo.ToString())}";
            case EffectId.BonusVsMonsterType:
                return $"{lo}-point bonus in battles against {KindName(hi)} monsters";
            case EffectId.RevealHand:
                return $"Reveals {(c.Side == 1 ? "your" : "your opponent's")} hand for 5 seconds";
            case EffectId.RevealTypes:
                return $"Reveals the card type of {t}";
            case EffectId.RevoltOrSteal:
                return HasTypeFilter(c)
                    ? $"Takes control of the opposing monster {StealDuration()} if it is {Article(KindName(hi))} {KindName(hi)} monster"
                    : $"Takes control of {t} {StealDuration()}";
            case EffectId.MagicalNeutralizingForceField:
                return "Cancels all spellbind and power increase/decrease effects, and destroys all face-up TRAP Cards";
            case EffectId.SwapAllAttackAndDefense:
                return $"Swaps the ATK and DEF of {t}";
            case EffectId.BuffDP:
                return $"Increases the DEF of {t} by {lo} points";
            case EffectId.ShiftPosition:
                return $"Shifts {t} to {(lo == 0 ? "attack" : "defense")} position{UntestedNote(lo)}";
            case EffectId.ReturnToDeck:
                return $"Returns {t} to the deck, which is then reshuffled";
            case EffectId.Teleport:
                // Vanilla monsters use both "self" and "battling opponent" to teleport themselves
                return $"Teleports {(c.Mode is SearchMode.BattlingOpponent or SearchMode.Self ? "this card" : tNoArea)} to {Destination(hi)}";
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
                // The upper value is the operation: 0 adds, 1 subtracts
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
                    // The game computes value - value / lo here
                    (int)MathOperation.Divide => lo == 2 ? $"All {what} is halved" : $"All {what} is reduced by 1/{lo}",
                    _ => $"All {what} is changed by {lo} (operation {hi})"
                };
            }
            case EffectId.TeleportOther:
                return $"Teleports an adjacent {CardName(lo)} to {Destination(hi)}";
            case EffectId.TaintedWisdom:
                return "Face-down cards' CLASS effects during battle can be identified";
            case EffectId.ReviveHighestAttackForCost:
                return $"If your LP is above {lo}, revives up to 4 of the strongest monsters from the Graveyards";
            case EffectId.GoddessOfWhim:
                return $"ATK/DEF randomly increases or decreases by up to {lo} points when entering battle";
            case EffectId.BuffMonsterBy1kFor1kLP:
                return $"If your LP is above {lo}, {tNoArea} gain {hi} points and your LP is reduced by {hi}";
            case EffectId.LoseLPPerSquare:
                return $"Each move reduces {Owner(c.Side)} LP by {lo} points";
            case EffectId.CancelMovementBonus:
                return "Cancels all increased movement effects";
            case EffectId.DestroyCardAfterTimer:
                // The upper value is the turn count, the lower value is not read
                return $"After surviving {hi} {Plural(hi, "turn")} face-up in defense position, destroys all cards in the surrounding area";
            case EffectId.PauseSpellboundTimer:
                return "While face-up in defense position, spellbound cards' turn counts do not go down";
            case EffectId.MagicalLab:
                return "Changes a random LABYRINTH space to NORMAL terrain and the activated space to LABYRINTH terrain";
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
                // The game ignores both values and always changes recovery by 1 point
                return c.Side switch {
                    2 => "Your opponent recovers 1 less Summoning Power point each turn",
                    3 => "Each player recovers 1 extra Summoning Power point each turn",
                    _ => "Has no effect on its own side"
                };
            case EffectId.DiscardHands:
                return c.Side switch {
                    1 => "You must discard your hand to the Graveyard",
                    2 => "Your opponent must discard their hand to the Graveyard",
                    _ => "All players must discard their hands to their Graveyards"
                };
            case EffectId.DenyLeaderAbilities:
                return $"{Cap(c.Side == 1 ? "your" : c.Side == 2 ? "the opposing" : "all")} Leader abilities are rendered ineffective";
            default:
                return $"Unknown effect 0x{(int)c.Id:X2} on {t} (values {lo}/{hi})";
        }
    }

    static string LifePoints(Ctx c)
    {
        string owner = Owner(c.Side);
        string each = c.Mode == SearchMode.PerOpponentCard ? ", multiplied by the number of enemies on the Field" : "";
        string timing = c.Slot switch {
            Slot.Nature => " at the start of each turn",
            Slot.Attack => " for every battle",
            Slot.Movement => " each time it moves",
            _ => ""
        };

        return LifePointOperation(c) switch {
            (int)MathOperation.Add => $"{Cap(owner)} LP increases by {c.Lo} points{each}{timing}",
            (int)MathOperation.Subtract when c.Side == 1 => $"Reduces your LP by {c.Lo} points{each}{timing}",
            (int)MathOperation.Subtract => $"Inflicts {c.Lo} points of damage to {owner} LP{each}{timing}",
            (int)MathOperation.Set => $"If {owner} LP is {c.Lo} or below, it is increased to {c.Lo}",
            _ => $"Changes {owner} LP by {c.Lo} points (operation {c.Hi}){each}{timing}"
        };
    }

    static string Revive(Ctx c)
    {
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
            // 0x1C is hardcoded in the game to count Dark Magician and Dark Magician Girl
            SearchMode.Graveyard => $"Gains {c.Lo} points for each {(c.Hi == (int)SearchMode.Monsters ? "monster" : c.Hi == (int)SearchMode.CardNumberMatchesExtraData ? $"{CardName(60)} and {CardName(87)}" : "matching card")} in {(c.Side == 1 ? "your Graveyard" : "all Graveyards")}",
            // The upper value is a search mode counted over the whole Field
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
        int value = TargetValueInLower(c) ? c.Lo : c.Hi;
        string noun = ExcludeSelfNoun(ModeNoun(c.Mode, c.Side, value));

        bool hiUsedForValue = UpperIsTargetValue(c);
        // Vanilla spell and trap text says "on the Field", monster effect text does not
        bool groupMode = c.Slot is Slot.Magic or Slot.FullTrap or Slot.LimitedTrap && (c.Mode <= SearchMode.WindAttributeMonsters || FieldGroupModes.Contains(c.Mode));
        if (withArea && UpperIsTargetArea(c))
        {
            string area = AreaSuffix(c.Hi);
            noun += area.Length == 0 && groupMode ? " on the Field" : area;
        }
        else if (groupMode && hiUsedForValue)
        {
            noun += " on the Field";
        }
        return noun;
    }

    /// <summary>"Exclude self" override / Destruction bridge: the source is not a target.</summary>
    static string ExcludeSelfNoun(string noun)
    {
        if (!ue.ExcludeSelf)
        {
            return noun;
        }
        if (noun.StartsWith("all ", StringComparison.Ordinal))
        {
            return "all other " + noun.Substring(4);
        }
        if (noun.StartsWith("your ", StringComparison.Ordinal))
        {
            return "your other " + noun.Substring(5);
        }
        return noun;
    }

    static string ModeNoun(SearchMode mode, int side, int value)
    {
        string adj = side switch {
            1 => "your",
            2 => "enemy",
            _ => "all"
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
            SearchMode.LowestAttackMonster => "the monster with the lowest ATK on the Field",
            SearchMode.HighestAttackMonster => "the monster with the highest ATK on the Field",
            SearchMode.Leader => side == 2 ? "the enemy Leader" : "your Leader",
            SearchMode.MonstersWithAttackGreaterOrEqual => $"{adj} monsters with ATK of {value} or more",
            SearchMode.MonstersWithAttackLessOrEqual => $"{adj} monsters with ATK of {value} or less",
            SearchMode.LastPlayedCard => side == 2 ? "the last card played by the opponent" : "the last card played",
            // The parameter is itself a search mode, e.g. 0x0F counts THUNDER monsters
            SearchMode.MatchesModeInParameter => value != (int)SearchMode.MatchesModeInParameter
                ? ModeNoun((SearchMode)value, side, 0)
                : $"{adj} matching cards",
            SearchMode.Graveyard => "cards in the Graveyards",
            SearchMode.RandomButNotSelf => "a random card other than this one",
            SearchMode.Female => $"{adj} female monsters",
            SearchMode.ChooseTarget => side == 2 ? "a chosen enemy card" : "a chosen card",
            SearchMode.AllCardsExceptLeaders => "all cards except the Leaders",
            SearchMode.CardsInAttackPosition => $"{adj} cards in attack position",
            SearchMode.FaceUpTraps => $"{adj} face-up TRAP Cards",
            SearchMode.DragonsWithAttackLessOrEqual => $"{adj} DRAGON monsters with ATK of {value} or less",
            SearchMode.LeaderKind => $"{adj} cards with a {KindName(value)} Leader",
            SearchMode.MonstersWithDefenseGreaterOrEqual => $"{adj} monsters with DEF of {value} or more",
            SearchMode.MonstersWithDefenseLessOrEqual => $"{adj} monsters with DEF of {value} or less",
            SearchMode.Immortal => $"{adj} IMMORTAL monsters",
            SearchMode.FaceDownCards => $"{adj} face-down cards",
            SearchMode.NoUnitTarget => "the occupied space",
            SearchMode.Unused_3F => $"{adj} cards",
            _ => $"{adj} targets (search 0x{(int)mode:X2})"
        };
        return noun.Replace("all all ", "all ");
    }

    static string AreaSuffix(int area)
    {
        return area switch {
            (int)SearchArea.WholeField => "",
            // 1-15 is a Manhattan distance from the source space
            >= 1 and <= 15 => $" within a range of {area}",
            // Same line only works for terrain changes, and these terrain filters were never
            // implemented, so the game searches the whole Field for them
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

    /// <summary>Monsters that can take at least one stat power up, so ones like Summoned Lord Exodia are left out of "every monster"</summary>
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

        // Describe as whole types, whole attributes or every monster, with a short list of exceptions
        var kinds = compatible.Select(c => (int)c.Kind).Distinct().OrderBy(k => k).ToList();
        var attributes = compatible.Select(c => (int)c.Attribute).Distinct().OrderBy(a => a).ToList();
        // Ties go to the earlier, shorter description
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

        // Group by type, narrowing to attributes where the whole type is not covered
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

    /// <summary>Vanilla data only uses 0 and 1 for on/off values, the game's handling of others is unconfirmed</summary>
    static string UntestedNote(int value)
    {
        return value is 0 or 1 ? "" : " (untested value)";
    }

    /// <summary>Steal duration: vanilla "for one turn"; Unified Effects turn count N or 255 = permanently.</summary>
    static string StealDuration()
    {
        return ue.StealTurns switch {
            >= 255 => "permanently",
            >= 2 => $"for {ue.StealTurns} turns",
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

    /// <summary>Word wraps to the in-game text box width using explicit line breaks</summary>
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
