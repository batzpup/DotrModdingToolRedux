namespace DotrModdingTool2IMGUI;


public enum TargetKind
{
    Cards,
    Battle,
    Player,
    Rule,
    Self,
    Area,
    Special
}


public readonly record struct SlotEffect(EffectSlot Slot, EffectId Id);


public sealed record TargetSpec(TargetKind Kind, byte[]? Modes, byte[]? Scopes, string Hint);


public static class EffectTargets
{
    static byte[] Range(int first, int last) => Enumerable.Range(first, last - first + 1).Select(i => (byte)i).ToArray();
    static byte[] Join(params byte[][] parts) => parts.SelectMany(p => p).Distinct().OrderBy(b => b).ToArray();

    const byte BattlingOpponent = (byte)SearchMode.BattlingOpponent, SelfMode = (byte)SearchMode.Self;
    const byte CardNumber = (byte)SearchMode.CardNumberMatchesExtraData, Leader = (byte)SearchMode.Leader;
    const byte LastPlayed = (byte)SearchMode.LastPlayedCard, RandomNotSelf = (byte)SearchMode.RandomButNotSelf;
    const byte ChooseTarget = (byte)SearchMode.ChooseTarget, PerOpponentCard = (byte)SearchMode.PerOpponentCard;
    const byte NoCardTarget = (byte)SearchMode.NoneCardTarget, Monsters = (byte)SearchMode.Monsters;
    const byte Spells = (byte)SearchMode.Spells, AllCards = (byte)SearchMode.AllCards;


    static readonly byte[] TypeModes = Range(0x00, 0x19);


    static readonly byte[] CardModes = Join(TypeModes, new byte[] { 0x1D, 0x1E, 0x1F, 0x20, 0x21, 0x34, 0x35, 0x36, 0x3B, 0x3C });


    // 0x264604 Ta_Manage_ActEfc
    public static readonly byte[] GrowStatsSources = Join(CardModes, new[] { BattlingOpponent });

    static readonly byte[] CardModesWithNumber = Join(CardModes, new byte[] { CardNumber, 0x24, 0x25, 0x37, 0x39, 0x3A });

   
    static readonly byte[] NatureStatModes = { 0x02, 0x06, 0x07, 0x0E, 0x0F, 0x10, 0x11, 0x13, 0x14, 0x15, 0x19, 0x1D, 0x31 };

    static readonly byte[] AnySide = { 0x40, 0x80, 0xC0 };
    static readonly byte[] OwnOrEnemy = { 0x40, 0x80 };

    static TargetSpec Cards(byte[] modes, string hint = "") => new TargetSpec(TargetKind.Cards, modes, AnySide, hint);
    static TargetSpec Hidden(TargetKind kind, string hint) => new TargetSpec(kind, null, null, hint);

    static readonly TargetSpec SelfOnly = Hidden(TargetKind.Self, "Always this card");
    static readonly TargetSpec RuleOnly = Hidden(TargetKind.Rule, "A rule: no target");
    static readonly TargetSpec OpponentOnly = Hidden(TargetKind.Battle, "Always the monster it battles");
    static readonly TargetSpec AreaOnly = Hidden(TargetKind.Area, "Squares around this card");
    static readonly TargetSpec CardsOrOpponent = Cards(Join(CardModes, new[] { BattlingOpponent }));

    static readonly Dictionary<EffectId, TargetSpec> attack = new Dictionary<EffectId, TargetSpec> {
        [EffectId.Destruction] = new TargetSpec(TargetKind.Battle, TypeModes, OwnOrEnemy,
            "Fires only if this card (Own side) or the monster it battles (Enemy side) is the chosen type; destroys the monster it battles"),
        [EffectId.BonusVsMonsterType] = Hidden(TargetKind.Self, "Buffs this card"),
        [EffectId.AlterLifePoints] = Hidden(TargetKind.Player, "Always this card's owner's LP"),
        [EffectId.CancelPowerups] = Hidden(TargetKind.Battle, "Applies to this battle only (Target, scope and Extra Data are not read)"),
        [EffectId.DenyRevivalFromCombatDeath] = Hidden(TargetKind.Battle, "Fixed by the game: Target and scope are not read"),
        [EffectId.NoCombatDamage] = SelfOnly, [EffectId.GoddessOfWhim] = SelfOnly,
        [EffectId.TerrainChange] = AreaOnly,
    };

