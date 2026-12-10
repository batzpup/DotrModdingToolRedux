using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ImGuiNET;
namespace DotrModdingTool2IMGUI;

public class RandomiserWindow : IImGuiWindow
{
    ImFontPtr monoSpaceFont = FontManager.GetFont(FontManager.FontFamily.NotoSansJP, 32);

    [JsonInclude] bool randomiseStartingDecks;
    [JsonInclude] bool randomiseOpponentDecks;
    [JsonInclude] bool randomiseCardAcquisition;
    [JsonInclude] bool randomiseMaps;
    [JsonInclude] bool randomiseHiddenCardLocation;
    [JsonInclude] bool randomiseHiddenCardValue;
    [JsonInclude] bool randomiseLeaderRanks;
    [JsonInclude] bool randomiseLeaderAbilities;
    [JsonInclude] bool randomiseCardATKDEF;
    [JsonInclude] bool balancedRandom;
    [JsonInclude] bool lowPowerLevelRandom;
    [JsonInclude] bool randomiseMonsterEffects;
    [JsonInclude] bool randomiseMagicEffects;
    [JsonInclude] bool randomisePowerUpValues;
    [JsonInclude] bool randomiseMapsTiles;
    [JsonInclude] bool randomiseOpponentLeaderRanks;
    [JsonInclude] bool randomiseSummoningPower;
    [JsonInclude] bool randomiseAttributes;
    [JsonInclude] bool randomiseKinds;
    [JsonInclude] bool randomiseRareDrop;
    [JsonInclude] bool randomiseReincarnation;
    [JsonInclude] bool randomiseSlots;
    [JsonInclude] bool balancedDeckCorrectAmount = true;
    [JsonInclude] bool randomiseDecks;
    [JsonInclude] bool strongBossDeck;
    [JsonInclude] bool swapTiles = true;
    [JsonInclude] bool hasRandomised = false;
    [JsonInclude] bool banSpecificCards;
    [JsonInclude] bool banForPlayerOnly = false;
    [JsonInclude] bool banForEnemyOnly = false;
    [JsonInclude] bool bossesBypassBan;
    [JsonInclude] bool randomiseAI = false;
    [JsonInclude] bool randomiseEquip = false;
    [JsonInclude] bool randomiseStrongOnToon;
    [JsonInclude] bool randomiseMusic = false;
    [JsonInclude] bool SpBasedOnPower;
    [JsonInclude] bool bRecommendedExp;
    [JsonInclude] bool bRandomiseTerrainStatValues;
    [JsonInclude] bool bRoundValuesTo50 = true;

    [JsonInclude] bool bRandomiseStartingSp;
    [JsonInclude] bool bRandomiseSpRecovery;
    [JsonInclude] bool bRandomiseHealth;
    [JsonInclude] bool bSameResourceValues = false;
    [JsonInclude] bool bDuelResources;
    [JsonInclude] bool bSameValuesPerSide;

    [JsonInclude] bool regenerateCardText;
    [JsonInclude] int strongOnToonChance = 20;
    [JsonInclude] int maxCrushTiles = 16;
    [JsonInclude] int maxLabTiles = 16;
    [JsonInclude] int maxToonTiles = 49;

    [JsonInclude] int monsterCount = 25;
    [JsonInclude] int magicCount = 5;
    [JsonInclude] int trapCount = 5;
    [JsonInclude] int equipCount = 3;
    [JsonInclude] int ritualCount = 2;
    [JsonInclude] int randomEffectChance = 15;
    [JsonInclude] int randomMagicChance = 15;
    [JsonInclude] int maxRandomRank = 12;
    [JsonInclude] int maxLeaderAbilities = 16;
    [JsonInclude] int weakLeaderAbilityChance = 30;
    [JsonInclude] int strongLeaderAbilityChance = 30;
    [JsonInclude] int OPLeaderAbilityChance = 30;
    [JsonInclude] int bannedDcLimit = 255;
    [JsonInclude] int bannedLevelLimit = 12;
    [JsonInclude] int bannedDefLimit = 4000;
    [JsonInclude] int bannedAtkLimit = 4000;

    [JsonInclude] int EquipPercentChance = 10;
    [JsonInclude] int slotChance = 50;
    [JsonInclude] int rareChance = 10;
    [JsonInclude] int reincChance = 50;

    //Default delta Random Values
    [JsonInclude] bool randomSPRange;
    [JsonInclude] bool randomAtkDefRange;
    [JsonInclude] int powerUpDelta = 1000;
    [JsonInclude] int defenseDelta = 1000;
    [JsonInclude] int attackDelta = 1000;
    [JsonInclude] int levelDelta = 3;

    //Cap style random
    [JsonInclude] bool randomSPCap;
    [JsonInclude] bool randomAtkDefCap;

    [JsonInclude] int levelCap = 12;
    [JsonInclude] int attackCap = 8000;
    [JsonInclude] int defenseCap = 8000;

    [JsonInclude] bool bBreakDefaultLpCap;
    [JsonInclude] int maxStartingLP = 9999;
    [JsonInclude] int maxStartingSp = 12;
    [JsonInclude] int maxSpRecovery = 12;
    [JsonInclude] int minStartingSp = 0;
    [JsonInclude] int minSpRecovery = 1;

    [JsonInclude] int minimumTerrainValue = 100;
    [JsonInclude] int maximumTerrainValue = 1000;
    [JsonInclude] HashSet<int> bannedCards = new HashSet<int>();

    Random _random;
    int _seed;


    string weakLeaderAbilitiesTooltip = null;
    string strongLeaderAbilitiesTooltip = null;
    string opLeaderAbilitiesTooltip = null;

    List<ModdedStringName> bannedCardFilteredList = new List<ModdedStringName>();
    HashSet<ModdedStringName> selectedCards = new HashSet<ModdedStringName>();
    int currentBannedCardIndex = 0;
    string cardSearch = "";
    int? bannedCardToRemove = null;
    string SearchSortField = "ID";
    bool SearchAscending = true;
    GeneralEditorWindow _generalEditorWindow;

    Dictionary<int, DeckLeaderRank> leaderRanksOriginal = new Dictionary<int, DeckLeaderRank>();
    public ImGuiModalPopup modalPopup = new ImGuiModalPopup();
    bool ignoreConfirmation;

    Dictionary<int, string> originalEffectTexts = new Dictionary<int, string>();

    const string toonText = "<SPECIAL POWER UP>\nStrong in TOON terrain!\n";
    List<int> bossDecks = new List<int>() { 27, 45, 46, 47 };
    List<(int index, float strength)> strongestMonsters = new List<(int index, float strength)>();
    List<(int index, byte deckCost)> strongestSpells = new List<(int index, byte deckCost)>();
    List<(int index, byte deckCost)> strongestTraps = new List<(int index, byte deckCost)>();

    List<DeckLeaderAbilityType> weakLeaderAbilities = new List<DeckLeaderAbilityType>() {
        DeckLeaderAbilityType.FriendlyIncreasedStrength,
        DeckLeaderAbilityType.WeakenSpecificEnemyType,
        DeckLeaderAbilityType.FriendlyMovementBoost,
        DeckLeaderAbilityType.LevelCostReduction,
        DeckLeaderAbilityType.DestinyDraw
    };

    List<DeckLeaderAbilityType> strongLeaderAbilities = new List<DeckLeaderAbilityType>() {
        DeckLeaderAbilityType.FriendlyImprovedResistance,
        DeckLeaderAbilityType.ExtendedSupportRange,
        DeckLeaderAbilityType.LPRecovery,
        DeckLeaderAbilityType.TerrainChange,
    };

    List<DeckLeaderAbilityType> OPLeaderAbilities = new List<DeckLeaderAbilityType>() {
        DeckLeaderAbilityType.OpenCard,
        DeckLeaderAbilityType.DestroySpecificEnemyType,
        DeckLeaderAbilityType.SpellbindSpecificEnemyType,
        DeckLeaderAbilityType.DirectDamageHalved,
        DeckLeaderAbilityType.IncreasedMovement
    };

    RandomiserChangeLog changeLog;

    int[] recommendedExpValues = new int[12] { 100, 200, 300, 400, 600, 800, 1000, 1400, 1800, 2400, 3400, 5000 };

    // Ready Notice Colors
    Vector4 ModifierColor = new Vector4(0.00f, 0.80f, 0.00f, 1.00f);
    Vector4 WarningColor = new Vector4(1.00f, 0.50f, 0.00f, 1.00f);
    
    public RandomiserWindow(GeneralEditorWindow generalEditorWindow)
    {
        EditorWindow.OnIsoLoaded += FilterAndSort;
        EditorWindow.OnIsoLoaded += LoadLeaderRanks;
        _generalEditorWindow = generalEditorWindow;

        CreateLeaderAbilityTooltips();

    }

    void CreateLeaderAbilityTooltips()
    {
        StringBuilder tooltipBuilder = new StringBuilder();
        tooltipBuilder.Clear().Append("Weak leader abilities:\n");
        for (int i = 0; i < weakLeaderAbilities.Count; i++)
        {
            if (i > 0)
                tooltipBuilder.Append('\n');
            tooltipBuilder.Append(weakLeaderAbilities[i].ToString());
        }
        weakLeaderAbilitiesTooltip = tooltipBuilder.ToString();

        tooltipBuilder.Clear().Append("Strong leader abilities:\n");
        for (int i = 0; i < strongLeaderAbilities.Count; i++)
        {
            if (i > 0)
                tooltipBuilder.Append('\n');
            tooltipBuilder.Append(strongLeaderAbilities[i].ToString());
        }
        strongLeaderAbilitiesTooltip = tooltipBuilder.ToString();

        tooltipBuilder.Clear().Append("OP leader abilities:\n");
        for (int i = 0; i < OPLeaderAbilities.Count; i++)
        {
            if (i > 0)
                tooltipBuilder.Append('\n');
            tooltipBuilder.Append(OPLeaderAbilities[i].ToString());
        }
        opLeaderAbilitiesTooltip = tooltipBuilder.ToString();
    }

    void LoadLeaderRanks()
    {
        for (var index = 0; index < Deck.DeckList.Count; index++)
        {
            leaderRanksOriginal[index] = Deck.DeckList[index].DeckLeader.Rank;
        }
    }