    static readonly Dictionary<EffectId, TargetSpec> movement = new Dictionary<EffectId, TargetSpec> {
        [EffectId.LoseLPPerSquare] = new TargetSpec(TargetKind.Player, null, OwnOrEnemy, ""),
        [EffectId.TerrainChange] = Hidden(TargetKind.Area, "Squares around the destination"),
        [EffectId.MoveOnLabAndMakeNormal] = Hidden(TargetKind.Area, "The destination square"),
        [EffectId.IncreasedMovement] = SelfOnly, [EffectId.DontTriggerTraps] = SelfOnly, [EffectId.LabMovement] = SelfOnly, [EffectId.TransformOnLab] = SelfOnly, [EffectId.CantMove] = SelfOnly,
    };

    static readonly Dictionary<EffectId, TargetSpec> nature = new Dictionary<EffectId, TargetSpec> {
      
        [EffectId.IncreasedMovement] = new TargetSpec(TargetKind.Special, new byte[] { 0x0F, 0x1F }, null,
            "Thunder = Thunder monsters, any other target = every card on the field (both sides)"),
        [EffectId.GrantImmunityToSpells] = new TargetSpec(TargetKind.Special, new byte[] { 0x00 }, null, "Dragon monsters on both sides"),
        [EffectId.HideOwnCards_Unconfirmed] = new TargetSpec(TargetKind.Special, new byte[] { 0x1D, 0x1E }, null, "Cards on this card's controller's side"),
        [EffectId.APDPBuff] = Cards(NatureStatModes), [EffectId.APDPReduction] = Cards(NatureStatModes), [EffectId.BuffDP] = Cards(NatureStatModes),
        [EffectId.CancelMovementBonus] = Hidden(TargetKind.Rule, "Every card on the field"),
        [EffectId.AlterLifePointRecovery] = new TargetSpec(TargetKind.Special, new byte[] { 0x2B, 0x2C }, null, "Which LP change is modified, for both players"),
        [EffectId.ReduceSummoningPower] = new TargetSpec(TargetKind.Player, null, new byte[] { 0x80, 0xC0 }, "Enemy side = -1 for the opponent, Both sides = +1 for both"),
        [EffectId.DenyLeaderAbilities] = Hidden(TargetKind.Player, "Always the opponent's leader"),
        [EffectId.DenyMagicAndRitual] = RuleOnly, [EffectId.DenyRevive] = RuleOnly, [EffectId.DenyRitual] = RuleOnly, [EffectId.StopTrapActivation] = RuleOnly, [EffectId.BoostPowerUps] = RuleOnly,
        [EffectId.DenyRevoltOrSteal] = RuleOnly, [EffectId.TaintedWisdom] = RuleOnly, [EffectId.PauseSpellboundTimer] = RuleOnly, [EffectId.DoubleSpellbindDuration] = RuleOnly, [EffectId.JowlsOfDarkDemise] = SelfOnly,
      
        [EffectId.AlterLifePoints] = Hidden(TargetKind.Player, "Always this card's owner's LP"),
        [EffectId.WeakenMonstersPerTurn] = Cards(CardModes), [EffectId.BuffMonstersPerTurn] = Cards(CardModes), [EffectId.MoveAllCardsTowardsMe] = Cards(CardModes),
        [EffectId.SetSpellbindTimer] = Cards(CardModes, "Fires at the opponent's Standby"),
        [EffectId.Transform] = SelfOnly, [EffectId.DestroyCardAfterTimer] = SelfOnly, [EffectId.RemoveGraveyardAndBuff] = SelfOnly,
    };

    static readonly Dictionary<EffectId, TargetSpec> flip = new Dictionary<EffectId, TargetSpec> {
        [EffectId.Destruction] = Cards(Join(CardModes, new[] { BattlingOpponent, RandomNotSelf })),
        [EffectId.APDPBuff] = Cards(CardModesWithNumber),
        [EffectId.Flip] = Cards(Join(CardModesWithNumber, new[] { LastPlayed })),
        [EffectId.TimeWizard] = Cards(CardModesWithNumber),
        [EffectId.TeleportOther] = new TargetSpec(TargetKind.Cards, CardModesWithNumber, null, "Adjacent cards on both sides"),
        [EffectId.SetSpellbindTimer] = CardsOrOpponent, [EffectId.RevoltOrSteal] = CardsOrOpponent, [EffectId.TransformCardKind] = CardsOrOpponent, [EffectId.TransformCardAttribute] = CardsOrOpponent,
        [EffectId.RevealTypes] = Cards(CardModes), [EffectId.ShiftPosition] = Cards(CardModes),
        [EffectId.AlterLifePoints] = new TargetSpec(TargetKind.Player, null, OwnOrEnemy, "Whose LP changes"),
        [EffectId.Revive] = new TargetSpec(TargetKind.Special, new byte[] { 0x1E }, new byte[] { 0x40, 0xC0 }, "Own side = your graveyard, Both sides = both graveyards"),
        [EffectId.ReturnToDeck] = new TargetSpec(TargetKind.Battle, new byte[] { BattlingOpponent, SelfMode }, null, "The monster it battles, or this card"),
        [EffectId.BuffAttackBasedOnTarget] = new TargetSpec(TargetKind.Special, new byte[] { 0x22, 0x2E, 0x2F, 0x38 }, null, "Condition for buffing this card"),
        [EffectId.GrowStatsToValue] = Hidden(TargetKind.Special, "Target is set in Extra Data upper"),
        [EffectId.APDPReduction] = OpponentOnly, [EffectId.JowlsOfDarkDemise] = OpponentOnly,
        [EffectId.Transform] = SelfOnly, [EffectId.DestroyCardAfterTimer] = SelfOnly,
        [EffectId.Teleport] = Hidden(TargetKind.Self, "This card teleports"),
        [EffectId.SummonCopyOfCard] = Hidden(TargetKind.Area, "Next to your leader"),
        [EffectId.SetSummoningPower] = Hidden(TargetKind.Player, "Always your summoning power"),
        [EffectId.SummonAgain] = Hidden(TargetKind.Player, "Always you"), [EffectId.DiscardHands] = Hidden(TargetKind.Player, "Always the opponent"),
        [EffectId.TerrainChange] = AreaOnly,
    };

    static readonly Dictionary<EffectId, TargetSpec> destruction = new Dictionary<EffectId, TargetSpec> {
        [EffectId.Destruction] = Cards(new byte[] { BattlingOpponent, 0x1E }, "Battling opponent = the monster that destroyed it"),
        [EffectId.APDPReduction] = Cards(Join(CardModes, new[] { BattlingOpponent })),
        [EffectId.SetSpellbindTimer] = CardsOrOpponent,
        [EffectId.BuffMonsterBy1kFor1kLP] = Cards(CardModes),
        [EffectId.AlterLifePoints] = new TargetSpec(TargetKind.Player, null, OwnOrEnemy, "Whose LP changes"),
        [EffectId.Revive] = Hidden(TargetKind.Self, "Revives this card"), [EffectId.ReturnToDeck] = SelfOnly,
        [EffectId.SetSummoningPower] = Hidden(TargetKind.Player, "Always the opponent's summoning power"),
        [EffectId.SummonAgain] = Hidden(TargetKind.Player, "Always you"),
        [EffectId.ReviveHighestAttackForCost] = Hidden(TargetKind.Player, "The highest-ATK monsters of your graveyard, or of your opponent's when stronger"),
        [EffectId.SummonCopyOfCard] = Hidden(TargetKind.Area, "The area set in Extra Data"), [EffectId.JowlsOfDarkDemise] = Hidden(TargetKind.Area, "The area set in Extra Data"),
        [EffectId.TerrainChange] = AreaOnly,
    };

    static readonly Dictionary<EffectId, TargetSpec> producerByScope = new Dictionary<EffectId, TargetSpec> {
        [EffectId.SetSummoningPower] = new TargetSpec(TargetKind.Player, null, OwnOrEnemy,
            "Own side = your summoning power (as its Flip effect), Enemy side = the opponent's (as its Destruction effect)"),
    };


    static readonly Dictionary<EffectId, TargetSpec> magic = new Dictionary<EffectId, TargetSpec> {
        [EffectId.SetSpellbindTimer] = Cards(CardModes), [EffectId.FlipAndSpellbind] = Cards(CardModes), [EffectId.Flip] = Cards(CardModes), [EffectId.RevealTypes] = Cards(CardModes),
        [EffectId.APDPBuff] = Cards(CardModes), [EffectId.SwapAllAttackAndDefense] = Cards(CardModes), [EffectId.BuffDP] = Cards(CardModes), [EffectId.ShiftPosition] = Cards(CardModes),
        [EffectId.TransformCardKind] = Cards(CardModes), [EffectId.ReturnToDeck] = Cards(CardModes),
        [EffectId.Destruction] = Cards(CardModes),
        [EffectId.Teleport] = Cards(Join(CardModes, new[] { Leader }), "Leader = your leader"),
        [EffectId.RevoltOrSteal] = Cards(new byte[] { 0x21, ChooseTarget }, "Choose target always picks among enemy cards"),
        [EffectId.Revive] = new TargetSpec(TargetKind.Special, new byte[] { 0x1D, 0x1E, 0x1F }, AnySide, "Target = card class, scope = whose graveyard"),
        [EffectId.AlterLifePoints] = new TargetSpec(TargetKind.Player, new byte[] { NoCardTarget, PerOpponentCard }, OwnOrEnemy, "Whose LP changes; target 0x32 = amount per enemy card"),
        [EffectId.TerrainChange] = Hidden(TargetKind.Area, "Squares around this card"),
        [EffectId.MagicalLab] = Hidden(TargetKind.Area, "Swaps the terrain of a random Labyrinth square and this card's square (from a monster: it stays, now on Labyrinth)"),
        [EffectId.RevealHand] = Hidden(TargetKind.Player, "Always the opponent's hand"),
        [EffectId.MagicalNeutralizingForceField] = Hidden(TargetKind.Special, "Every face-up trap on both sides"),
        [EffectId.SummonAgain] = Hidden(TargetKind.Player, "Always you"), [EffectId.StealSP] = Hidden(TargetKind.Player, "Always the opponent"),
        [EffectId.EarthshakerEffect] = RuleOnly, [EffectId.Ritual] = Hidden(TargetKind.Special, "The ritual's sacrifices"),
    };