    public void Render()
    {
        ImGui.PushFont(monoSpaceFont);
        if (!DataAccess.Instance.IsIsoLoaded)
        {
            ImGui.Text($"Please load ISO file");
            ImGui.PopFont();
            return;
        }

        Vector2 RDMPad = new Vector2(6, 0);
        
        ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Orange).value);
        ImGui.TextWrapped(
            "Using the Randomiser turns all AI into DMK unless you randomise AI, " +
            "as DMK is the most versatile and least likely to brick.\n" +
            "It also makes Deck Cost meaningless, as it removes DC rules on all battles.");
        ImGui.PopStyleColor();
        
        ImGui.Separator();
        
        ImGui.Text("Press [Randomise] after selecting your settings. You also can input a (32-bit unsigned) custom Seed.");
        
        if (ImGui.Button("Randomise"))
        {
            if (_seed == 0)
            {
                _seed = RandomNumberGenerator.GetInt32(0, int.MaxValue) + 1;
            }
            _random = new Random(_seed);
            changeLog = new RandomiserChangeLog();
            changeLog.Seed = _seed;

            //Const must happen before Deck , Leader Ranks must happen after decks
            if (balancedRandom && !balancedDeckCorrectAmount)
            {
                modalPopup.Show("Must have exactly 40 cards in balanced random");
                return;
            }
            //DO all cards editing together
            RandomiseCardConstData();
            RandomiseLeaderData();
            //Required Second pass 
            FixEquipTargets();
            //Do deck iterator together
            RandomiseDecks();
            RandomiseLeaderRanks();
            //Others
            RandomiseMaps();
            ChangeAllAi();
            RandomiseMusic();
            _generalEditorWindow.DeckEditorWindow.UpdateDeckData();
            ChangeDuelResources();
            SetRecommendedExpValues();
            RandomiseTerrainStatValues();
            if (regenerateCardText)
            {
                for (int i = 0; i < CardConstant.List.Count; i++)
                {
                    StringEditor.StringTable[StringEditor.CardEffectTextOffsetStart + i] = EffectTextGenerator.Generate(i);
                }
            }
            foreach (var card in bannedCards)
            {
                changeLog.BannedCards.Add(Card.GetNameByIndex(card).Current);
            }
            hasRandomised = true;
            if (hasRandomised)
            {
                GameplayPatchesWindow.Instance.CurrentRule = (int)DcRules.NoCheckAll;
                GameplayPatchesWindow.Instance.bAllKindsExtraSlots = true;
                if (!GameplayPatchesWindow.Instance.bMaxCardLimitInDeck)
                {
                    GameplayPatchesWindow.Instance.bMaxCardLimitInDeck = true;
                    GameplayPatchesWindow.Instance.maxCardLimitInDeck = 9;
                }
            }
            if (!ignoreConfirmation)
            {
                modalPopup.Show("Randomised Successful", "Randomiser");
            }
            if (!Directory.Exists("Logs"))
            {
                Directory.CreateDirectory("Logs");
            }

            var options = new JsonSerializerOptions {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };
            string changeLogText = JsonSerializer.Serialize(changeLog, options);
            File.WriteAllText($"Logs/Changelog_{_seed}.json", changeLogText);
            File.WriteAllText($"Logs/Changelog_{_seed}.txt", changeLog.ToReadableFormat());
        }
        ImGui.SameLine();
        ImGui.Dummy(RDMPad);
        ImGui.SameLine();
        ImGui.Text("Seed :");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(ImGui.CalcTextSize("2147483647 ").X);
        if (ImGui.InputInt("##RandomiserSeed", ref _seed, 0, 0, ImGuiInputTextFlags.CharsDecimal))
        {
            _seed = Math.Clamp(_seed, 0, int.MaxValue);
        }
        ImGui.SameLine();
        if (ImGui.Button("Reset"))
        {
            _seed = 0;
        }
        ImGui.SameLine();
        ImGui.Dummy(RDMPad);
        ImGui.SameLine();
        ImGui.Checkbox("Hide randomise confirmation", ref ignoreConfirmation);


        modalPopup.Draw();
        ImGui.Separator();


        if (ImGui.BeginChild("LeftHalfPanel", ImGui.GetContentRegionAvail(),
                ImGuiChildFlags.Border | ImGuiChildFlags.AlwaysAutoResize))
        {
        }

        ImGui.PushStyleColor(ImGuiCol.Text, ModifierColor);
        ImGui.Checkbox("Round all Stat values", ref bRoundValuesTo50);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("All random ATK/DEF values should be divisible by 50\n" +
                                                    "Includes Card Properties, Terrain buffs and Powerup data");
        ImGui.PopStyleColor();
        
        ImGui.Checkbox("Randomise Decks", ref randomiseDecks);
        if (randomiseDecks)
        {
            ImGui.Indent();
            ImGui.Checkbox("Randomise Starter Decks", ref randomiseStartingDecks);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomise Leaders and Cards in Starter Decks");
            ImGui.Checkbox("Randomise Enemy Decks", ref randomiseOpponentDecks);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomise Leaders and Cards in Enemy Decks");
            if (randomiseOpponentDecks)
            {
                ImGui.Indent();
                ImGui.Checkbox("Strong boss enemies", ref strongBossDeck);
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip("Boss enemies pull from a selected pool for stronger cards\n" +
                                     "Bosses are Yugi, Seto, and MFL (both sides)");
                ImGui.Unindent();
            }
            ImGui.Checkbox("Balanced Decks", ref balancedRandom);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip("Guarantee set amounts of Monster and Spell Cards in Decks. (Decks must add up to 40 Cards.)");
            if (balancedRandom)
            {
                ImGui.Indent();
                if (ImGui.SliderInt("Monsters", ref monsterCount, 0, 40))
                {
                }
                if (ImGui.SliderInt("Magic Spells", ref magicCount, 0, 40))
                {
                }
                if (ImGui.SliderInt("Power-Ups", ref equipCount, 0, 20))
                {
                }
                if (ImGui.SliderInt("Traps", ref trapCount, 0, 20))
                {
                }
                if (ImGui.SliderInt("Rituals", ref ritualCount, 0, 10))
                {
                }
                int totalCount = monsterCount + magicCount + equipCount + trapCount + ritualCount;
                balancedDeckCorrectAmount = (totalCount == 40);
                if (!balancedDeckCorrectAmount)
                {
                    ImGui.TextColored(new GuiColour(Color.Red).value, "Error : Decks do not add up to 40 Cards.");
                }
                ImGui.Unindent();
            }
            ImGui.Checkbox("Limit Starter Deck power level", ref lowPowerLevelRandom);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Disallow cards beyond specified ATK, DEF, Level or DC");
            if (lowPowerLevelRandom)
            {
                ImGui.Indent();
                if (ImGui.InputInt("Max ATK", ref bannedAtkLimit, 100, 1000))
                {
                    bannedAtkLimit = Math.Clamp(bannedAtkLimit, 0, 9999);
                }
                if (ImGui.InputInt("Max DEF", ref bannedDefLimit, 100, 1000))
                {
                    bannedDefLimit = Math.Clamp(bannedDefLimit, 0, 9999);
                }
                if (ImGui.SliderInt("Max SP", ref bannedLevelLimit, 1, 12))
                {
                }

                if (ImGui.SliderInt("Max DC", ref bannedDcLimit, 0, 255))
                {
                }
                ImGui.Unindent();
            }
            ImGui.Unindent();
        }

        ImGui.Checkbox("Randomise Card Availability", ref randomiseCardAcquisition);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Randomises how cards can be acquired\n" +
                             "If a card has no valid way to get, it will default to Slot Rare");

        if (randomiseCardAcquisition)
        {
            ImGui.Indent();
            if (ImGui.Checkbox("Randomise Graveyard Slots", ref randomiseSlots))
            {
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises whether cards appear in the Slots");
            if (randomiseSlots)
            {
                ImGui.SliderInt("% Chance (Graveyard Slots)", ref slotChance, 0, 100);
            }
            
            if (ImGui.Checkbox("Randomise Slot Rare", ref randomiseRareDrop))
            {
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises whether cards appear as Three-in-a-Row Specials");
            if (randomiseRareDrop)
            {
                ImGui.SliderInt("% Chance (Slot Rare)", ref rareChance, 0, 100);
            }
            
            if (ImGui.Checkbox("Randomise Reincarnation", ref randomiseReincarnation))
            {
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises whether cards appear in Reincarnation pools");
            if (randomiseReincarnation)
            {
                ImGui.SliderInt("% Chance (Reincarnation)", ref reincChance, 0, 100);
            }
            
            ImGui.Unindent();
        }


        ImGui.Checkbox("Randomise AI", ref randomiseAI);


        ImGui.Checkbox("Randomise Duel Resources", ref bDuelResources);
        if (bDuelResources)
        {
            ImGui.Indent();
            ImGui.PushStyleColor(ImGuiCol.Text, ModifierColor);
            ImGui.Checkbox("Same random value for all Duels", ref bSameResourceValues);
            ImGui.Checkbox("Same random value for each side", ref bSameValuesPerSide);
            ImGui.PopStyleColor();
            
            //-----
            ImGui.Checkbox("Randomise Initial Summoning Power", ref bRandomiseStartingSp);

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("Changes the amount of SP at the start of a Duel");
            }

            if (bRandomiseStartingSp)
            {
                ImGui.Indent();
                ImGui.SliderInt("Min. Initial SP", ref minStartingSp, 0, 12);
                ImGui.SliderInt("Max. Initial SP", ref maxStartingSp, 0, 12);
                ImGui.Unindent();
            }

            //-----
            ImGui.Checkbox("Randomise Summoning Power Recharge", ref bRandomiseSpRecovery);
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("Changes the amount of SP regained every turn");
            }
            if (bRandomiseSpRecovery)
            {
                ImGui.Indent();
                ImGui.SliderInt("Min. SP Recharge", ref minSpRecovery, 1, 12);
                ImGui.SliderInt("Max. SP Recharge", ref maxSpRecovery, 1, 12);
                ImGui.Unindent();
            }

            //-----
            ImGui.Checkbox("Randomise Initial LP", ref bRandomiseHealth);
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(@"Change LP at Duel Start. (Always rounds to nearest 100.)");
            }

            if (bRandomiseHealth)
            {
                ImGui.Indent();
                if (ImGui.Checkbox("Break 9999 cap", ref bBreakDefaultLpCap))
                {
                    if (!bBreakDefaultLpCap && maxStartingLP > 9999)
                    {
                        maxStartingLP = 9999;
                    }
                }
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip(@"Increases LP Cap up to 32000");
                if (ImGui.InputInt("Max. Starting LP", ref maxStartingLP, 100, 500, ImGuiInputTextFlags.CharsDecimal))
                {
                    if (bBreakDefaultLpCap)
                    {
                        maxStartingLP = Math.Clamp(maxStartingLP, 1000, 32000);
                    }
                    else
                    {
                        maxStartingLP = Math.Clamp(maxStartingLP, 1000, 9999);
                    }
                }
                ImGui.Unindent();
            }


            ImGui.Unindent();

        }
        
        ImGui.Checkbox("Randomise Maps", ref randomiseMaps);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises which Map is assigned to which Duelist");
        if (randomiseMaps)
        {
        }
        
        ImGui.Checkbox("Randomise Map Tiles", ref randomiseMapsTiles);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises Terrain on existing Maps");
        if (randomiseMapsTiles)
        {
            ImGui.Indent();
            if (ImGui.SliderInt("Max CRUSH tiles", ref maxCrushTiles, 0, 49))
            {
            }
            if (ImGui.SliderInt("Max LABYRINTH tiles", ref maxLabTiles, 0, 49))
            {
            }
            if (ImGui.SliderInt("Max TOON tiles", ref maxToonTiles, 0, 49))
            {
            }
            if (ImGui.Checkbox("Swap Terrain types", ref swapTiles))
            {
            }
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(
                    "If enabled all tiles of a certain type are replaced with another type rather than being true random\nE.g all sea is replace with mountains");
            ImGui.Unindent();
        }
        
        // Moving Treasure modding below Map
        ImGui.Checkbox("Randomise Treasure location", ref randomiseHiddenCardLocation);
        ImGui.Checkbox("Randomise Treasure rewards", ref randomiseHiddenCardValue);
        
        ImGui.Checkbox("Randomise Enemy Leader Ranks", ref randomiseOpponentLeaderRanks);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises the Leader Ranks of your opponents");

        ImGui.Checkbox("Randomise Starter Leader Ranks", ref randomiseLeaderRanks);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises the Leader Ranks of your starter options");
        if (randomiseLeaderRanks)
        {
            ImGui.Indent();
            if (ImGui.SliderInt("Max random Rank", ref maxRandomRank, 0, 12))
            {
            }
            ImGui.Unindent();
        }

        ImGui.Checkbox("Randomise Leader Abilities", ref randomiseLeaderAbilities);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(
                "Randomise the Leader Abilities a card can have\n" +
                "Each monster will roll once for each valid Leader Ability it can get\n" +
                "Ranks at which they unlock Abilities also randomise");
        if (randomiseLeaderAbilities)
        {
            ImGui.Indent();
            if (ImGui.SliderInt("Max number of abilities ", ref maxLeaderAbilities, 0, 16))
            {
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("The max amount of Leader Abilities a card can get");

            if (ImGui.SliderInt("% Chance (Weak Pool)", ref weakLeaderAbilityChance, 0, 100))
            {
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(weakLeaderAbilitiesTooltip);

            if (ImGui.SliderInt("% Chance (Strong Pool)", ref strongLeaderAbilityChance, 0, 100))
            {
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip($"{strongLeaderAbilitiesTooltip}");

            if (ImGui.SliderInt("% Chance (Strongest Pool)", ref OPLeaderAbilityChance, 0, 100))
            {
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(opLeaderAbilitiesTooltip);
            ImGui.Unindent();
        }
        ImGui.Checkbox("Randomise Card ATK/DEF", ref randomiseCardATKDEF);
        if (randomiseCardATKDEF)
        {
            ImGui.Indent();
            ImGui.PushStyleColor(ImGuiCol.Text, WarningColor);
            ImGui.Text("You can only pick one");
            ImGui.PopStyleColor();
            
            if (ImGui.Checkbox("Randomise ATK/DEF in Range", ref randomAtkDefRange))
            {
                randomAtkDefCap = false;
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("+ or - X value on the cards original ATK/DEF values");
            if (randomAtkDefRange)
            {
                ImGui.Indent();
                if (ImGui.InputInt("ATK Range", ref attackDelta, 100, 1000))
                {
                    attackDelta = Math.Clamp(attackDelta, 0, 9999);
                }
                if (ImGui.InputInt("DEF Range", ref defenseDelta, 100, 1000))
                {
                    defenseDelta = Math.Clamp(defenseDelta, 0, 9999);
                }
                ImGui.Unindent();
            }
            
            if (ImGui.Checkbox("Randomise ATK/DEF with Cap", ref randomAtkDefCap))
            {
                randomAtkDefRange = false;
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Completely random values that can't go past X value");
            if (randomAtkDefCap)
            {
                ImGui.Indent();
                if (ImGui.InputInt("ATK Limit", ref attackCap, 50, 100))
                {
                    attackCap = Math.Clamp(attackCap, 0, 8000);
                }
                if (ImGui.InputInt("DEF Limit", ref defenseCap, 50, 100))
                {
                    defenseCap = Math.Clamp(defenseCap, 0, 8000);
                }
                ImGui.Unindent();
            }
            ImGui.Unindent();
        }

        ImGui.Checkbox("Randomise Card Summoning Power", ref randomiseSummoningPower);
        if (randomiseSummoningPower)
        {
            ImGui.Indent();
            ImGui.PushStyleColor(ImGuiCol.Text, WarningColor);
            ImGui.Text("You can only pick one");
            ImGui.PopStyleColor();
            
            if (ImGui.Checkbox("Randomise SP in range", ref randomSPRange))
            {
                randomSPCap = false;
                SpBasedOnPower = false;
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("+ or - X value on the cards original Cost/Summoning Power");

            if (randomSPRange)
            {
                ImGui.Indent();
                if (ImGui.SliderInt("Max SP difference", ref levelDelta, 0, 12))
                {
                }
                ImGui.Unindent();
            }
            if (ImGui.Checkbox("Randomise SP with cap", ref randomSPCap))
            {
                randomSPRange = false;
                SpBasedOnPower = false;
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Completely random values that can't go past X Cost/Summoning Power");
            if (randomSPCap)
            {
                ImGui.Indent();
                if (ImGui.SliderInt("Card SP Limit", ref levelCap, 0, 12))
                {
                }
                ImGui.Unindent();
            }
            if (ImGui.Checkbox("Normalise SP / Assign SP based on power", ref SpBasedOnPower))
            {
                randomSPRange = false;
                randomSPCap = false;
            }
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(@"ATK and DEF combined
0-699 = 1 star
700-1399 = 2 star
1400-2099 = 3 star
2100-2799 = 4 star
2800-3499 = 5 star
3500-4199 = 6 star
4200-4899 = 7 star
4900-5599 = 8 star
5600-6299 = 9 star
6300-6999 = 10 star
7000-8000 = 11 star
>8000 = 12 star 
");
            ImGui.Unindent();
        }

        ImGui.Checkbox("Randomise Monster Attributes", ref randomiseAttributes);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Gives Monsters a random Attribute : Fire, Earth, Water..");
        ImGui.Checkbox("Randomise Monster Types", ref randomiseKinds);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises Monsters to other Monster Types");

        ImGui.Checkbox("Randomise valid Power-ups", ref randomiseEquip);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises what equips will work");
        if (randomiseEquip)
        {
            ImGui.SliderInt("% Chance (for each Power-up)", ref EquipPercentChance, 0, 100);
            {
            }
        }
        ImGui.Checkbox("Randomise Power-up values", ref randomisePowerUpValues);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Gives Power-ups with ATK/DEF increase a random value within a range of X of its original value");
        if (randomisePowerUpValues)
        {
            ImGui.Indent();
            if (ImGui.InputInt("Max Difference", ref powerUpDelta, 100, 1000))
            {
                powerUpDelta = Math.Clamp(powerUpDelta, 0, 9999);
            }
            ImGui.Unindent();
        }

        ImGui.Checkbox("Ban specific cards", ref banSpecificCards);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Banned cards cannot be randomised into by you or opponents");
        if (banSpecificCards)
        {
            ImGui.Indent();
            ImGui.PushStyleColor(ImGuiCol.Text, ModifierColor);
            if (ImGui.Checkbox("Ban for player only", ref banForPlayerOnly))
            {
                banForEnemyOnly = false;
            }
            ImGui.SameLine();
            if (ImGui.Checkbox("Ban for enemy only", ref banForEnemyOnly))
            {
                banForPlayerOnly = false;
            }
            ImGui.SameLine();
            ImGui.Checkbox("Bosses can have banned cards", ref bossesBypassBan);
            ImGui.PopStyleColor();
            
            RenderCardSearch();
            
            ImGui.Text("Banned Cards");
            ImGui.SameLine();
            if (ImGui.Button("Clear"))
            {
                bannedCards.Clear();
            }
            ImGui.SetNextItemWidth(ImGui.CalcTextSize("Winged Dragon, Guardian of the Fortress #1 Remove").X);
            if (ImGui.BeginListBox("##BannedCards"))
            {
                foreach (var cardID in bannedCards)
                {
                    ImGui.PushID(cardID);
                    ImGui.Text(Card.GetNameByIndex(cardID).Current);
                    ImGui.SameLine();
                    if (ImGui.Button("X"))
                    {
                        bannedCardToRemove = cardID;
                    }
                    ImGui.PopID();
                }
                ImGui.EndListBox();
            }
            if (bannedCardToRemove.HasValue)
            {
                bannedCards.Remove(bannedCardToRemove.Value);
            }
            bannedCardToRemove = null;
            ImGui.Unindent();
        }


        if (bRandomiseTerrainStatValues)
        {
            ImGui.Indent();
            if (ImGui.InputInt("Min terrain value", ref minimumTerrainValue, 100, 100, ImGuiInputTextFlags.CharsDecimal))
            {
                minimumTerrainValue = Math.Clamp(minimumTerrainValue, 0, 9999);
            }
            if (ImGui.InputInt("Max terrain value", ref maximumTerrainValue, 100, 100, ImGuiInputTextFlags.CharsDecimal))
            {
                maximumTerrainValue = Math.Clamp(maximumTerrainValue, 0, 9999);
            }
            ImGui.Unindent();
        }
        ImGui.Checkbox("Use recommended randomiser exp values", ref bRecommendedExp);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(@"NCO:  0
2LT:  100
1LT:  200
CPT:  300
MAJ:  400
LTC:  600
COL:  800
BG:   1000
RADM: 1400
VADM: 1800
ADM:  2400
SADM: 3400
SD:   5000");




        ImGui.Separator();
        ImGui.TextColored(new GuiColour(Color.Red).value, "Use a fresh ISO everytime when using these,\n" +
                                                                "otherwise strings become incorrect");
        ImGui.Separator();

        ImGui.Checkbox("Randomise Monster Effects", ref randomiseMonsterEffects);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(@"Gives Monsters a % chance to get assigned a random monster effect. ");
        if (randomiseMonsterEffects)
        {
            ImGui.SliderInt("% Chance (Random Monster Effect)", ref randomEffectChance, 1, 100);
        }
        
        ImGui.Checkbox("Randomise Magic Effects", ref randomiseMagicEffects);
        // Flip Effects are still in progress
        //if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises the effect of a Magic Spell with another Magic or Flip Monster Effect");
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises the effect of a Magic Spell with another Magic effect");

        if (randomiseMagicEffects)
        {
            ImGui.SliderInt("% Chance (Random Magic Effect)", ref randomMagicChance, 1, 100);
        }
        
        ImGui.Checkbox("Randomise Strong on TOON", ref randomiseStrongOnToon);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Randomises whether Monsters are strong on TOON");
        if (randomiseStrongOnToon)
        {
            ImGui.SliderInt("% Chance (Strong on TOON)", ref strongOnToonChance, 0, 100);
        }

        ImGui.Checkbox("Regenerate Card Text", ref regenerateCardText);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("After randomising, auto generates the text of every card from its new data.\nOverwrites all card text, including cards marked Exclude from Generate All.");

        ImGui.Checkbox("Randomise enemy background music tracks", ref randomiseMusic);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Not recommended because it forces Fast Intro mod to work");
        ImGui.EndChild();
        ImGui.PopFont();
    }

    void RandomiseTerrainStatValues()
    {
        if (bRandomiseTerrainStatValues)
        {
            GameplayPatchesWindow.Instance.bTerrainBuff = true;
            if (bRoundValuesTo50)
            {
                GameplayPatchesWindow.Instance.terrainBuffAmount =
                    (int)Math.Round(GetRandomValue(minimumTerrainValue, maximumTerrainValue + 1) / 50f) * 50;
                changeLog.DuelChanges.TerrainBuff = GameplayPatchesWindow.Instance.terrainBuffAmount;
            }
            else
            {
                GameplayPatchesWindow.Instance.terrainBuffAmount = GetRandomValue(minimumTerrainValue, maximumTerrainValue + 1);
                changeLog.DuelChanges.TerrainBuff = GameplayPatchesWindow.Instance.terrainBuffAmount;
            }

        }
    }

    void SetRecommendedExpValues()
    {
        if (bRecommendedExp)
        {
            GameplayPatchesWindow.rankExp = recommendedExpValues;
            changeLog.DuelChanges.ExpChanges = recommendedExpValues.ToList();
        }
    }

    void ChangeDuelResources()
    {
        if (!bRandomiseStartingSp && !bRandomiseSpRecovery && !bRandomiseHealth)
            return;


        int sp = GetRandomValue(minStartingSp, maxStartingSp + 1);
        int SpRecovery = GetRandomValue(minSpRecovery, maxSpRecovery + 1);
        int LP = (int)Math.Round(GetRandomValue(1000, maxStartingLP + 1) / 100f) * 100;

        for (int i = 0; i < 21; i++)
        {

            if (!bSameResourceValues)
            {
                sp = GetRandomValue(minStartingSp, maxStartingSp + 1);
                SpRecovery = GetRandomValue(minSpRecovery, maxSpRecovery + 1);
                LP = (int)Math.Round(GetRandomValue(1000, maxStartingLP + 1) / 100f) * 100;
            }
            if (bRandomiseStartingSp)
            {


                GameplayPatchesWindow.Instance.whiteDuelResource[i].SummonPower = (byte)sp;
                if (!bSameValuesPerSide)
                {
                    sp = GetRandomValue(minStartingSp, maxStartingSp + 1);
                }
                GameplayPatchesWindow.Instance.redDuelResource[i].SummonPower = (byte)sp;
                GameplayPatchesWindow.Instance.bCustomResources = true;

                changeLog.DuelChanges.StartingSp = sp;

            }
            if (bRandomiseSpRecovery)
            {

                GameplayPatchesWindow.Instance.whiteDuelResource[i].SummonRecharge = (byte)SpRecovery;
                if (!bSameValuesPerSide)
                {
                    SpRecovery = GetRandomValue(minSpRecovery, maxSpRecovery + 1);
                }
                GameplayPatchesWindow.Instance.redDuelResource[i].SummonRecharge = (byte)SpRecovery;
                GameplayPatchesWindow.Instance.bCustomResources = true;
                changeLog.DuelChanges.SpRecovery = SpRecovery;
            }
            if (bRandomiseHealth)
            {

                if (LP > 9999)
                {

                    GameplayPatchesWindow.Instance.bChangeLpCap = true;
                    GameplayPatchesWindow.Instance.lpCap = 32000;
                }

                GameplayPatchesWindow.Instance.whiteDuelResource[i].LP = (ushort)LP;
                if (!bSameValuesPerSide)
                {
                    LP = (int)Math.Round(GetRandomValue(1000, maxStartingLP + 1) / 100f) * 100;
                }

                if (LP > 9999)
                {

                    GameplayPatchesWindow.Instance.bChangeLpCap = true;
                    GameplayPatchesWindow.Instance.lpCap = 32000;
                }

                GameplayPatchesWindow.Instance.redDuelResource[i].LP = (ushort)LP;
                GameplayPatchesWindow.Instance.bCustomResources = true;

                changeLog.DuelChanges.StartingLp = LP;
            }
        }
    }

    void RandomiseMusic()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return;
        }
        if (randomiseMusic)
        {

            HashSet<int> bannedMusic = new HashSet<int> { 1, 6, 23, 39, 42, 43 };
            foreach (var key in MusicEditorWindow.Instance.DuelistMusic.Keys)
            {

                MusicEditorWindow.Instance.DuelistMusic[key] = GetRandomValue(2, 45);
                while (bannedMusic.Contains(MusicEditorWindow.Instance.DuelistMusic[key]))
                {
                    MusicEditorWindow.Instance.DuelistMusic[key] = GetRandomValue(2, 45);


                }
                changeLog.MusicChanges.Add(new MusicChange(MusicEditorWindow.MusicTargets[key].Current,
                    MusicEditorWindow.musicTracks[MusicEditorWindow.Instance.DuelistMusic[key] - 1]));
            }
            MusicEditorWindow.Instance.bSaveMusicChanges = true;
            GameplayPatchesWindow.Instance.bSaveMusic = true;
        }
    }


    void ChangeAllAi()
    {

        if (randomiseAI)
        {

            foreach (var enemy in Enemies.EnemyList)
            {
                int randomValue = GetRandomValue(0, Enemies.EnemyList.Count);
                while (randomValue == 5 || randomValue == 16)
                {
                    randomValue = GetRandomValue(0, Enemies.EnemyList.Count);
                }
                enemy.AiId = Enemies.EnemyList[randomValue].AiId;

                if (Enemies.EnemyNameList.Contains(enemy.Name))
                {
                    changeLog.AiChanges.Add(new AiChange(enemy.Name.Default, Enemies.EnemyNameList[enemy.AiId].Default));
                }

            }
        }
        else if (randomiseDecks)
        {
            foreach (var enemy in Enemies.EnemyList)
            {
                enemy.AiId = Enemies.EnemyList[22].AiId;
                changeLog.AiChanges.Add(new AiChange(enemy.Name.Default, Enemies.EnemyList[22].AiName));
            }
        }
    }

    void RandomiseLeaderData()
    {
        if (!randomiseLeaderAbilities)
            return;


        var abilityValidations = new Dictionary<DeckLeaderAbilityType, Func<StartingDeckData.StarterDeckDataEnums.Kind, bool>> {
            { DeckLeaderAbilityType.TerrainChange, ValidForTerrainChange },
            { DeckLeaderAbilityType.LevelCostReduction, ValidForCostReduction },
            { DeckLeaderAbilityType.SpellbindSpecificEnemyType, ValidForSpellbindEnemy },
            { DeckLeaderAbilityType.WeakenSpecificEnemyType, ValidForWeakenEnemy },
            { DeckLeaderAbilityType.DestroySpecificEnemyType, ValidForDestroyEnemy },

        };

        foreach (var deckLeaderAbilityInstance in CardDeckLeaderAbilities.MonsterAbilities)
        {
            int assignedAbilities = 0;
            StartingDeckData.StarterDeckDataEnums.Kind cardKind =
                (StartingDeckData.StarterDeckDataEnums.Kind)CardConstant.Monsters[deckLeaderAbilityInstance.CardId].CardKind.Id + 1;
            for (int i = 0; i < deckLeaderAbilityInstance.Abilities.Length; i++)
            {
                deckLeaderAbilityInstance.Abilities[i].SetEnabled(false);
            }

            for (int i = 0; i < deckLeaderAbilityInstance.Abilities.Length && assignedAbilities < maxLeaderAbilities; i++)
            {
                if (i == 3 || i == 16 || i > 17)
                    continue;
                DeckLeaderAbilityType currentAbility = (DeckLeaderAbilityType)i;
                if (currentAbility is DeckLeaderAbilityType.HiddenCard or DeckLeaderAbilityType.DestinyDraw)
                {
                    deckLeaderAbilityInstance.Abilities[i].SetEnabled(true);
                    deckLeaderAbilityInstance.Abilities[i].RankRequired = 1;
                    assignedAbilities++;

                    changeLog.CardChanges[Card.GetNameByIndex(deckLeaderAbilityInstance.CardId).Current].LeaderAbilities.Add(new LeaderAbilityChange(
                        currentAbility.ToString(),
                        ((DeckLeaderRank)deckLeaderAbilityInstance.Abilities[i].RankRequired).ToString()));
                    continue;
                }
                bool isValid = true;
                if (abilityValidations.TryGetValue(currentAbility, out var validationFunc))
                {
                    isValid = validationFunc(cardKind);
                }

                if (isValid)
                {
                    assignedAbilities++;
                    int chanceToEnable = weakLeaderAbilityChance;

                    if (weakLeaderAbilities.Contains(currentAbility))
                    {
                        chanceToEnable = weakLeaderAbilityChance;
                    }
                    else if (strongLeaderAbilities.Contains(currentAbility))
                    {
                        chanceToEnable = strongLeaderAbilityChance;
                    }
                    else if (OPLeaderAbilities.Contains(currentAbility))
                    {
                        chanceToEnable = OPLeaderAbilityChance;
                    }
                    if (RandomBoolIn100(chanceToEnable))
                    {
                        deckLeaderAbilityInstance.Abilities[i].SetEnabled(true);
                        deckLeaderAbilityInstance.Abilities[i].RankRequired = GetRandomValue(1, 13);
                        changeLog.CardChanges[Card.GetNameByIndex(deckLeaderAbilityInstance.CardId).Current].LeaderAbilities.Add(new LeaderAbilityChange(
                            currentAbility.ToString(),
                            ((DeckLeaderRank)deckLeaderAbilityInstance.Abilities[i].RankRequired).ToString()));
                    }
                }
            }
        }
    }

    bool ValidForCostReduction(StartingDeckData.StarterDeckDataEnums.Kind kind)
    {
        switch (kind)
        {
            case StartingDeckData.StarterDeckDataEnums.Kind.Dragon:
            case StartingDeckData.StarterDeckDataEnums.Kind.Beast_Warrior:
            case StartingDeckData.StarterDeckDataEnums.Kind.Winged_Beast:
            case StartingDeckData.StarterDeckDataEnums.Kind.Fish:
            case StartingDeckData.StarterDeckDataEnums.Kind.Sea_Serpent:
            case StartingDeckData.StarterDeckDataEnums.Kind.Machine:
            case StartingDeckData.StarterDeckDataEnums.Kind.Immortal:
                return true;
            default:
                return false;
        }
    }

    bool ValidForTerrainChange(StartingDeckData.StarterDeckDataEnums.Kind kind)
    {
        switch (kind)
        {

            case StartingDeckData.StarterDeckDataEnums.Kind.Spellcaster:
            case StartingDeckData.StarterDeckDataEnums.Kind.Fiend:
            case StartingDeckData.StarterDeckDataEnums.Kind.Insect:
            case StartingDeckData.StarterDeckDataEnums.Kind.Dinosaur:
            case StartingDeckData.StarterDeckDataEnums.Kind.Aqua:
            case StartingDeckData.StarterDeckDataEnums.Kind.Immortal:
                return true;
            default:
                return false;
        }
    }

    bool ValidForSpellbindEnemy(StartingDeckData.StarterDeckDataEnums.Kind kind)
    {
        switch (kind)
        {
            case StartingDeckData.StarterDeckDataEnums.Kind.Plant:
            case StartingDeckData.StarterDeckDataEnums.Kind.Pyro:
            case StartingDeckData.StarterDeckDataEnums.Kind.Reptile:
            case StartingDeckData.StarterDeckDataEnums.Kind.Fairy:
                return true;
            default:
                return false;
        }
    }

    bool ValidForWeakenEnemy(StartingDeckData.StarterDeckDataEnums.Kind kind)
    {
        switch (kind)
        {
            case StartingDeckData.StarterDeckDataEnums.Kind.Spellcaster:
            case StartingDeckData.StarterDeckDataEnums.Kind.Zombie:
            case StartingDeckData.StarterDeckDataEnums.Kind.Warrior:
            case StartingDeckData.StarterDeckDataEnums.Kind.Beast:
            case StartingDeckData.StarterDeckDataEnums.Kind.Winged_Beast:
            case StartingDeckData.StarterDeckDataEnums.Kind.Fiend:
            case StartingDeckData.StarterDeckDataEnums.Kind.Insect:
            case StartingDeckData.StarterDeckDataEnums.Kind.Reptile:
            case StartingDeckData.StarterDeckDataEnums.Kind.Fish:
            case StartingDeckData.StarterDeckDataEnums.Kind.Thunder:
            case StartingDeckData.StarterDeckDataEnums.Kind.Aqua:
            case StartingDeckData.StarterDeckDataEnums.Kind.Pyro:
                return true;
            default:
                return false;
        }
    }

    bool ValidForDestroyEnemy(StartingDeckData.StarterDeckDataEnums.Kind kind)
    {
        switch (kind)
        {
            case StartingDeckData.StarterDeckDataEnums.Kind.Fairy:
            case StartingDeckData.StarterDeckDataEnums.Kind.Reptile:
            case StartingDeckData.StarterDeckDataEnums.Kind.Pyro:
            case StartingDeckData.StarterDeckDataEnums.Kind.Rock:
            case StartingDeckData.StarterDeckDataEnums.Kind.Plant:
                return true;
            default:
                return false;
        }
    }

    public int GetRandomValue(int minValue, int maxValue)
    {
        return _random.Next(minValue, maxValue);
    }

    bool RandomBoolIn100(int percentChanceTrue)
    {
        return GetRandomValue(1, 101) <= percentChanceTrue;
    }

    void RandomiseLeaderRanks()
    {
        if (!randomiseLeaderRanks && !randomiseOpponentLeaderRanks)
            return;
        for (var index = 0; index < Deck.DeckList.Count; index++)
        {
            if (randomiseLeaderRanks && index < 17)
            {
                Deck.DeckList[index].DeckLeader.Rank = (DeckLeaderRank)GetRandomValue(1, 13);
                changeLog.DeckChanges.TryAdd(Deck.NamePrefix(index), new DeckChange());
                DeckChange currentChange = changeLog.DeckChanges[Deck.NamePrefix(index)];
                currentChange.LeaderRank = Deck.DeckList[index].DeckLeader.Rank.ToString();
            }
            else if (randomiseOpponentLeaderRanks && index >= 27)
            {
                if (strongBossDeck && IsBossEnemy(index))
                {
                    Deck.DeckList[index].DeckLeader.Rank = DeckLeaderRank.SD;
                    changeLog.DeckChanges.TryAdd(Deck.CharacterNameDictionary[index], new DeckChange());
                    DeckChange currentChange = changeLog.DeckChanges[Deck.NamePrefix(index)];
                    currentChange.LeaderRank = Deck.DeckList[index].DeckLeader.Rank.ToString();
                }
                else
                {
                    Deck.DeckList[index].DeckLeader.Rank = (DeckLeaderRank)GetRandomValue(1, 13);
                    changeLog.DeckChanges.TryAdd(Deck.CharacterNameDictionary[index], new DeckChange());
                    DeckChange currentChange = changeLog.DeckChanges[Deck.NamePrefix(index)];
                    currentChange.LeaderRank = Deck.DeckList[index].DeckLeader.Rank.ToString();
                }

            }
            else
            {
                Deck.DeckList[index].DeckLeader.Rank = leaderRanksOriginal[index];
            }
        }
    }

    bool IsBossEnemy(int index)
    {
        if (bossDecks.Contains(index))
        {
            return true;
        }
        return false;
    }

    void RandomiseDecks()
    {
        int[] exodiaLimbs = { 54, 55, 56, 57 };
        if (strongBossDeck)
        {
            GetStrongCards();
        }
        if (randomiseDecks)
        {
            if (balancedRandom)
            {
                for (var deckIndex = 0; deckIndex < Deck.DeckList.Count; deckIndex++)
                {
                    int currentMonsterCount = 0;
                    int currentMagicCount = 0;
                    int currentEquipCount = 0;
                    int currentTrapCount = 0;
                    int currentRitualCount = 0;
                    bool isExodiaLeader = false;
                    Deck? deck = Deck.DeckList[deckIndex];

                    if (randomiseStartingDecks && deckIndex < 17)
                    {
                        deck.DeckLeader = CreateRandomCard("monster", true, DeckLeaderRank.LT2);
                        if (deck.DeckLeader.CardConstant.Index == 58)
                        {
                            isExodiaLeader = true;
                        }
                        changeLog.DeckChanges.TryAdd(Deck.NamePrefix(deckIndex), new DeckChange());
                        changeLog.DeckChanges[Deck.NamePrefix(deckIndex)].LeaderChange = deck.DeckLeader.Name.Current;

                    }
                    else if (randomiseOpponentDecks && deckIndex >= 27)
                    {
                        deck.DeckLeader = CreateRandomCard("monster", false, leaderRanksOriginal[deckIndex]);
                        if (deck.DeckLeader.CardConstant.Index == 58)
                        {
                            isExodiaLeader = true;
                        }
                        changeLog.DeckChanges.TryAdd(Deck.CharacterNameDictionary[deckIndex], new DeckChange());
                        changeLog.DeckChanges[Deck.CharacterNameDictionary[deckIndex]].LeaderChange = deck.DeckLeader.Name.Current;
                    }
                    int exodiaLimbsAdded = 0;
                    if (isExodiaLeader)
                    {

                        for (int i = 0; i < exodiaLimbs.Length && exodiaLimbsAdded < 4; i++)
                        {
                            deck.CardList[exodiaLimbsAdded] = new DeckCard(CardConstant.List[exodiaLimbs[i]], 0);
                            string deckName = deckIndex < 17 ? Deck.NamePrefix(deckIndex) : Deck.CharacterNameDictionary[deckIndex];
                            changeLog.DeckChanges[deckName].CardsAdded.Add(CardConstant.List[exodiaLimbs[i]].Name.Current);
                            exodiaLimbsAdded++;
                            currentMonsterCount++;

                        }
                    }
                    Dictionary<int, int> CurrentDeckCardCount = new Dictionary<int, int>();
                    for (var deckSlot = exodiaLimbsAdded; deckSlot < deck.CardList.Count; deckSlot++)
                    {
                        if (randomiseStartingDecks)
                        {
                            if (deckIndex < 17)
                            {
                                if (currentMonsterCount < monsterCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "monster", true, deckIndex);
                                    currentMonsterCount++;
                                }
                                else if (currentMagicCount < magicCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "spell", true, deckIndex);
                                    currentMagicCount++;
                                }
                                else if (currentEquipCount < equipCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "equip", true, deckIndex);
                                    currentEquipCount++;
                                }
                                else if (currentTrapCount < trapCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "trap", true, deckIndex);
                                    currentTrapCount++;
                                }
                                else if (currentRitualCount < ritualCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "ritual", true, deckIndex);
                                    currentRitualCount++;
                                }
                            }
                        }
                        if (randomiseOpponentDecks)
                        {
                            if (deckIndex >= 27)
                            {
                                if (currentMonsterCount < monsterCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "monster", false, deckIndex);
                                    currentMonsterCount++;
                                }
                                else if (currentMagicCount < magicCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "spell", false, deckIndex);
                                    currentMagicCount++;
                                }
                                else if (currentEquipCount < equipCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "equip", false, deckIndex);
                                    currentEquipCount++;
                                }
                                else if (currentTrapCount < trapCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "trap", false, deckIndex);
                                    currentTrapCount++;
                                }
                                else if (currentRitualCount < ritualCount)
                                {
                                    FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "ritual", false, deckIndex);
                                    currentRitualCount++;
                                }
                            }
                        }
                    }
                }
            }
            else
            {

                Dictionary<int, int> CurrentDeckCardCount = new Dictionary<int, int>();
                for (var deckIndex = 0; deckIndex < Deck.DeckList.Count; deckIndex++)
                {
                    bool isExodiaLeader = false;
                    int exodiaLimbsAdded = 0;
                    Deck? deck = Deck.DeckList[deckIndex];
                    if (randomiseStartingDecks && deckIndex < 17)
                    {
                        deck.DeckLeader = CreateRandomCard("monster", true, DeckLeaderRank.LT2);
                        if (deck.DeckLeader.CardConstant.Index == 58)
                        {
                            isExodiaLeader = true;
                        }
                        changeLog.DeckChanges.TryAdd(Deck.NamePrefix(deckIndex), new DeckChange());
                        changeLog.DeckChanges[Deck.NamePrefix(deckIndex)].LeaderChange = deck.DeckLeader.Name.Current;
                    }
                    else if (randomiseOpponentDecks && deckIndex >= 27)
                    {
                        deck.DeckLeader = CreateRandomCard("monster", false, leaderRanksOriginal[deckIndex]);
                        changeLog.DeckChanges.TryAdd(Deck.CharacterNameDictionary[deckIndex], new DeckChange());
                        changeLog.DeckChanges[Deck.CharacterNameDictionary[deckIndex]].LeaderChange = deck.DeckLeader.Name.Current;
                    }
                    if (isExodiaLeader)
                    {
                        for (int i = 0; i < exodiaLimbs.Length; i++)
                        {
                            deck.CardList[i] = new DeckCard(CardConstant.List[exodiaLimbs[i]], 0);
                            string deckName = deckIndex < 17 ? Deck.NamePrefix(deckIndex) : Deck.CharacterNameDictionary[deckIndex];
                            changeLog.DeckChanges[deckName].CardsAdded.Add(CardConstant.List[exodiaLimbs[i]].Name.Current);
                            exodiaLimbsAdded++;
                        }
                    }
                    for (var deckSlot = exodiaLimbsAdded; deckSlot < deck.CardList.Count; deckSlot++)
                    {
                        if (randomiseStartingDecks)
                        {
                            if (deckIndex < 17)
                            {
                                FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "", false, deckIndex);
                            }
                        }
                        if (randomiseOpponentDecks)
                        {
                            if (deckIndex >= 27)
                            {
                                FillDeckWithType(CurrentDeckCardCount, deck, deckSlot, "", false, deckIndex);
                            }
                        }
                    }
                }
            }
            if (strongBossDeck)
            {
                GiveBossesEquips();
            }
        }

    }

    void FixEquipTargets()
    {
        if (randomiseEquip)
        {
            for (var i = 0; i < MonsterEnchantData.MonsterEnchantDataList.Count; i++)
            {
                MonsterEnchantData? monsterEnchantData = MonsterEnchantData.MonsterEnchantDataList[i];
                monsterEnchantData.Flags[28] = true;
                monsterEnchantData.Flags[37] = true;
                monsterEnchantData.Flags[43] = true;
                monsterEnchantData.Flags[44] = true;
                changeLog.CardChanges[Card.GetNameByIndex(i).Current].Equipment.CanEquip.Add(EnchantData.GetEquipName(28).Current);
                changeLog.CardChanges[Card.GetNameByIndex(i).Current].Equipment.CanEquip.Add(EnchantData.GetEquipName(37).Current);
                changeLog.CardChanges[Card.GetNameByIndex(i).Current].Equipment.CanEquip.Add(EnchantData.GetEquipName(43).Current);
                changeLog.CardChanges[Card.GetNameByIndex(i).Current].Equipment.CanEquip.Add(EnchantData.GetEquipName(44).Current);
            }
        }
        else
        {
            for (var i = 0; i < MonsterEnchantData.MonsterEnchantDataList.Count; i++)
            {
                MonsterEnchantData? monsterEnchantData = MonsterEnchantData.MonsterEnchantDataList[i];
                for (int flagIndex = 0; flagIndex < 49; flagIndex++)
                {
                    switch (flagIndex)
                    {
                        case 0: // 752 Legendary Sword
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Warrior &&
                                CardConstant.List[i].Attribute is (int)AttributeVisual.Light or (int)AttributeVisual.Earth)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 1: // 753 Sword of Dark Destruction
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Warrior &&
                                CardConstant.List[i].Attribute is (int)AttributeVisual.Dark or (int)AttributeVisual.Fire
                                    or (int)AttributeVisual.Water and (int)AttributeVisual.Wind)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 2: // 754 Dark Energy
                            if (CardConstant.List[i].Attribute == (int)AttributeVisual.Dark)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 3: // 755 Axe of Despair
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.BeastWarrior or (int)CardKind.CardKindEnum.Fiend)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 4: // 756 Laser Cannon Armor
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Insect)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 5: // 757 Insect Armor with Laser Cannon
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Insect)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 6: // 758 Elf's Light
                            if (CardConstant.List[i].Name.Current.ToLower().Contains("elf"))
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 7: // 759 Beast Fangs
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Beast)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 8: // 760 Steel Shell
                            break;
                        case 9: // 761 Vile Germs
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Plant)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 10: // 762 Black Pendant
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Spellcaster &&
                                CardConstant.List[i].Attribute is (int)AttributeVisual.Dark)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 11: // 763 Silver Bow and Arrow
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Fairy)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 12: // 764 Horn of Light
                            break;
                        case 13: // 765 Horn of the Unicorn
                            break;
                        case 14: // 766 Dragon Treasure
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Dragon or (int)CardKind.CardKindEnum.SeaSerpent)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 15: // 767 Electro-Whip
                            break;
                        case 16: // 768 Cyber Shield
                            break;
                        case 17: // 769 Mystical Moon
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Beast or (int)CardKind.CardKindEnum.BeastWarrior)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 18: // 770 Malevolent Nuzzler
                            break;
                        case 19: // 771 Book of Secret Arts
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Spellcaster &&
                                CardConstant.List[i].Attribute != (int)AttributeVisual.Dark)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 20: // 772 Violet Crystal
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Zombie)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 21: // 773 Invigoration
                            if (CardConstant.List[i].Attribute == (int)AttributeVisual.Earth)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 22: // 774 Machine Conversion Factory
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Machine)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 23: // 775 Raise Body Heat
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Dinosaur or (int)CardKind.CardKindEnum.Reptile)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 24: // 776 Follow Wind
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.WingedBeast)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 25: // 777 Power of Kaishin
                            if (CardConstant.List[i].Attribute == (int)AttributeVisual.Water)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 26: // 778 Kunai with Chain
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Warrior or (int)CardKind.CardKindEnum.BeastWarrior)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 27: // 779 Salamandra
                            if (CardConstant.List[i].Attribute == (int)AttributeVisual.Fire)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 28: // 780 Megamorph
                            monsterEnchantData.Flags[flagIndex] = true;
                            break;
                        case 29: // 781 Bright Castle
                            if (CardConstant.List[i].Attribute == (int)AttributeVisual.Light)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 30: // 782 Fiend Castle
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Fiend)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 31: // 783 Hightide
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Fish or (int)CardKind.CardKindEnum.SeaSerpent)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 32: // 784 Spring of Rebirth
                            if (CardConstant.List[i].CardKind.Id is (int)CardKind.CardKindEnum.Pyro or (int)CardKind.CardKindEnum.Thunder
                                or (int)CardKind.CardKindEnum.Aqua or (int)CardKind.CardKindEnum.Rock)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 33: // 785 Gust Fan
                            if (CardConstant.List[i].Attribute == (int)AttributeVisual.Wind)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 34: // 786 Burning Spear
                            if (CardConstant.List[i].CardKind.Id == (int)CardKind.CardKindEnum.Pyro)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 35: // 787 7 Completed
                            if (CardConstant.List[i].Index == 505) //Slot machine
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 36: // 788 Nails of Bane
                            if (CardConstant.List[i].CardKind.Id == (int)CardKind.CardKindEnum.Dragon &&
                                CardConstant.List[i].Attribute == (int)AttributeVisual.Dark)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 37: // 789 Riryoku
                            monsterEnchantData.Flags[flagIndex] = true;
                            break;
                        case 38: // 790 Multiply
                            break;
                        case 39: // 791 Sword of Dragon's Soul
                            if (CardConstant.List[i].CardKind.Id == (int)CardKind.CardKindEnum.Warrior)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 40: // 792 Enchanted Javelin\
                            if (CardConstant.List[i].CardKind.Id == (int)CardKind.CardKindEnum.Fairy)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 41: // 793 Anti-Magic Fragrance
                            if (CardConstant.List[i].CardKind.Id == (int)CardKind.CardKindEnum.Plant)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 42: // 794 Crush Card
                            if (CardConstant.List[i].Attack <= 1000)
                            {
                                monsterEnchantData.Flags[flagIndex] = true;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            break;
                        case 43: // 795 Paralyzing Potion
                            if (CardConstant.List[i].CardKind.Id == (int)CardKind.CardKindEnum.Machine)
                            {
                                monsterEnchantData.Flags[flagIndex] = false;
                            }
                            else
                            {
                                monsterEnchantData.Flags[flagIndex] = true;

                            }
                            break;
                        case 44: // 796 Cursebreaker
                            monsterEnchantData.Flags[flagIndex] = true;
                            break;
                        case 45: // 797 "Elegant Egotist"
                            break;
                        case 46: // 798 "Cocoon of Evolution"
                            break;
                        case 47: // 799 "Metalmorph"
                            break;
                        case 48: // 800 "Insect Imitation"
                            break;
                    }
                }
            }
        }
    }

    void GiveBossesEquips()
    {
        foreach (var bossDeckIndex in bossDecks)
        {
            HashSet<int> validEquipsIndex = new HashSet<int>();
            List<DeckCard> deck = Deck.DeckList[bossDeckIndex].CardList;
            foreach (var card in deck)
            {
                if (!card.CardConstant.CardKind.isMonster())
                    continue;
                for (int i = 0; i < MonsterEnchantData.MonsterEnchantDataList[card.CardConstant.Index].Flags.Count - 1; i++)
                {
                    if (MonsterEnchantData.MonsterEnchantDataList[card.CardConstant.Index].Flags[i])
                    {
                        validEquipsIndex.Add(i + 752);
                    }
                }
            }
            var bestEquips = validEquipsIndex
                .Select(i => (index: i, powerValue: (int)EnchantData.EnchantScores[i - 752]))
                .OrderByDescending(e => e.powerValue)
                .Take(Math.Min(8, validEquipsIndex.Count))
                .Select(e => e.index)
                .ToList();
            bestEquips.Add(789);
            //Console.WriteLine($"Best equips for {Deck.CharacterNameDictionary[bossDeckIndex]}");
            //foreach (var equipIndex in bestEquips)
            //{
            //    Console.WriteLine(CardConstant.List[equipIndex].Name);
            //}
            if (bestEquips.Count == 0)
                continue;

            for (var index = 0; index < deck.Count; index++)
            {
                DeckCard? card = deck[index];

                if (!card.CardConstant.CardKind.isPowerUp())
                    continue;
                int randomStrongEquipIndex = bestEquips[GetRandomValue(0, bestEquips.Count)];
                deck[index] = new DeckCard(CardConstant.List[randomStrongEquipIndex], 0);
                changeLog.DeckChanges[Deck.CharacterNameDictionary[bossDeckIndex]].CardsAdded.Add(Card.GetNameByIndex(randomStrongEquipIndex).Current);
            }
        }
    }

    void FillDeckWithType(Dictionary<int, int> CurrentDeckCardCount, Deck deck, int deckSlot, string type, bool isStarterDeck, int index)
    {
        bool cardAdded = false;
        DeckCard card;
        while (!cardAdded)
        {
            if (strongBossDeck && !isStarterDeck && IsBossEnemy(index))
            {
                card = CreateStrongBossCard(type);
            }
            else
            {
                card = CreateRandomCard(type, isStarterDeck);
            }
            if (CurrentDeckCardCount.TryGetValue(card.CardConstant.Index, out int count))
            {
                if (GameplayPatchesWindow.Instance.bMaxCardLimitInDeck)
                {
                    if (count >= GameplayPatchesWindow.Instance.maxCardLimitInDeck)
                    {
                        continue;
                    }
                }
                else if (count >= 3)
                {
                    continue;
                }

                CurrentDeckCardCount[card.CardConstant.Index] = count + 1;
            }
            else
            {
                CurrentDeckCardCount.Add(card.CardConstant.Index, 1);
            }
            deck.CardList[deckSlot] = card;
            cardAdded = true;
            if (index < 17)
            {
                changeLog.DeckChanges[Deck.NamePrefix(index)].CardsAdded.Add(card.Name.Current);

            }
            else if (index >= 27)
            {
                changeLog.DeckChanges[Deck.CharacterNameDictionary[index]].CardsAdded.Add(card.Name.Current);
            }
        }
    }

    DeckCard CreateStrongBossCard(string type)
    {
        int cardIndex;
        do
        {
            cardIndex = GetRandomStrongCardByType(type);
        } while (banSpecificCards && !bossesBypassBan && bannedCards.Contains(cardIndex));

        return new DeckCard(CardConstant.List[cardIndex], 0);
    }

    int GetRandomStrongCardByType(string type)
    {
        int cardIndex;
        switch (type)
        {
            case "monster":
                return GetRandomStrongMonster();
            case "spell":
                do
                {
                    cardIndex = GetRandomStrongSpell();
                } while (!CardConstant.List[cardIndex].CardKind.isMagic());
                return cardIndex;
            case "trap":
                do
                {
                    cardIndex = GetRandomStrongTrap();
                } while (!CardConstant.List[cardIndex].CardKind.isTrap());
                return cardIndex;
            case "equip":
                return GiveDefaultEquip();
            case "ritual":
                return GetRandomValue(830, 854);
            default:
                int cardType = GetRandomValue(0, 4);
                switch (cardType)
                {
                    case 0:
                        return GetRandomStrongMonster();
                    case 1:
                        return GetRandomStrongSpell();
                    case 2:
                        return GetRandomStrongTrap();
                    case 3:
                        return GiveDefaultEquip();
                    default:
                        return GetRandomStrongMonster();
                }
        }
    }

    int GetRandomStrongMonster()
    {
        int randomIndex = GetRandomValue(0, strongestMonsters.Count);
        return strongestMonsters[randomIndex].index;
    }

    int GetRandomStrongSpell()
    {
        int randomIndex = GetRandomValue(0, strongestSpells.Count);
        return strongestSpells[randomIndex].index;
    }

    int GetRandomStrongTrap()
    {
        int randomIndex = GetRandomValue(0, strongestTraps.Count);
        return strongestTraps[randomIndex].index;
    }

    int GiveDefaultEquip()
    {
        return CardConstant.List[800].Index;
    }

    void GetStrongCards()
    {
        var monsters = new List<(int index, float strength)>();
        var spells = new List<(int index, byte deckcost)>();
        var traps = new List<(int index, byte deckcost)>();

        for (int i = 0; i < 853; i++)
        {
            if (i == 671)
                continue;
            var card = CardConstant.List[i];
            if (i < 683)
            {
                float strength;
                if (card.Level == 0)
                {
                    int strengthRatio = (card.Attack + card.Defense);
                    float levelFactor = (float)(10.0 / Math.Log(2));
                    strength = strengthRatio * levelFactor / 100f;
                }
                else
                {
                    int strengthRatio = (card.Attack + card.Defense);
                    float levelFactor = (float)(10.0 / Math.Log(card.Level + 1));
                    strength = strengthRatio * levelFactor / 100f;
                }
                monsters.Add((i, strength));
            }
            else if (i is >= 683 and < 752)
            {

                spells.Add((i, card.DeckCost));
            }
            else if (i is >= 801 and < 830)
            {
                traps.Add((i, card.DeckCost));
            }

        }
        strongestMonsters = monsters
            .OrderByDescending(c => c.strength)
            .Take(250)
            .ToList();
        //foreach (var score in strongestMonsters)
        //{
        //    Console.WriteLine($"{CardConstant.Monsters[score.index].Name} : power level {score.strength}");
        //}
        strongestSpells = spells
            .OrderByDescending(c => c.deckcost)
            .Take(20)
            .ToList();

        strongestTraps = traps
            .OrderByDescending(c => c.deckcost)
            .Take(20)
            .ToList();
        Console.WriteLine("Strong spells and traps");
        foreach (var score in strongestSpells)
        {
            Console.WriteLine($"{CardConstant.List[score.index].Name}");
        }
    }

    DeckCard CreateRandomCard(string type, bool isStarterDeck = false, DeckLeaderRank rank = DeckLeaderRank.NCO)
    {
        while (true)
        {
            int cardIndex;
            switch (type)
            {
                case "monster":
                    cardIndex = GetRandomValue(0, 683);
                    while (cardIndex == 671)
                    {
                        cardIndex = GetRandomValue(0, 683);
                    }
                    break;
                case "spell":
                    cardIndex = GetRandomValue(683, 752);
                    break;
                case "equip":
                    cardIndex = GetRandomValue(752, 801);
                    break;
                case "trap":
                    cardIndex = GetRandomValue(801, 830);
                    break;
                case "ritual":
                    cardIndex = GetRandomValue(830, 854);
                    break;
                default:
                    cardIndex = GetRandomValue(0, 854);
                    break;
            }
            if (banSpecificCards)
            {
                if (banForPlayerOnly && isStarterDeck)
                {
                    if (bannedCards.Contains(cardIndex))
                        continue;
                }
                else if (banForEnemyOnly && !isStarterDeck)
                {
                    if (bannedCards.Contains(cardIndex))
                        continue;
                }
                else
                {
                    if (bannedCards.Contains(cardIndex))
                        continue;
                }
            }
            DeckCard card = new DeckCard(CardConstant.List[cardIndex], rank);
            if (lowPowerLevelRandom && isStarterDeck)
            {
                bool invalidAtk = card.Attack > bannedAtkLimit;
                bool invalidDef = card.Defense > bannedDefLimit;
                bool invalidLevel = card.Level > bannedLevelLimit;
                bool invalidDeckCost = card.DeckCost > bannedDcLimit;
                if (invalidAtk || invalidDef || invalidLevel || invalidDeckCost)
                    continue;
            }
            return card;
        }
    }

    void RandomiseMaps()
    {
        if (!randomiseMaps && !randomiseMapsTiles)
            return;

        if (randomiseMaps)
        {

            DotrMap[] maps = DataAccess.Instance.maps;
            DotrMap[] newMapOrder = new DotrMap[maps.Length];
            Array.Copy(maps, newMapOrder, maps.Length);
            List<int> mapIndicesToSkip = new List<int>();

            bool keptOneSingleTerrainMap = false;
            for (int i = 0; i < newMapOrder.Length; i++)
            {
                if (newMapOrder[i].tiles.Length > 0)
                {
                    int firstTerrain = (int)newMapOrder[i].tiles[0, 0];
                    bool singleTerrainMap = true;

                    foreach (var terrain in newMapOrder[i].tiles)
                    {
                        if ((int)terrain != firstTerrain)
                        {
                            singleTerrainMap = false;
                            break;
                        }
                    }
                    if (singleTerrainMap)
                    {
                        if (keptOneSingleTerrainMap)
                        {
                            mapIndicesToSkip.Add(i);
                        }
                        else
                        {
                            keptOneSingleTerrainMap = true;
                        }
                    }
                }
            }

            // Fisher-Yates shuffle, skipping single-terrain maps (except the first one)
            for (int i = newMapOrder.Length - 1; i > 0; i--)
            {
                if (mapIndicesToSkip.Contains(i))
                {
                    continue;
                }
                int j;
                do
                {
                    j = GetRandomValue(0, i + 1);
                } while (mapIndicesToSkip.Contains(j));
                // ReSharper disable once SwapViaDeconstruction
                DotrMap temp = newMapOrder[i];
                newMapOrder[i] = newMapOrder[j];
                newMapOrder[j] = temp;
                changeLog.RandomiserMapChanges.MapSwaps.Add(new MapSwap(Map.DuelistMaps[i].Current,
                    Map.DuelistMaps[j].Current));
            }
            Array.Copy(newMapOrder, DataAccess.Instance.maps, newMapOrder.Length);
        }
        if (randomiseMapsTiles)
        {
            int mapId = 0;
            foreach (DotrMap map in DataAccess.Instance.maps)
            {

                int[] terrainCounts = new int[10];
                if (!swapTiles)
                {
                    for (var index0 = 0; index0 < map.tiles.GetLength(0); index0++)
                    for (var index1 = 0; index1 < map.tiles.GetLength(1); index1++)
                    {
                        Terrain newTerrain = GetRandomTerrainWithinLimits(terrainCounts);
                        terrainCounts[(int)newTerrain]++;
                        map.tiles[index0, index1] = newTerrain;
                    }
                }
                else
                {
                    Dictionary<Terrain, Terrain> terrainSwapMap = new Dictionary<Terrain, Terrain>();
                    for (int i = 0; i < 10; i++)
                    {
                        terrainSwapMap[(Terrain)i] = GetRandomTerrainWithinLimits(terrainCounts);
                    }

                    for (var index0 = 0; index0 < map.tiles.GetLength(0); index0++)
                    for (var index1 = 0; index1 < map.tiles.GetLength(1); index1++)
                    {
                        Terrain originalTerrain = map.tiles[index0, index1];
                        Terrain swapResult = terrainSwapMap[originalTerrain];
                        if (terrainCounts[(int)swapResult] >= GetTerrainLimit(swapResult))
                        {
                            // Limit reached, remap every terrain that was swapping to this one
                            foreach (Terrain key in terrainSwapMap.Keys.ToList())
                            {
                                if (terrainSwapMap[key] == swapResult)
                                {
                                    terrainSwapMap[key] = GetRandomTerrainWithinLimits(terrainCounts);
                                }
                            }
                            swapResult = terrainSwapMap[originalTerrain];
                        }
                        terrainCounts[(int)swapResult]++;
                        map.tiles[index0, index1] = swapResult;
                    }

                    foreach (var kvp in terrainSwapMap)
                    {
                        changeLog.RandomiserMapChanges.TerrainChanges.Add(new TerrainChange(Map.DuelistMaps[mapId].Current,
                            kvp.Key.ToString(), kvp.Value.ToString()));
                    }
                }
                EnsureTraversableMap(map);
                EnforceTerrainLimits(map);
                mapId++;
            }
        }

        if (randomiseHiddenCardLocation || randomiseHiddenCardValue)
        {
            foreach (var treasureCard in TreasureCards.Instance.Treasures)
            {
                HiddenCardChange currentCardChange;
                if (changeLog.RandomiserMapChanges.HiddenCardChanges.TryAdd(treasureCard.EnemyName.Current, new HiddenCardChange()))
                {
                    currentCardChange = changeLog.RandomiserMapChanges.HiddenCardChanges[treasureCard.EnemyName.Current];
                }
                else
                {
                    changeLog.RandomiserMapChanges.HiddenCardChanges.TryAdd(treasureCard.EnemyName.Default, new HiddenCardChange());
                    currentCardChange = changeLog.RandomiserMapChanges.HiddenCardChanges[treasureCard.EnemyName.Default];
                }

                if (randomiseHiddenCardValue)
                {
                    treasureCard.CardIndex = CreateRandomCard("").CardConstant.Index;
                    currentCardChange.NewCard = treasureCard.CardName.Current;

                }
                if (randomiseHiddenCardLocation)
                {
                    treasureCard.Column = (byte)GetRandomValue(0, 7);
                    treasureCard.Row = (byte)GetRandomValue(0, 7);
                    currentCardChange.NewLocation = $"{treasureCard.Column}, {treasureCard.Row}";
                }

            }
        }
    }

    Terrain GetRandomTerrain()
    {
        return (Terrain)GetRandomValue(0, 10);
    }

    int GetTerrainLimit(Terrain terrain)
    {
        return terrain switch
        {
            Terrain.Crush => maxCrushTiles,
            Terrain.Labyrinth => maxLabTiles,
            Terrain.Toon => maxToonTiles,
            _ => int.MaxValue
        };
    }

    Terrain GetRandomTerrainWithinLimits(int[] terrainCounts, bool allowLabyrinth = true)
    {
        Terrain terrain;
        do
        {
            terrain = GetRandomTerrain();
        } while (terrainCounts[(int)terrain] >= GetTerrainLimit(terrain) || (!allowLabyrinth && terrain == Terrain.Labyrinth));
        return terrain;
    }

    // EnsureTraversableMap can turn labyrinth into capped terrain, so trim any excess afterwards
    void EnforceTerrainLimits(DotrMap map)
    {
        int[] terrainCounts = new int[10];
        foreach (Terrain terrain in map.tiles)
        {
            terrainCounts[(int)terrain]++;
        }

        for (var index0 = 0; index0 < map.tiles.GetLength(0); index0++)
        for (var index1 = 0; index1 < map.tiles.GetLength(1); index1++)
        {
            Terrain terrain = map.tiles[index0, index1];
            if (terrain == Terrain.Labyrinth || terrainCounts[(int)terrain] <= GetTerrainLimit(terrain))
            {
                continue;
            }
            terrainCounts[(int)terrain]--;
            // Never replace with labyrinth so the map stays traversable
            Terrain newTerrain = GetRandomTerrainWithinLimits(terrainCounts, false);
            terrainCounts[(int)newTerrain]++;
            map.tiles[index0, index1] = newTerrain;
        }
    }

    void RandomiseCardConstData()
    {
        if (randomiseMagicEffects || randomiseMonsterEffects)
        {
            for (int i = StringEditor.CardEffectTextOffsetStart; i <= StringEditor.CardEffectTextOffsetEnd; i++)
            {
                originalEffectTexts[i] = StringEditor.StringTable[i];
            }
        }

        //All cardChanges values are added here
        foreach (var cardConstant in CardConstant.List)
        {
            changeLog.CardChanges.TryAdd(cardConstant.Name.Current, new CardChanges());
            CardChanges cardChanges = changeLog.CardChanges[cardConstant.Name.Current];
            if (randomiseCardAcquisition)
            {
                cardChanges.Acquisition = new AcquisitionChanges();
                if (randomiseSlots)
                {
                    cardConstant.AppearsInSlotReels = RandomBoolIn100(slotChance);
                    cardChanges.Acquisition.AppearsInSlots = cardConstant.AppearsInSlotReels;
                }
                if (randomiseRareDrop)
                {
                    cardConstant.IsRareDrop = RandomBoolIn100(rareChance);
                    cardChanges.Acquisition.IsRareDrop = cardConstant.IsRareDrop;
                }
                if (randomiseReincarnation)
                {
                    cardConstant.AppearsInReincarnation = RandomBoolIn100(reincChance);
                    cardChanges.Acquisition.AppearsInReincarnation = cardConstant.AppearsInReincarnation;
                }
                if (!cardConstant.AppearsInSlotReels && !cardConstant.AppearsInReincarnation && !cardConstant.IsRareDrop)
                {
                    cardConstant.IsRareDrop = true;
                    cardChanges.Acquisition.IsRareDrop = cardConstant.IsRareDrop;
                }
            }


            if (cardConstant.CardKind.isMonster())
            {
                if (randomiseCardATKDEF)
                {
                    if (randomAtkDefRange)
                    {
                        if (bRoundValuesTo50)
                        {
                            cardConstant.Attack = (ushort)Math.Clamp(
                                Math.Round(GetRandomAroundTarget(cardConstant.Attack, attackDelta) / 50.0) * 50,
                                0, 8000);
                            cardConstant.Defense = (ushort)Math.Clamp(
                                Math.Round(GetRandomAroundTarget(cardConstant.Defense, defenseDelta) / 50.0) * 50,
                                0, 8000);
                            cardChanges.Stats.Attack = cardConstant.Attack;
                            cardChanges.Stats.Defense = cardConstant.Defense;
                        }
                        else
                        {
                            cardConstant.Attack = (ushort)Math.Clamp(
                                GetRandomAroundTarget(cardConstant.Attack, attackDelta),
                                0, 8000);
                            cardConstant.Attack = (ushort)Math.Clamp(
                                GetRandomAroundTarget(cardConstant.Defense, defenseDelta),
                                0, 8000);
                            cardChanges.Stats.Attack = cardConstant.Attack;
                            cardChanges.Stats.Defense = cardConstant.Defense;
                        }

                    }
                    else
                    {
                        if (randomAtkDefCap)
                        {
                            if (bRoundValuesTo50)
                            {
                                cardConstant.Attack = (ushort)(Math.Round(GetRandomValue(0, attackCap + 1) / 50.0) * 50);
                                cardConstant.Defense = (ushort)(Math.Round(GetRandomValue(0, defenseCap + 1) / 50.0) * 50);
                                cardChanges.Stats.Attack = cardConstant.Attack;
                                cardChanges.Stats.Defense = cardConstant.Defense;
                            }
                            else
                            {
                                cardConstant.Attack = (ushort)GetRandomValue(0, attackCap + 1);
                                cardConstant.Defense = (ushort)GetRandomValue(0, defenseCap + 1);
                                cardChanges.Stats.Attack = cardConstant.Attack;
                                cardChanges.Stats.Defense = cardConstant.Defense;
                            }
                        }
                    }
                }
                if (randomiseSummoningPower)
                {
                    if (randomSPCap)
                    {
                        cardConstant.Level = (byte)Math.Clamp(GetRandomValue(0, levelCap), 0, 12);
                        cardChanges.Stats.Level = cardConstant.Level;
                    }
                    else if (randomSPRange)
                    {
                        cardConstant.Level = (byte)Math.Clamp(GetRandomAroundTarget(cardConstant.Level, levelDelta), 0, 12);
                        cardChanges.Stats.Level = cardConstant.Level;
                    }

                    else if (SpBasedOnPower)
                    {
                        cardConstant.Level = GetSpValue(cardConstant.Attack + cardConstant.Defense);
                        cardChanges.Stats.Level = cardConstant.Level;
                    }
                }

                if (randomiseKinds)
                {
                    cardConstant.Kind = (byte)GetRandomValue(0, 21);
                    cardChanges.Properties.Kind = ((CardKind.CardKindEnum)cardConstant.Kind).ToString();
                }
                if (randomiseAttributes)
                {
                    cardConstant.Attribute = (byte)GetRandomValue(0, 6);
                    cardChanges.Properties.Attribute = ((AttributeVisual)cardConstant.Attribute).ToString();
                }
                if (randomiseEquip)
                {

                    for (int i = 0; i < 50; i++)
                    {
                        if (i == 45 || i == 46 || i == 47 || i == 48 || i == 49)
                        {
                            continue;
                        }
                        bool canEquip = RandomBoolIn100(EquipPercentChance);
                        MonsterEnchantData.MonsterEnchantDataList[cardConstant.Index].Flags[i] = canEquip;
                        if (canEquip)
                        {
                            cardChanges.Equipment.CanEquip.Add(MonsterEnchantData.MonsterEnchantDataList[cardConstant.Index].GetEquipName(i).Current);
                        }

                    }
                }

                if (randomiseMonsterEffects)
                {
                    cardConstant.EffectId = UInt16.MaxValue;
                    int index = cardConstant.Index + StringEditor.CardEffectTextOffsetStart;
                    if (RandomBoolIn100(randomEffectChance))
                    {
                        cardConstant.EffectId = (ushort)GetRandomValue(0, Effects.MonsterEffectsList.Count);
                        cardChanges.Properties.Effect = Effects.MonsterEffectOwners.ElementAt(cardConstant.EffectId).Value.Current;
                        StringEditor.StringTable[index] = originalEffectTexts[Effects.MonsterEffectOwners.ElementAt(cardConstant.EffectId).Key + StringEditor.CardEffectTextOffsetStart];
                    }
                    else
                    {
                        StringEditor.StringTable[index] = "~";
                    }
                    cardConstant.setCardColor();
                }
                if (randomiseStrongOnToon)
                {
                    bool result = RandomBoolIn100(strongOnToonChance);
                    MonsterEnchantData.MonsterEnchantDataList[cardConstant.Index].Flags[49] = result;
                    cardChanges.Properties.StrongOnToon = result;

                    if (StringEditor.StringTable[cardConstant.Index + StringEditor.CardEffectTextOffsetStart].Contains(toonText))
                    {
                        StringEditor.StringTable[cardConstant.Index + StringEditor.CardEffectTextOffsetStart] = StringEditor.StringTable[cardConstant.Index + StringEditor.CardEffectTextOffsetStart].Replace(toonText, "");
                    }
                    if (result)
                    {
                        StringEditor.StringTable[cardConstant.Index + StringEditor.CardEffectTextOffsetStart] = toonText + StringEditor.StringTable[cardConstant.Index + StringEditor.CardEffectTextOffsetStart];
                    }

                }

            }

            else if (cardConstant.CardKind.isMagic() && randomiseMagicEffects && RandomBoolIn100(randomMagicChance))
            {
                //TODO add monster flip effects (manually copy out the flip data and save into the magic effect data, you cant do effect id ==)
                cardConstant.EffectId = (ushort)GetRandomValue(0, 69);
                cardChanges.Properties.Effect = Effects.NonMonsterOwners.ElementAt(cardConstant.EffectId).Value.Current;

                int index = cardConstant.Index + StringEditor.CardEffectTextOffsetStart;
                StringEditor.StringTable[index] = originalEffectTexts[Effects.NonMonsterOwners.ElementAt(cardConstant.EffectId).Key + StringEditor.CardEffectTextOffsetStart];
                cardConstant.setCardColor();
            }

        }

        if (randomisePowerUpValues)
        {
            for (int i = 0; i < EnchantData.EnchantIds.Count; i++)
            {
                if (EnchantData.EnchantIds[i] == 0)
                {
                    if (i == 37)
                    {
                        continue;
                    }
                    if (bRoundValuesTo50)
                    {
                        EnchantData.EnchantScores[i] = (ushort)Math.Clamp(
                            Math.Round(GetRandomAroundTarget(EnchantData.EnchantScores[i], powerUpDelta) / 50.0) * 50,
                            0, 9999);
                    }
                    else
                    {
                        EnchantData.EnchantScores[i] = (ushort)Math.Clamp(
                            GetRandomAroundTarget(EnchantData.EnchantScores[i], powerUpDelta), 0, 9999);
                    }
                    changeLog.CardChanges[EnchantData.GetEquipName(i).Current].PowerUpValue = EnchantData.EnchantScores[i];
                }
            }
        }
        StringEditor.ReloadStrings();
    }


    int GetRandomAroundTarget(int targetNumber, int Delta, bool updown = true)
    {
        if (updown)
        {
            int lowerBound = targetNumber - Delta;
            return GetRandomValue(Math.Max(lowerBound, 0), targetNumber + Delta + 1);
        }
        else
        {
            return GetRandomValue(targetNumber, targetNumber + Delta + 1);
        }
    }

    bool GetRandomBool()
    {
        return GetRandomValue(0, 2) == 1;
    }

    byte GetSpValue(int combinedPower)
    {
        if (combinedPower < 0)
        {
            return 0;
        }
        if (combinedPower < 700)
        {
            return 1;
        }
        if (combinedPower < 1400)
        {
            return 2;
        }
        if (combinedPower < 2100)
        {
            return 3;
        }
        if (combinedPower < 2800)
        {
            return 4;
        }
        if (combinedPower < 3500)
        {
            return 5;
        }
        if (combinedPower < 4200)
        {
            return 6;
        }
        if (combinedPower < 4900)
        {
            return 7;
        }
        if (combinedPower < 5600)
        {
            return 8;
        }
        if (combinedPower < 6300)
        {
            return 9;
        }
        if (combinedPower < 7000)
        {
            return 10;
        }
        if (combinedPower <= 8000)
        {
            return 11;
        }
        return 12;
    }

    void RenderCardSearch()
    {
        ImGui.Text("Sort by");
        if (ImGui.Button("ID"))
        {
            if (SearchSortField == "ID")
            {
                SearchAscending = !SearchAscending;
            }
            else
            {
                SearchSortField = "ID";
                SearchAscending = true;
            }
            FilterAndSort();
        }
        ImGui.SameLine();
        if (ImGui.Button("Name"))
        {
            if (SearchSortField == "Name")
            {
                SearchAscending = !SearchAscending;
            }
            else
            {
                SearchSortField = "Name";
                SearchAscending = true;
            }
            FilterAndSort();
        }
        ImGui.SameLine();
        if (ImGui.Button("ATK"))
        {
            if (SearchSortField == "ATK")
            {
                SearchAscending = !SearchAscending;
            }
            else
            {
                SearchSortField = "ATK";
                SearchAscending = true;
            }
            FilterAndSort();
        }
        ImGui.SameLine();
        if (ImGui.Button("DEF"))
        {
            if (SearchSortField == "DEF")
            {
                SearchAscending = !SearchAscending;
            }
            else
            {
                SearchSortField = "DEF";
                SearchAscending = true;
            }

            FilterAndSort();
        }
        ImGui.SameLine();
        if (ImGui.Button("Level"))
        {
            if (SearchSortField == "Level")
            {
                SearchAscending = !SearchAscending;
            }
            else
            {
                SearchSortField = "Level";
                SearchAscending = true;
            }

            FilterAndSort();
        }
        ImGui.SameLine();

        ImGui.SameLine();

        if (ImGui.Button("Attribute"))
        {
            if (SearchSortField == "Attribute")
            {
                SearchAscending = !SearchAscending;
            }
            else
            {
                SearchSortField = "Attribute";
                SearchAscending = true;
            }

            FilterAndSort();
        }

        ImGui.SameLine();
        if (ImGui.Button("Kind"))
        {
            if (SearchSortField == "Kind")
            {
                SearchAscending = !SearchAscending;
            }
            else
            {
                SearchSortField = "Kind";
                SearchAscending = true;

            }
            FilterAndSort();
        }

        ImGui.SameLine();
        if (ImGui.Button("DC"))
        {
            if (SearchSortField == "DC")
            {
                SearchAscending = !SearchAscending;
            }
            else
            {
                SearchSortField = "DC";
                SearchAscending = true;
            }

            FilterAndSort();
        }
        ImGui.SameLine();
        if (ImGui.Checkbox("Ascending", ref SearchAscending))
        {
            FilterAndSort();
        }
        
        // Get Card Search outside the ListBox so it doesn't scroll away
        ImGui.Text("Card Search");
        if (ImGui.InputText("##CardSearch", ref cardSearch, 32))
        {
            FilterAndSort();
        }
        
        ImGui.SetNextItemWidth(ImGui.CalcTextSize("Winged Dragon, Guardian of the Fortress #1 Remove").X);
        if (ImGui.BeginListBox("##Cards"))
        {
            /*
            ImGui.Text("Card Search");
            if (ImGui.InputText("##CardSearch", ref cardSearch, 32))
            {
                FilterAndSort();
            }
            */

            foreach (var filteredName in bannedCardFilteredList)
            {
                ImGui.PushID(filteredName.Current);
                bool isSelected = selectedCards.Contains(filteredName);

                ImGui.SetNextItemWidth(ImGui.CalcTextSize("Winged Dragon, Guardian of the Fortress #1").X);
                if (ImGui.Selectable($"{filteredName}", isSelected, ImGuiSelectableFlags.None,
                        ImGui.CalcTextSize("Winged Dragon, Guardian of the Fortress #1")))
                {
                    if (ImGui.GetIO().KeyShift)
                    {
                        int startIndex = bannedCardFilteredList.IndexOf(Card.cardNameList[currentBannedCardIndex]);
                        int endIndex = bannedCardFilteredList.IndexOf(filteredName);
                        if (startIndex != -1 && endIndex != -1)
                        {
                            for (int i = Math.Min(startIndex, endIndex); i <= Math.Max(startIndex, endIndex); i++)
                            {
                                selectedCards.Add(bannedCardFilteredList[i]);
                            }
                            currentBannedCardIndex = Array.IndexOf(Card.cardNameList, filteredName);
                        }
                    }
                    else if (ImGui.GetIO().KeyCtrl)
                    {
                        if (selectedCards.Add(filteredName))
                        {
                            currentBannedCardIndex = Array.IndexOf(Card.cardNameList, filteredName);
                        }
                        else
                        {
                            selectedCards.Remove(filteredName);
                            currentBannedCardIndex = Array.IndexOf(Card.cardNameList, selectedCards.Last());
                        }
                    }
                    else
                    {
                        selectedCards.Clear();
                        selectedCards.Add(filteredName);
                        currentBannedCardIndex = Array.IndexOf(Card.cardNameList, filteredName);
                    }
                }
                if (ImGui.IsItemHovered())
                {
                    GlobalImgui.RenderTooltipCardImage(filteredName.Default);
                }

                ImGui.SameLine();
                if (ImGui.Button($"Add"))
                {
                    if (selectedCards.Contains(filteredName))
                    {
                        foreach (var card in selectedCards)
                        {
                            bannedCards.Add(Array.IndexOf(Card.cardNameList, card));
                        }
                    }
                    else
                    {
                        bannedCards.Add(Array.IndexOf(Card.cardNameList, filteredName));
                    }
                }
                ImGui.PopID();
            }
            ImGui.EndListBox();
        }
    }


    void FilterAndSort()
    {
        bannedCardFilteredList = Card.cardNameList
            .Where(cardName => cardName.Current.Contains(cardSearch, StringComparison.OrdinalIgnoreCase))
            .ToList();

        bannedCardFilteredList.Sort((a, b) =>
        {
            if (!CardConstant.CardLookup.TryGetValue(a, out var cardA) || !CardConstant.CardLookup.TryGetValue(b, out var cardB))
                return 0;

            int result = 0;
            switch (SearchSortField)
            {
                case "Name":
                    result = string.Compare(cardA.Name.Current, cardB.Name.Current, StringComparison.OrdinalIgnoreCase);
                    break;
                case "ID":
                    result = cardA.Index.CompareTo(cardB.Index);
                    break;
                case "Kind":
                    result = cardA.Kind.CompareTo(cardB.Kind);
                    break;
                case "Attribute":
                    int comparison = CardAttribute.GetAttributeVisual(cardA).CompareTo(CardAttribute.GetAttributeVisual(cardB));
                    if (comparison == 0)
                    {
                        result = cardA.Index.CompareTo(cardB.Index);
                    }
                    else
                    {
                        result = comparison;
                    }
                    break;
                case "DC":
                    result = cardA.DeckCost.CompareTo(cardB.DeckCost);
                    break;
                case "ATK":
                    result = cardA.Attack.CompareTo(cardB.Attack);
                    break;
                case "DEF":
                    result = cardA.Defense.CompareTo(cardB.Defense);
                    break;
                case "Level":
                    result = cardA.Level.CompareTo(cardB.Level);
                    break;
            }
            return SearchAscending ? result : -result;
        });
    }

    //AI generated
    public void ExportToJson(string path)
    {
        JsonSerializerOptions options = new JsonSerializerOptions {
            WriteIndented = true,
        };

        string json = JsonSerializer.Serialize(this, options);
        File.WriteAllText(path, json);
    }

    //AI generated
    public void ImportFromJson(string path)
    {
        string json = File.ReadAllText(path);
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        // bools
        if (root.TryGetProperty("randomiseStartingDecks", out JsonElement e)) randomiseStartingDecks = e.GetBoolean();
        if (root.TryGetProperty("randomiseOpponentDecks", out e)) randomiseOpponentDecks = e.GetBoolean();
        if (root.TryGetProperty("randomiseCardAcquisition", out e)) randomiseCardAcquisition = e.GetBoolean();
        if (root.TryGetProperty("randomiseMaps", out e)) randomiseMaps = e.GetBoolean();
        if (root.TryGetProperty("randomiseHiddenCardLocation", out e)) randomiseHiddenCardLocation = e.GetBoolean();
        if (root.TryGetProperty("randomiseHiddenCardValue", out e)) randomiseHiddenCardValue = e.GetBoolean();
        if (root.TryGetProperty("randomiseLeaderRanks", out e)) randomiseLeaderRanks = e.GetBoolean();
        if (root.TryGetProperty("randomiseLeaderAbilities", out e)) randomiseLeaderAbilities = e.GetBoolean();
        if (root.TryGetProperty("randomiseCardATKDEF", out e)) randomiseCardATKDEF = e.GetBoolean();
        if (root.TryGetProperty("balancedRandom", out e)) balancedRandom = e.GetBoolean();
        if (root.TryGetProperty("lowPowerLevelRandom", out e)) lowPowerLevelRandom = e.GetBoolean();
        if (root.TryGetProperty("randomiseMonsterEffects", out e)) randomiseMonsterEffects = e.GetBoolean();
        if (root.TryGetProperty("randomiseMagicEffects", out e)) randomiseMagicEffects = e.GetBoolean();
        if (root.TryGetProperty("randomisePowerUpValues", out e)) randomisePowerUpValues = e.GetBoolean();
        if (root.TryGetProperty("randomiseMapsTiles", out e)) randomiseMapsTiles = e.GetBoolean();
        if (root.TryGetProperty("randomiseOpponentLeaderRanks", out e)) randomiseOpponentLeaderRanks = e.GetBoolean();
        if (root.TryGetProperty("randomiseSummoningPower", out e)) randomiseSummoningPower = e.GetBoolean();
        if (root.TryGetProperty("randomiseAttributes", out e)) randomiseAttributes = e.GetBoolean();
        if (root.TryGetProperty("randomiseKinds", out e)) randomiseKinds = e.GetBoolean();
        if (root.TryGetProperty("randomiseRareDrop", out e)) randomiseRareDrop = e.GetBoolean();
        if (root.TryGetProperty("randomiseReincarnation", out e)) randomiseReincarnation = e.GetBoolean();
        if (root.TryGetProperty("randomiseSlots", out e)) randomiseSlots = e.GetBoolean();
        if (root.TryGetProperty("balancedDeckCorrectAmount", out e)) balancedDeckCorrectAmount = e.GetBoolean();
        if (root.TryGetProperty("randomiseDecks", out e)) randomiseDecks = e.GetBoolean();
        if (root.TryGetProperty("strongBossDeck", out e)) strongBossDeck = e.GetBoolean();
        if (root.TryGetProperty("swapTiles", out e)) swapTiles = e.GetBoolean();
        if (root.TryGetProperty("hasRandomised", out e)) hasRandomised = e.GetBoolean();
        if (root.TryGetProperty("banSpecificCards", out e)) banSpecificCards = e.GetBoolean();
        if (root.TryGetProperty("banForPlayerOnly", out e)) banForPlayerOnly = e.GetBoolean();
        if (root.TryGetProperty("banForEnemyOnly", out e)) banForEnemyOnly = e.GetBoolean();
        if (root.TryGetProperty("bossesBypassBan", out e)) bossesBypassBan = e.GetBoolean();
        if (root.TryGetProperty("randomiseAI", out e)) randomiseAI = e.GetBoolean();
        if (root.TryGetProperty("randomiseEquip", out e)) randomiseEquip = e.GetBoolean();
        if (root.TryGetProperty("randomiseStrongOnToon", out e)) randomiseStrongOnToon = e.GetBoolean();
        if (root.TryGetProperty("randomiseMusic", out e)) randomiseMusic = e.GetBoolean();
        if (root.TryGetProperty("SpBasedOnPower", out e)) SpBasedOnPower = e.GetBoolean();
        if (root.TryGetProperty("bRecommendedExp", out e)) bRecommendedExp = e.GetBoolean();
        if (root.TryGetProperty("bRandomiseStartingSp", out e)) bRandomiseStartingSp = e.GetBoolean();
        if (root.TryGetProperty("bRandomiseSpRecovery", out e)) bRandomiseSpRecovery = e.GetBoolean();
        if (root.TryGetProperty("bRandomiseHealth", out e)) bRandomiseHealth = e.GetBoolean();
        if (root.TryGetProperty("bRandomiseTerrainStatValues", out e)) bRandomiseTerrainStatValues = e.GetBoolean();
        if (root.TryGetProperty("bRoundValuesTo50", out e)) bRoundValuesTo50 = e.GetBoolean();

        // ints
        if (root.TryGetProperty("strongOnToonChance", out e)) strongOnToonChance = e.GetInt32();
        if (root.TryGetProperty("maxCrushTiles", out e)) maxCrushTiles = e.GetInt32();
        if (root.TryGetProperty("maxLabTiles", out e)) maxLabTiles = e.GetInt32();
        if (root.TryGetProperty("maxToonTiles", out e)) maxToonTiles = e.GetInt32();

        if (root.TryGetProperty("monsterCount", out e)) monsterCount = e.GetInt32();
        if (root.TryGetProperty("magicCount", out e)) magicCount = e.GetInt32();
        if (root.TryGetProperty("trapCount", out e)) trapCount = e.GetInt32();
        if (root.TryGetProperty("equipCount", out e)) equipCount = e.GetInt32();
        if (root.TryGetProperty("ritualCount", out e)) ritualCount = e.GetInt32();

        if (root.TryGetProperty("randomEffectChance", out e)) randomEffectChance = e.GetInt32();
        if (root.TryGetProperty("randomMagicChance", out e)) randomMagicChance = e.GetInt32();
        if (root.TryGetProperty("maxRandomRank", out e)) maxRandomRank = e.GetInt32();
        if (root.TryGetProperty("maxLeaderAbilities", out e)) maxLeaderAbilities = e.GetInt32();
        if (root.TryGetProperty("weakLeaderAbilityChance", out e)) weakLeaderAbilityChance = e.GetInt32();
        if (root.TryGetProperty("strongLeaderAbilityChance", out e)) strongLeaderAbilityChance = e.GetInt32();
        if (root.TryGetProperty("OPLeaderAbilityChance", out e)) OPLeaderAbilityChance = e.GetInt32();

        if (root.TryGetProperty("bannedDcLimit", out e)) bannedDcLimit = e.GetInt32();
        if (root.TryGetProperty("bannedLevelLimit", out e)) bannedLevelLimit = e.GetInt32();
        if (root.TryGetProperty("bannedDefLimit", out e)) bannedDefLimit = e.GetInt32();
        if (root.TryGetProperty("bannedAtkLimit", out e)) bannedAtkLimit = e.GetInt32();

        if (root.TryGetProperty("EquipPercentChance", out e)) EquipPercentChance = e.GetInt32();
        if (root.TryGetProperty("slotChance", out e)) slotChance = e.GetInt32();
        if (root.TryGetProperty("rareChance", out e)) rareChance = e.GetInt32();
        if (root.TryGetProperty("reincChance", out e)) reincChance = e.GetInt32();

        if (root.TryGetProperty("powerUpDelta", out e)) powerUpDelta = e.GetInt32();
        if (root.TryGetProperty("defenseDelta", out e)) defenseDelta = e.GetInt32();
        if (root.TryGetProperty("attackDelta", out e)) attackDelta = e.GetInt32();
        if (root.TryGetProperty("levelDelta", out e)) levelDelta = e.GetInt32();

        if (root.TryGetProperty("levelCap", out e)) levelCap = e.GetInt32();
        if (root.TryGetProperty("attackCap", out e)) attackCap = e.GetInt32();
        if (root.TryGetProperty("defenseCap", out e)) defenseCap = e.GetInt32();

        if (root.TryGetProperty("maxStartingLP", out e)) maxStartingLP = e.GetInt32();
        if (root.TryGetProperty("maxStartingSp", out e)) maxStartingSp = e.GetInt32();
        if (root.TryGetProperty("maxSpRecovery", out e)) maxSpRecovery = e.GetInt32();
        if (root.TryGetProperty("minStartingSp", out e)) minStartingSp = e.GetInt32();
        if (root.TryGetProperty("minSpRecovery", out e)) minSpRecovery = e.GetInt32();

        if (root.TryGetProperty("minimumTerrainValue", out e)) minimumTerrainValue = e.GetInt32();
        if (root.TryGetProperty("maximumTerrainValue", out e)) maximumTerrainValue = e.GetInt32();

        // ranges/caps flags
        if (root.TryGetProperty("randomSPRange", out e)) randomSPRange = e.GetBoolean();
        if (root.TryGetProperty("randomAtkDefRange", out e)) randomAtkDefRange = e.GetBoolean();
        if (root.TryGetProperty("randomSPCap", out e)) randomSPCap = e.GetBoolean();
        if (root.TryGetProperty("randomAtkDefCap", out e)) randomAtkDefCap = e.GetBoolean();
        if (root.TryGetProperty("randomAtkDefCap", out e)) randomAtkDefCap = e.GetBoolean();
        if (root.TryGetProperty("randomSPCap", out e)) randomSPCap = e.GetBoolean();
        if (root.TryGetProperty("bBreakDefaultLpCap", out e)) bBreakDefaultLpCap = e.GetBoolean();

        // HashSet<int>
        if (root.TryGetProperty("bannedCards", out e) && e.ValueKind == JsonValueKind.Array)
        {
            bannedCards.Clear();
            foreach (JsonElement item in e.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Number)
                {
                    bannedCards.Add(item.GetInt32());
                }
            }
        }
    }

    public void Free()
    {
        EditorWindow.OnIsoLoaded -= FilterAndSort;
        EditorWindow.OnIsoLoaded -= LoadLeaderRanks;
    }


    //AI Code
    void EnsureTraversableMap(DotrMap dotrMap)
    {
        // Step 0: Ensure starting positions are not labyrinth
        var startPositions = new List<(int, int)> { (3, 0), (3, 6) };

        foreach (var startPos in startPositions)
        {
            if (IsValidTile(startPos) && dotrMap.tiles[startPos.Item1, startPos.Item2] == Terrain.Labyrinth)
            {
                Terrain terrainToUse = GetAdjacentNonLabyrinthTerrain(dotrMap, startPos);
                Console.WriteLine($"Converting starting position at ({startPos.Item1},{startPos.Item2}) from labyrinth to {terrainToUse}");
                dotrMap.tiles[startPos.Item1, startPos.Item2] = terrainToUse;
            }
        }

        // Step 1: Identify all non-labyrinth regions
        Dictionary<(int, int), int> tileToRegion = new Dictionary<(int, int), int>();
        int regionCount = 0;

        for (int i = 0; i < dotrMap.tiles.GetLength(0); i++)
        {
            for (int j = 0; j < dotrMap.tiles.GetLength(1); j++)
            {
                if (dotrMap.tiles[i, j] != Terrain.Labyrinth && !tileToRegion.ContainsKey((i, j)))
                {
                    // Found a new region, flood fill it
                    regionCount++;
                    Queue<(int, int)> queue = new Queue<(int, int)>();
                    queue.Enqueue((i, j));
                    tileToRegion[(i, j)] = regionCount;

                    while (queue.Count > 0)
                    {
                        var current = queue.Dequeue();

                        var adjacentTiles = new[] {
                            (current.Item1, current.Item2 + 1),
                            (current.Item1 + 1, current.Item2),
                            (current.Item1, current.Item2 - 1),
                            (current.Item1 - 1, current.Item2)
                        };

                        foreach (var next in adjacentTiles)
                        {
                            if (IsValidTile(next) &&
                                dotrMap.tiles[next.Item1, next.Item2] != Terrain.Labyrinth &&
                                !tileToRegion.ContainsKey(next))
                            {
                                queue.Enqueue(next);
                                tileToRegion[next] = regionCount;
                            }
                        }
                    }
                }
            }
        }

        // If only one region, the map is already valid
        if (regionCount <= 1)
        {
            Console.WriteLine("Map is valid: All non-labyrinth tiles are connected");
            return;
        }

        Console.WriteLine($"Invalid: Map has {regionCount} disconnected regions");

        // Step 2: For each pair of regions, find the shortest path between them
        List<(int regionA, int regionB, List<(int, int)> path)> allPaths = new List<(int, int, List<(int, int)>)>();

        // Get a representative tile from each region
        Dictionary<int, (int, int)> regionToTile = new Dictionary<int, (int, int)>();
        foreach (var entry in tileToRegion)
        {
            var tile = entry.Key;
            int region = entry.Value;

            if (!regionToTile.ContainsKey(region))
            {
                regionToTile[region] = tile;
            }
        }

        // Find paths between all regions
        for (int r1 = 1; r1 <= regionCount; r1++)
        {
            for (int r2 = r1 + 1; r2 <= regionCount; r2++)
            {
                var source = regionToTile[r1];
                var target = regionToTile[r2];

                var path = FindShortestPathBFS(dotrMap, source, target);
                if (path != null)
                {
                    allPaths.Add((r1, r2, path));
                }
            }
        }

        // Step 3: Apply Kruskal's algorithm to find minimum spanning tree
        allPaths.Sort((a, b) => a.path.Count.CompareTo(b.path.Count));

        // Union-find data structure for MST
        Dictionary<int, int> parent = new Dictionary<int, int>();
        for (int i = 1; i <= regionCount; i++)
            parent[i] = i;

        // Find function for union-find
        Func<int, int> find = null;
        find = r =>
        {
            if (parent[r] != r)
                parent[r] = find(parent[r]);
            return parent[r];
        };

        // Apply MST (Kruskal's)
        int tilesConverted = 0;

        foreach (var conn in allPaths)
        {
            int rootA = find(conn.regionA);
            int rootB = find(conn.regionB);

            if (rootA != rootB)
            {
                // Union
                parent[rootB] = rootA;

                // Convert labyrinth tiles in the path
                foreach (var tile in conn.path)
                {
                    if (dotrMap.tiles[tile.Item1, tile.Item2] == Terrain.Labyrinth)
                    {
                        // Use terrain from one of the connected regions
                        Terrain terrainToUse;
                        var representativeTile = regionToTile[conn.regionA];
                        terrainToUse = dotrMap.tiles[representativeTile.Item1, representativeTile.Item2];

                        dotrMap.tiles[tile.Item1, tile.Item2] = terrainToUse;
                        tilesConverted++;
                    }
                }
            }
        }

        Console.WriteLine($"Map fixed: Converted {tilesConverted} labyrinth tiles to connect all regions");

        // Verify the map is now fully connected
        Dictionary<(int, int), bool> visited = new Dictionary<(int, int), bool>();
        Queue<(int, int)> verificationQueue = new Queue<(int, int)>();

        // Find the first non-labyrinth tile
        (int, int)? firstTile = null;
        for (int i = 0; i < dotrMap.tiles.GetLength(0) && firstTile == null; i++)
        {
            for (int j = 0; j < dotrMap.tiles.GetLength(1) && firstTile == null; j++)
            {
                if (dotrMap.tiles[i, j] != Terrain.Labyrinth)
                {
                    firstTile = (i, j);
                }
            }
        }

        if (firstTile != null)
        {
            verificationQueue.Enqueue(firstTile.Value);
            visited[firstTile.Value] = true;

            while (verificationQueue.Count > 0)
            {
                var current = verificationQueue.Dequeue();

                var adjacentTiles = new[] {
                    (current.Item1, current.Item2 + 1),
                    (current.Item1 + 1, current.Item2),
                    (current.Item1, current.Item2 - 1),
                    (current.Item1 - 1, current.Item2)
                };

                foreach (var next in adjacentTiles)
                {
                    if (IsValidTile(next) &&
                        dotrMap.tiles[next.Item1, next.Item2] != Terrain.Labyrinth &&
                        !visited.ContainsKey(next))
                    {
                        verificationQueue.Enqueue(next);
                        visited[next] = true;
                    }
                }
            }

            // Check if any non-labyrinth tiles weren't visited
            for (int i = 0; i < dotrMap.tiles.GetLength(0); i++)
            {
                for (int j = 0; j < dotrMap.tiles.GetLength(1); j++)
                {
                    if (dotrMap.tiles[i, j] != Terrain.Labyrinth && !visited.ContainsKey((i, j)))
                    {
                        // We found a disconnected tile - create a direct path to it
                        Console.WriteLine($"Found unreachable tile at ({i},{j}) even after MST, forcing connection");

                        // Connect to the nearest visited tile with a straight path
                        (int, int) nearestVisited = FindNearestVisitedTile(visited, (i, j));
                        ConnectTiles(dotrMap, nearestVisited, (i, j));
                    }
                }
            }
        }
    }