    static readonly Dictionary<SlotEffect, TargetSpec> routed = new Dictionary<SlotEffect, TargetSpec> {
        [new SlotEffect(EffectSlot.Flip, EffectId.Destruction)] = Cards(Join(CardModes, new[] { BattlingOpponent, RandomNotSelf })),
        [new SlotEffect(EffectSlot.Flip, EffectId.AlterLifePoints)] = new TargetSpec(TargetKind.Player, new byte[] { NoCardTarget, PerOpponentCard }, OwnOrEnemy,
            "Whose LP changes; target 0x32 = amount per enemy card (as the spell)"),
        [new SlotEffect(EffectSlot.Flip, EffectId.Revive)] = new TargetSpec(TargetKind.Special, new byte[] { 0x1D, 0x1E, 0x1F }, AnySide,
            "Target = card class, scope = whose graveyard. Spells from your / both graveyards: native; Monsters, All cards or " +
            "the enemy graveyard: as the spell. Only on the owner's turn; the card goes next to the leader"),
        [new SlotEffect(EffectSlot.Flip, EffectId.ReturnToDeck)] = Cards(Join(CardModes, new[] { BattlingOpponent, SelfMode }),
            "Battling opponent / this card: native Flip, only that one card goes back. Any other target runs as the spell " +
            "(Unified Effects): every matching card on the chosen sides goes back, and the Target Engine targets (ATK / DEF " +
            "X, Female, card number, random) are offered"),
        [new SlotEffect(EffectSlot.Flip, EffectId.Teleport)] = Cards(Join(CardModes, new[] { Leader, BattlingOpponent }),
            "Not read when this card teleports itself. Battling opponent = the monster it battles (only when flipped in a battle)"),
        [new SlotEffect(EffectSlot.Destruction, EffectId.AlterLifePoints)] = new TargetSpec(TargetKind.Player, new byte[] { NoCardTarget, PerOpponentCard }, OwnOrEnemy,
            "Whose LP changes; target 0x32 = amount per enemy card (as the spell)"),
        [new SlotEffect(EffectSlot.Destruction, EffectId.Revive)] = new TargetSpec(TargetKind.Special, new byte[] { SelfMode, 0x1D, 0x1E, 0x1F }, AnySide,
            "This card: it revives itself (native). Monsters / Spells / All cards: the player picks that class from the graveyard " +
            "set by the scope, as the spell (only on the owner's turn; the card goes next to the leader)"),
        [new SlotEffect(EffectSlot.Destruction, EffectId.ReturnToDeck)] = Cards(Join(CardModes, new[] { SelfMode, BattlingOpponent }),
            "This card: native, only this card goes back. Battling opponent = the monster that destroyed it. Any other " +
            "target runs as the spell (Unified Effects): every " +
            "matching card on the chosen sides goes back, and the Target Engine targets (ATK / DEF X, Female, card number, " +
            "random) are offered"),
        [new SlotEffect(EffectSlot.Nature, EffectId.AlterLifePoints)] = new TargetSpec(TargetKind.Player, new byte[] { NoCardTarget, PerOpponentCard }, OwnOrEnemy,
            "Own side: you gain LP each Standby (native). Enemy side or target 0x32 (amount per enemy card): as the spell each Standby"),
        [new SlotEffect(EffectSlot.Attack, EffectId.AlterLifePoints)] = new TargetSpec(TargetKind.Player, new byte[] { NoCardTarget, PerOpponentCard }, OwnOrEnemy,
            "Own side: this card's owner, during the battle (native). Enemy side or target 0x32 (amount per enemy card): as the " +
            "spell, just before the battle"),
        [new SlotEffect(EffectSlot.Attack, EffectId.Destruction)] = new TargetSpec(TargetKind.Battle, TypeModes, OwnOrEnemy,
            "Fires only if this card (Own side) or the monster it battles (Enemy side) is the chosen type; destroys the monster " +
            "it battles"),
    };