// Helper method to find shortest path using BFS
    List<(int, int)> FindShortestPathBFS(DotrMap dotrMap, (int, int) start, (int, int) end)
    {
        Queue<(int, int)> queue = new Queue<(int, int)>();
        Dictionary<(int, int), (int, int)> cameFrom = new Dictionary<(int, int), (int, int)>();

        queue.Enqueue(start);
        cameFrom[start] = (-1, -1); // Special marker for start

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            if (current.Equals(end))
            {
                // Found path, reconstruct it
                List<(int, int)> path = new List<(int, int)>();
                var curr = current;

                while (!curr.Equals(start))
                {
                    path.Add(curr);
                    curr = cameFrom[curr];
                }

                path.Reverse();
                return path;
            }

            var adjacentTiles = new[] {
                (current.Item1, current.Item2 + 1),
                (current.Item1 + 1, current.Item2),
                (current.Item1, current.Item2 - 1),
                (current.Item1 - 1, current.Item2)
            };

            foreach (var next in adjacentTiles)
            {
                if (IsValidTile(next) && !cameFrom.ContainsKey(next))
                {
                    queue.Enqueue(next);
                    cameFrom[next] = current;
                }
            }
        }

        return null; // No path found
    }

// Helper method to find nearest visited tile
    (int, int) FindNearestVisitedTile(Dictionary<(int, int), bool> visited, (int, int) target)
    {
        (int, int) nearest = (-1, -1);
        int minDistance = int.MaxValue;

        foreach (var tile in visited.Keys)
        {
            int distance = Math.Abs(tile.Item1 - target.Item1) + Math.Abs(tile.Item2 - target.Item2);
            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = tile;
            }
        }

        return nearest;
    }