    public static bool Routes(EffectSlot slot, Effect effect)
    {
        if (!EffectCapabilities.UnifiedEffectsApplied || effect.Bytes[1] == 0xFF)
        {
            return false;
        }
        const int tenRandom = (int)SearchArea.TenRandomSpots;
        int mode = effect.Bytes[0] & 0x3F, scope = effect.Bytes[0] >> 6, upper = effect.EffectDataUpper;
        return new SlotEffect(slot, effect.EffectId) switch {
            { Slot: EffectSlot.Attack, Id: EffectId.Destruction } => upper == tenRandom,
            { Slot: EffectSlot.Attack, Id: EffectId.AlterLifePoints } => scope == 2 || mode == PerOpponentCard,
            { Slot: EffectSlot.Flip, Id: EffectId.Destruction } => mode is not (BattlingOpponent or RandomNotSelf) &&
                upper is (int)SearchArea.WholeField or (int)SearchArea.SameRowOrColumn || upper == tenRandom,
            { Slot: EffectSlot.Flip, Id: EffectId.AlterLifePoints } => mode == PerOpponentCard,
            { Slot: EffectSlot.Flip, Id: EffectId.Revive } => mode is Monsters or AllCards || scope == 2,
            { Slot: EffectSlot.Flip, Id: EffectId.ReturnToDeck } => mode is not (BattlingOpponent or SelfMode),
            { Slot: EffectSlot.Flip, Id: EffectId.Teleport } => upper is not ((int)SearchArea.EnemySummoningArea or (int)SearchArea.AllySummoningArea),
            { Slot: EffectSlot.Destruction, Id: EffectId.Destruction } => upper == tenRandom,
            { Slot: EffectSlot.Destruction, Id: EffectId.AlterLifePoints } => mode == PerOpponentCard,
            { Slot: EffectSlot.Destruction, Id: EffectId.Revive or EffectId.ReturnToDeck } => mode != SelfMode,
            { Slot: EffectSlot.Nature, Id: EffectId.AlterLifePoints } => scope == 2 || mode == PerOpponentCard,
            _ => engineRoutes.TryGetValue(new SlotEffect(slot, effect.EffectId), out byte[]? modes) && Array.IndexOf(modes, (byte)mode) >= 0
        };
    }

    static readonly byte[] EngineOnly = { CardNumber, 0x24, 0x25, 0x37, 0x39, 0x3A, 0x31, RandomNotSelf, SelfMode };
    static readonly byte[] EngineOnlyNumbered = { 0x31, RandomNotSelf, SelfMode };

    // 0x263930 Ta_Manage_ActEfc; 0x2517D0 Ta_Manage_DestructionEfc
    static readonly Dictionary<SlotEffect, byte[]> engineRoutes = new Dictionary<SlotEffect, byte[]> {
        [new SlotEffect(EffectSlot.Flip, EffectId.APDPBuff)] = EngineOnlyNumbered,
        [new SlotEffect(EffectSlot.Flip, EffectId.Flip)] = EngineOnlyNumbered,
        [new SlotEffect(EffectSlot.Flip, EffectId.SetSpellbindTimer)] = EngineOnly,
        [new SlotEffect(EffectSlot.Flip, EffectId.RevealTypes)] = EngineOnly,
        [new SlotEffect(EffectSlot.Flip, EffectId.ShiftPosition)] = EngineOnly,
        [new SlotEffect(EffectSlot.Flip, EffectId.TransformCardKind)] = EngineOnly,
        [new SlotEffect(EffectSlot.Destruction, EffectId.SetSpellbindTimer)] = EngineOnly,
    };

    static readonly TargetSpec ByCard = Hidden(TargetKind.Rule, "Set by the card: the game does not read Target or scope here");

    static readonly TargetSpec TrapRule = Hidden(TargetKind.Rule, "Traps: the trigger and the target are fixed by the effect id");

    static readonly TargetSpec NotRun = Hidden(TargetKind.Rule, "The game does not run this effect here, so nothing is read");

    // 0x252EC0 Ta_Do_Magic; 0x24CA40 SearchUnitByRange
    static readonly EffectId[] EngineIds = {
        EffectId.Destruction, EffectId.APDPBuff, EffectId.SetSpellbindTimer, EffectId.Flip, EffectId.RevealTypes,
        EffectId.SwapAllAttackAndDefense, EffectId.BuffDP, EffectId.ShiftPosition, EffectId.ReturnToDeck, EffectId.Teleport,
        EffectId.TransformCardKind, EffectId.FlipAndSpellbind
    };

    static readonly byte[] EngineModes = { CardNumber, 0x24, 0x25, 0x37, 0x39, 0x3A, 0x31, RandomNotSelf };

    public static bool EngineCapable(EffectSlot slot, EffectId effectId)
    {
        if (!EffectCapabilities.UnifiedEffectsApplied || Array.IndexOf(EngineIds, effectId) < 0)
        {
            return false;
        }
        return slot == EffectSlot.Magic || slot == EffectSlot.Destruction && effectId == EffectId.Destruction ||
               EffectCapabilities.IsBridged(slot, effectId);
    }

    static bool EngineCapable(EffectSlot slot, Effect effect, EffectOverrideEntry? entry)
    {
        return EngineCapable(slot, effect.EffectId) ||
               EffectCapabilities.UnifiedEffectsApplied && Array.IndexOf(EngineIds, effect.EffectId) >= 0 &&
               (EffectOverrides.HasSpellSemantics(entry, slot, effect.EffectId) || RoutesWithTarget(slot, effect));
    }

    static bool RoutesWithTarget(EffectSlot slot, Effect effect) =>
        Routes(slot, effect) && effect.EffectDataUpper != (int)SearchArea.TenRandomSpots;

    static byte[] EngineModesFor(EffectSlot slot) => slot == EffectSlot.Magic ? EngineModes : Join(EngineModes, new[] { SelfMode });

    public static bool NeedsEngine(EffectSlot slot, Effect effect)
    {
        byte mode = (byte)(effect.Bytes[0] & 0x3F);
        return effect.Bytes[1] != 0xFF && (EngineCapable(slot, effect, FindOverride(effect)) &&
                                           Array.IndexOf(EngineModesFor(slot), mode) >= 0 || NeedsStatusEngine(slot, effect));
    }

    static readonly EffectId[] StatusEngineIds = {
        EffectId.IncreasedMovement, EffectId.GrantImmunityToSpells, EffectId.APDPBuff, EffectId.APDPReduction, EffectId.BuffDP
    };
    static readonly byte[] StatusModes = Join(CardModes, new[] { SelfMode, CardNumber, (byte)0x24, (byte)0x25, (byte)0x37, (byte)0x39, (byte)0x3A, (byte)0x31 });
    static readonly byte[] StatusStatModes = StatusModes.Where(m => m is not (0x20 or 0x21)).ToArray();

    static TargetSpec? StatusEngineSpec(EffectId id) => id switch {
        EffectId.IncreasedMovement => Cards(StatusModes, "Thunder or All cards on both sides: native. Any other target or side: Target Engine"),
        EffectId.GrantImmunityToSpells => Cards(StatusModes, "Dragon on both sides: native. Any other target or side: Target Engine (immune to enemy spells)"),
        EffectId.APDPBuff or EffectId.APDPReduction or EffectId.BuffDP => Cards(StatusStatModes, "ATK / DEF targets compare printed ATK / DEF plus equip bonuses"),
        _ => null
    };

    static bool StatusEngineRow(EffectSlot slot, Effect effect, EffectOverrideEntry? entry)
    {
        return EffectCapabilities.UnifiedEffectsApplied && slot == EffectSlot.Nature &&
               Array.IndexOf(StatusEngineIds, effect.EffectId) >= 0 &&
               !EffectOverrides.FiresEachStandby(entry, effect.EffectId);
    }

    public static bool NeedsStatusEngine(EffectSlot slot, Effect effect)
    {
        if (!StatusEngineRow(slot, effect, FindOverride(effect)))
        {
            return false;
        }
        byte mode = (byte)(effect.Bytes[0] & 0x3F);
        int scope = effect.Bytes[0] >> 6;
        return effect.EffectId switch {
            EffectId.IncreasedMovement => !(scope == 3 && mode is (byte)SearchMode.Thunder or AllCards),
            EffectId.GrantImmunityToSpells => !(scope == 3 && mode == (byte)SearchMode.Dragon),
            _ => Array.IndexOf(NatureStatModes, mode) < 0
        };
    }

    public static bool ThresholdInLower(EffectId id) => id is EffectId.Destruction or EffectId.Teleport;

    public static EffectSlot MagicRowSlot(int row)
    {
        foreach (CardConstant card in CardConstant.List)
        {
            if (card.Kind / 32 != 0 && card.EffectId == row)
            {
                return EffectParameterInfo.SlotForKind(card.Kind);
            }
        }
        return EffectSlot.Magic;
    }

    public static TargetSpec Get(EffectSlot slot, Effect effect)
    {
        TargetSpec spec = EffectCapabilities.UnifiedEffectsApplied ? Unified(slot, effect, FindOverride(effect)) : Vanilla(slot, effect);
        return effect.EffectId == EffectId.RevealTypes ? RevealChoices(spec) : spec;
    }

    static TargetSpec RevealChoices(TargetSpec spec)
    {
        if (spec.Kind != TargetKind.Cards || spec.Modes == null)
        {
            return spec;
        }
        return spec with {
            Modes = spec.Modes.Where(m => m <= 0x13 || m == 0x1F).ToArray(),
            Scopes = spec.Scopes == null ? null : new byte[] { 0x80 }
        };
    }