// Helper method to connect two tiles with a straight path
    void ConnectTiles(DotrMap dotrMap, (int, int) start, (int, int) end)
    {
        // Get terrain type from the end tile
        Terrain terrainToUse = dotrMap.tiles[end.Item1, end.Item2];

        // Draw a simple L-shaped path
        // First horizontal
        int minX = Math.Min(start.Item1, end.Item1);
        int maxX = Math.Max(start.Item1, end.Item1);

        for (int x = minX; x <= maxX; x++)
        {
            if (dotrMap.tiles[x, start.Item2] == Terrain.Labyrinth)
            {
                dotrMap.tiles[x, start.Item2] = terrainToUse;
            }
        }

        // Then vertical
        int minY = Math.Min(start.Item2, end.Item2);
        int maxY = Math.Max(start.Item2, end.Item2);

        for (int y = minY; y <= maxY; y++)
        {
            if (dotrMap.tiles[end.Item1, y] == Terrain.Labyrinth)
            {
                dotrMap.tiles[end.Item1, y] = terrainToUse;
            }
        }
    }

    Terrain GetAdjacentNonLabyrinthTerrain(DotrMap dotrMap, (int, int) tile)
    {
        var adjacentTiles = new[] {
            (tile.Item1, tile.Item2 + 1),
            (tile.Item1 + 1, tile.Item2),
            (tile.Item1, tile.Item2 - 1),
            (tile.Item1 - 1, tile.Item2)
        };

        // Collect all adjacent non-labyrinth terrain types
        List<Terrain> availableTerrains = new List<Terrain>();

        foreach (var adj in adjacentTiles)
        {
            if (IsValidTile(adj) && dotrMap.tiles[adj.Item1, adj.Item2] != Terrain.Labyrinth)
            {
                availableTerrains.Add(dotrMap.tiles[adj.Item1, adj.Item2]);
            }
        }

        // If no adjacent non-labyrinth terrain, default to normal
        if (availableTerrains.Count == 0)
            return Terrain.Normal;

        // Pick a random terrain from available options
        Random random = new Random();
        return availableTerrains[random.Next(availableTerrains.Count)];
    }

    bool IsValidTile((int, int) tile)
    {
        return tile.Item1 >= 0 && tile.Item1 <= 6 && tile.Item2 >= 0 && tile.Item2 <= 6;
    }
}