    public static TargetSpec Vanilla(EffectSlot slot, Effect effect)
    {
        return slot switch {
            EffectSlot.LimitedTrap or EffectSlot.PowerUp => ByCard,
            EffectSlot.FullTrap => TrapRule,
            _ => NativeTable(slot)?.GetValueOrDefault(effect.EffectId) ?? NotRun
        };
    }

    public static TargetSpec Unified(EffectSlot slot, Effect effect, EffectOverrideEntry? entry)
    {
        TargetSpec spec = SpellPath(slot, effect, entry) ?? ProducerPath(slot, effect) ??
                          routed.GetValueOrDefault(new SlotEffect(slot, effect.EffectId)) ??
                          (StatusEngineRow(slot, effect, entry) ? StatusEngineSpec(effect.EffectId) : null) ?? Vanilla(slot, effect);
        if (spec.Modes != null && EngineCapable(slot, effect, entry))
        {
            spec = spec with { Modes = Join(spec.Modes, EngineModesFor(slot)) };
        }
        if (spec.Modes != null && engineRoutes.TryGetValue(new SlotEffect(slot, effect.EffectId), out byte[]? engineModes) &&
            EffectCapabilities.UnifiedEffectsApplied)
        {
            string names = engineModes == EngineOnly ? "card number, ATK / DEF X, Female, random, this card" : "Female, random, this card";
            spec = spec with {
                Modes = Join(spec.Modes, engineModes),
                Hint = JoinHints(spec.Hint, $"Native: the other targets. {names}: runs as the spell (Unified Effects), with " +
                                            "spell targeting and animation")
            };
        }
        return spec;
    }

    static Dictionary<EffectId, TargetSpec>? NativeTable(EffectSlot slot) => slot switch {
        EffectSlot.Attack => attack,
        EffectSlot.Movement => movement,
        EffectSlot.Nature => nature,
        EffectSlot.Flip => flip,
        EffectSlot.Destruction => destruction,
        EffectSlot.Magic => magic,
        _ => null
    };

    static bool SpellRow(EffectSlot slot, EffectId effectId, EffectOverrideEntry? entry)
    {
        if (!EffectCapabilities.UnifiedEffectsApplied || !magic.ContainsKey(effectId))
        {
            return false;
        }
        return EffectCapabilities.IsBridged(slot, effectId) || slot switch {
            EffectSlot.Nature => EffectOverrides.FiresEachStandby(entry, effectId),
            EffectSlot.Flip => EffectOverrides.HasSpellSemantics(entry, slot, effectId),
            EffectSlot.Destruction => effectId == EffectId.Destruction || EffectOverrides.HasSpellSemantics(entry, slot, effectId),
            _ => false
        };
    }

    public static EffectSlot? ReadsAs(EffectSlot slot, Effect effect)
    {
        if (RunsAsSpell(slot, effect))
        {
            return EffectSlot.Magic;
        }
        return EffectCapabilities.Producer(slot, effect);
    }

    // 0x263930 Ta_Manage_ActEfc; 0x2517D0 Ta_Manage_DestructionEfc
    static TargetSpec? ProducerPath(EffectSlot slot, Effect effect)
    {
        if (EffectCapabilities.ScopeSelectsProducer(slot, effect.EffectId))
        {
            return producerByScope.GetValueOrDefault(effect.EffectId);
        }
        return EffectCapabilities.Producer(slot, effect) switch {
            EffectSlot.Flip => FlipProducerSpec(slot, effect.EffectId),
            EffectSlot.Destruction => destruction.GetValueOrDefault(effect.EffectId),
            _ => null
        };
    }

    static TargetSpec? FlipProducerSpec(EffectSlot slot, EffectId id)
    {
        if (!flip.TryGetValue(id, out TargetSpec? spec))
        {
            return null;
        }
        return slot switch {
            EffectSlot.Attack when spec.Modes?.Contains(BattlingOpponent) == true =>
                spec with { Hint = JoinHints(spec.Hint, "Battling opponent = the monster it fights") },
            EffectSlot.Destruction when spec.Modes?.Contains(BattlingOpponent) == true =>
                spec with { Hint = JoinHints(spec.Hint, "Battling opponent = the monster that destroyed it") },
            EffectSlot.Movement or EffectSlot.Nature when spec.Modes != null =>
                spec with { Modes = spec.Modes.Where(m => m != BattlingOpponent).ToArray() },
            _ => spec
        };
    }

    // 0x252EC0 Ta_Do_Magic
    public static bool RunsAsSpell(EffectSlot slot, Effect effect)
    {
        if (!EffectCapabilities.UnifiedEffectsApplied ||
            slot is not (EffectSlot.Attack or EffectSlot.Movement or EffectSlot.Nature or EffectSlot.Flip or EffectSlot.Destruction))
        {
            return false;
        }
        if (Routes(slot, effect))
        {
            return true;
        }
        EffectOverrideEntry? entry = FindOverride(effect);
        if (!SpellRow(slot, effect.EffectId, entry))
        {
            return false;
        }
        byte mode = (byte)(effect.Bytes[0] & 0x3F);
        bool forced = EffectOverrides.HasSpellSemantics(entry, slot, effect.EffectId);
        return new SlotEffect(slot, effect.EffectId) switch {
            { Slot: EffectSlot.Flip or EffectSlot.Destruction } when forced => mode != NoCardTarget,
            { Slot: EffectSlot.Flip } when !EffectCapabilities.IsBridged(EffectSlot.Flip, effect.EffectId) => mode != NoCardTarget,
            { Slot: EffectSlot.Destruction, Id: EffectId.Destruction } => mode is not (BattlingOpponent or 0x1E) &&
                                                              !(mode == 0x1F && NativeDestruction1FRow(effect)),
            { Slot: EffectSlot.Destruction, Id: EffectId.RevoltOrSteal } => mode != BattlingOpponent,
            _ => true
        };
    }

    // 0x25234C Ta_Manage_DestructionEfc
    static bool NativeDestruction1FRow(Effect effect)
    {
        foreach (int cardNo in new[] { 0x1FD, 0x1FA })
        {
            if (cardNo < CardConstant.List.Count && CardConstant.List[cardNo].EffectId is var row &&
                row < Effects.MonsterEffectsList.Count && Array.IndexOf(Effects.MonsterEffectsList[row].Effects, effect) >= 0)
            {
                return true;
            }
        }
        return false;
    }

    // 0x252EC0 Ta_Do_Magic
    static TargetSpec? SpellPath(EffectSlot slot, Effect effect, EffectOverrideEntry? entry)
    {
        EffectId id = effect.EffectId;
        if (!SpellRow(slot, id, entry) || !magic.TryGetValue(id, out TargetSpec? spell))
        {
            return null;
        }
        if (id == EffectId.Teleport)
        {
            // 0x254638 Ta_Do_Magic
            spell = spell with { Hint = JoinHints(spell.Hint, "Targets move to a free square next to this monster (else next to its Leader)") };
        }
        switch (slot)
        {
            case EffectSlot.Attack:
                return WithBattlingOpponent(spell, "Runs just before the battle; Battling opponent = the monster it fights");
            case EffectSlot.Movement:
            case EffectSlot.Nature:
                return spell;
            case EffectSlot.Flip:
                return WithBattlingOpponent(spell, "Battling opponent = the monster it battles (only when flipped in a battle)");
            case EffectSlot.Destruction:
                if (EffectOverrides.HasSpellSemantics(entry, slot, effect.EffectId))
                {
                    return WithBattlingOpponent(spell, "Battling opponent = the monster that destroyed it");
                }
                if (id == EffectId.Destruction)
                {
                    return Cards(Join(CardModes, new[] { BattlingOpponent }),
                        "Battling opponent = the monster that destroyed it; other targets except Spells run as the spell");
                }
                return id == EffectId.RevoltOrSteal ? Cards(new byte[] { BattlingOpponent, (byte)SearchMode.HighestAttackMonster, ChooseTarget },
                        "Battling opponent = the monster that destroyed it; choose target: the owner picks an enemy card")
                    : WithBattlingOpponent(spell, "Battling opponent = the monster that destroyed it");
            default:
                return null;
        }
    }

    static string JoinHints(string a, string b) => a.Length == 0 ? b : $"{a}. {b}";

    static TargetSpec WithBattlingOpponent(TargetSpec spell, string hint)
    {
        return spell.Kind == TargetKind.Cards && spell.Modes != null
            ? spell with { Modes = Join(spell.Modes, new[] { BattlingOpponent }), Hint = JoinHints(spell.Hint, hint) }
            : spell;
    }

    static EffectOverrideEntry? FindOverride(Effect effect)
    {
        for (int row = 0; row < Effects.NonMonsterEffectsList.Count && row < 256; row++)
        {
            if (ReferenceEquals(Effects.NonMonsterEffectsList[row], effect))
            {
                return EffectOverrides.Find(true, row, 0);
            }
        }
        for (int row = 0; row < Effects.MonsterEffectsList.Count; row++)
        {
            int slot = Array.IndexOf(Effects.MonsterEffectsList[row].Effects, effect);
            if (slot >= 0)
            {
                return EffectOverrides.Find(false, row, slot);
            }
        }
        return null;
    }
}
