using System.Collections;
using System.Diagnostics;
using GameplayPatches;
using System.Security.Cryptography;
using DiscUtils.Iso9660;
namespace DotrModdingTool2IMGUI;

public class DataAccess
{
    public const int IsoSlusRamOffset = 0x2ff00;

    //Ram addresses plus offset
    public const int DeckLeaderRankThresholdsByteOffset = 0x2D0852 - IsoSlusRamOffset;
    public const int DeckLeaderRankThresholdByteLength = 24;

    public const int FusionListByteOffset = 0x29E830 - IsoSlusRamOffset;
    public const int FusionListByteLength = 26540 * 4;

    public const int CardConstantsByteOffset = 0x2BF080 - IsoSlusRamOffset;
    public const int CardConstantByteLength = 20;
    public const int CardConstantCount = Card.TotalCardCount;

    public const int EnemyAiByteOffset = 0x2BAEB0 - IsoSlusRamOffset;
    public const int EnemyAiByteLength = 4;
    public const int EnemyAiCount = 32;

    public const int TreasureCardByteOffset = 0x2D08D0 - IsoSlusRamOffset;
    public const int TreasureCardByteSize = 4;
    public const int TreasureCardCount = 22;

    public const int CardLeaderAbilitiesOffset = 0x2C3338 - IsoSlusRamOffset;
    public const int CardLeaderAbilityCount = 683;
    public const int CardLeaderAbilityTypeCount = 20;
    public const int CardLeaderAbilityByteSize = 2;

    public const int MonsterEquipCardCompatabilityOffset = 0x29D580 - IsoSlusRamOffset;
    public const int MonsterEquipCardCompabilityCardCount = 683;
    public const int MonsterEquipCardCompabilityByteSize = 7;

    public const int DeckByteOffset = 0x2D0970 - IsoSlusRamOffset;
    public const int DeckCount = 51;
    public const int DeckCardCount = 41;
    public const int DeckCardByteCount = 2;

    public const int EffectByteCount = 8;
    public const int MonsterEffectsOffset = 0x2C9DF0 - IsoSlusRamOffset;
    public const int MonsterEffectsCount = 256;
    public const int MonsterEffectsTotalCount = 400;
    public const int MonsterEffectsTypeCount = 5;

    public const int MagicEffectsOffset = 0x2CC5F0 - IsoSlusRamOffset;
    public const int MagicEffectsCount = 171;

    public const int EnchantIdsOffset = 0x29D4E0 - IsoSlusRamOffset;
    public const int EnchantIdSize = 2;
    public const int EnchantDataCount = 50;
    public const int EnchantScoresOffset = 0x29D512 - IsoSlusRamOffset;
    public const int EnchantScoresSize = 2;

    public const int DestinyCardsOffset = 0x002b8706 - IsoSlusRamOffset;
    public const int DestinyPoolCount = 7;
    public const int DestinyPoolSize = 6;

    public const int RitualSacrificeFunctionOffset = 0x254C90 - IsoSlusRamOffset;
    public const int RitualSacrificeTableOffset = 0x254CE0 - IsoSlusRamOffset;
    public const int RitualSacrificeEntryByteSize = 16;

    public const int PictureIsoOffset = 0x1250800;
    public const int PictureSize = 0x4800;
    public const int PictureCount = 871;

    public const int PicPackIsoOffset = 0xe9b800;
    public const int PicPackSize = 0x4410;
    public const int PicPackCount = 223;


    public const int PicMiniOffset = 0xBE0800;
    public const int PicMiniSize = 0x1000;
    public const int PicMiniCount = 699;

    public const int NonMonsterModelTextureOffset = 0x6B96000;
    public const int NonMonsterModelTextureCount = 625;
    public const int NonMonsterModelTexturesSize = 0x19B3800;


    public const int TexEtcOffset = 0xB36000;
    public const int TexEtcSize = 0xAA800;
    public const int TexEtcCount = 5;


    public const int TexEffOffset = 0x508000;
    public const int TexEffSize = 0x44800;
    public const int TexEffCount = 15;

    public const int TexAnmOffset = 0x54C800;
    public const int TexAnmSize = 0x16A800;
    public const int TexAnmCount = 22;

    public const int TexEveOffset = 0x6B7000;
    public const int TexEveSize = 0x47F000;
    public const int TexEveCount = 27;

    public const int TexSysOffset = 0x3E9800;
    public const int TexSysSize = 0x11E800;
    public const int TexSysCount = 8;

    public const int MonsterModelOffset = 0x8549800;
    public const int MonsterModelSize = 0x2AB00000;
    public const int MonsterModelCount = 5961;

    public const int IconImageSize = 0x8000;
    public const int IconImageOffset = 0x3BE800;
    public const int IconImageCount = 3;


    public const IntPtr picPackArtsSLUSArray = 0x2CE9FC - IsoSlusRamOffset;


    public static int OffsetTable = 0x2D19D0 - IsoSlusRamOffset;
    public static int TextDataTable = 0x2D49D4 - IsoSlusRamOffset;

    public static int EnglishOffsetStart = 0x2D1A48 - IsoSlusRamOffset;
    public static int EnglishTextStart = 0x2D4E0C - IsoSlusRamOffset;

    public static int TotalStringCount = 3073;
    public static int TotalTextLength = 74252 * 2;
    public static int EnglishTextLength = TotalTextLength - (EnglishTextStart - TextDataTable);


    public DotrMap[] maps = new DotrMap[46];
    public static int MapOffset = 0x2CEE5C - IsoSlusRamOffset;

    public static readonly object FileStreamLock = new object();
    public static FileStream fileStream;
    public bool IsIsoLoaded = false;

    static DataAccess instance;

    public string currentIsoPath;
    public string CurrentHash = String.Empty;
    public bool AllImagesLoaded = false;

    public const string VanillaHash = "ca838dae26ff750936c0814d1c2d33f1";
    public const long VanillaSize = 2112782336;
    public bool IsVanillaSize = false;

    public static int ToRamOffset(int offset) => offset + 0x2FF00;
    public static int ToIsoOffset(int ramAddress) => ramAddress - 0x2FF00;

    public static DataAccess Instance
    {
        get
        {

            if (instance == null)
            {
                instance = new DataAccess();
            }

            return instance;
        }
    }

    public DataAccess()
    {
    }

    public void SaveMaps()
    {

        if (maps[0] == null)
        {
            return;
        }
        lock (FileStreamLock)
        {
            for (int i = 0; i < maps.Length; i++)
            {
                DotrMap map = maps[i];
                int x;
                int y;
                for (int tileIndex = 0; tileIndex < map.tiles.Length; tileIndex++)
                {
                    x = tileIndex % 7;
                    y = tileIndex / 7;
                    fileStream.Seek(MapOffset + (i * 49) + tileIndex, SeekOrigin.Begin);
                    fileStream.Write(new byte[] { (byte)map.tiles[x, y] }, 0, 1);
                }
            }
            fileStream.Flush();
        }
    }

    public async Task GetMd5HashAsync()
    {
        CurrentHash = string.Empty;

        using var md5 = MD5.Create();
        var sw = Stopwatch.StartNew();
        byte[] hash;
        lock (FileStreamLock)
        {
            fileStream.Seek(0, SeekOrigin.Begin);
            hash = md5.ComputeHash(fileStream);
        }
        sw.Stop();
        Console.WriteLine($"Elapsed: {sw.Elapsed.TotalSeconds:F2}s");
        CurrentHash = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }

    public void GetMd5Hash()
    {
        CurrentHash = string.Empty;

        lock (FileStreamLock)
        {
            fileStream.Seek(0, SeekOrigin.Begin);
            var sw = Stopwatch.StartNew();
            using var md5 = MD5.Create();

            byte[] hash = md5.ComputeHash(fileStream);
            sw.Stop();
            Console.WriteLine($"Elapsed: {sw.Elapsed.TotalSeconds:F2}s");
            CurrentHash = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

    }

    public void SaveMap(int mapIndex)
    {
        if (maps[mapIndex] == null)
        {
            return;
        }
        lock (FileStreamLock)
        {

            DotrMap map = maps[mapIndex];
            int x;
            int y;
            for (int tileIndex = 0; tileIndex < map.tiles.Length; tileIndex++)
            {
                x = tileIndex % 7;
                y = tileIndex / 7;
                fileStream.Seek(MapOffset + (mapIndex * 49) + tileIndex, SeekOrigin.Begin);
                fileStream.Write(new byte[] { (byte)map.tiles[x, y] }, 0, 1);
            }
            fileStream.Flush();
        }
    }


    public void LoadMapsFromIso()
    {
        lock (FileStreamLock)
        {

            for (int i = 0; i < maps.Length; i++)
            {
                byte[] slusMap = new byte[49];
                fileStream.Seek(MapOffset + (i * 49), SeekOrigin.Begin);

                for (int j = 0; j < slusMap.Length; j++)
                {
                    slusMap[j] = Convert.ToByte(fileStream.ReadByte());
                }

                maps[i] = new DotrMap(slusMap);
            }
            fileStream.Flush();
        }
    }

    public void SaveDeck(int deckIndex, byte[] bytes)
    {
        int deckBytesLocation = (DeckByteOffset) + deckIndex * DeckCardCount * DeckCardByteCount;

        lock (FileStreamLock)
        {
            fileStream.Seek(deckBytesLocation, SeekOrigin.Begin);
            fileStream.Write(bytes, 0, bytes.Length);
            fileStream.Flush();

        }
    }

    public byte[][][] LoadDecks()
    {
        byte[][][] allDeckBytes = new byte[DeckCount][][];
        byte[] buffer = new byte[DeckCount * DeckCardCount * DeckCardByteCount];

        lock (FileStreamLock)
        {
            fileStream.Seek(DeckByteOffset, SeekOrigin.Begin);
            fileStream.Read(buffer, 0, buffer.Length);
        }

        for (int deckIndex = 0; deckIndex < DeckCount; deckIndex++)
        {
            allDeckBytes[deckIndex] = new byte[DeckCardCount][];

            for (int cardIndex = 0; cardIndex < DeckCardCount; cardIndex++)
            {
                int cardByteStartLocation = (deckIndex * (DeckCardCount * DeckCardByteCount)) + (cardIndex * DeckCardByteCount);
                allDeckBytes[deckIndex][cardIndex] = new byte[] { buffer[cardByteStartLocation], buffer[cardByteStartLocation + 1] };
            }
        }

        return allDeckBytes;
    }

    public void LoadDecksData()
    {
        Deck.DeckList.Clear();
        Deck.DeckList = Deck.LoadDeckListFromBytes(LoadDecks());
        UpdateStartingDeck.SnapshotLoadedData(Deck.DeckList);
    }

    public byte[][] LoadMonsterEquipCardData()
    {
        byte[][] monsterEquipData = new byte[MonsterEquipCardCompabilityCardCount][];

        lock (FileStreamLock)
        {
            MonsterEnchantData.MonsterEnchantDataList.Clear();
            for (int cardIndex = 0; cardIndex < MonsterEquipCardCompabilityCardCount; cardIndex++)
            {
                byte[] buffer = new byte[MonsterEquipCardCompabilityByteSize];
                int offset = MonsterEquipCardCompatabilityOffset + (cardIndex * MonsterEquipCardCompabilityByteSize);
                fileStream.Seek(offset, SeekOrigin.Begin);
                fileStream.Read(buffer, 0, buffer.Length);
                monsterEquipData[cardIndex] = buffer;
                MonsterEnchantData.MonsterEnchantDataList.Add(new MonsterEnchantData(new BitArray(monsterEquipData[cardIndex])));

            }
        }
        return monsterEquipData;
    }

    public void SaveMonsterEnchantData(byte[] byteData)
    {
        lock (FileStreamLock)
        {
            fileStream.Seek(DataAccess.MonsterEquipCardCompatabilityOffset, SeekOrigin.Begin);
            fileStream.Write(byteData, 0, byteData.Length);
            fileStream.Flush();
        }
    }

    public void SaveCardDeckLeaderAbilities(byte[] byteData)
    {
        lock (FileStreamLock)
        {
            fileStream.Seek(DataAccess.CardLeaderAbilitiesOffset, SeekOrigin.Begin);
            fileStream.Write(byteData, 0, byteData.Length);
            fileStream.Flush();
        }
    }

    public void LoadCardDeckLeaderAbilities()
    {

        lock (FileStreamLock)
        {
            CardDeckLeaderAbilities.MonsterAbilities.Clear();
            for (int cardIndex = 0; cardIndex < CardLeaderAbilityCount; cardIndex++)
            {

                DeckLeaderAbility[] leaderAbilitiesValues = new DeckLeaderAbility[CardLeaderAbilityTypeCount];
                for (int abilityTypeIndex = 0; abilityTypeIndex < CardLeaderAbilityTypeCount; abilityTypeIndex++)
                {
                    byte[] buffer = new byte[CardLeaderAbilityByteSize];
                    int cardIndexOffset = (cardIndex * (CardLeaderAbilityTypeCount * CardLeaderAbilityByteSize)) +
                                          (abilityTypeIndex * CardLeaderAbilityByteSize);
                    fileStream.Seek(DataAccess.CardLeaderAbilitiesOffset + cardIndexOffset, SeekOrigin.Begin);
                    fileStream.Read(buffer, 0, buffer.Length);
                    leaderAbilitiesValues[abilityTypeIndex] = new DeckLeaderAbility(abilityTypeIndex, buffer);
                }
                CardDeckLeaderAbilities.MonsterAbilities.Add(new DeckLeaderAbilityInstance(cardIndex, leaderAbilitiesValues));
            }
        }

    }

    // Every offset in the tool is for the USA release, so other games and regions cannot be loaded
    public static bool IsDotrIso(string filePath)
    {
        using FileStream isoStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        try
        {
            using CDReader isoFile = new CDReader(isoStream, true);
            using StreamReader systemConfig = new StreamReader(isoFile.OpenFile("SYSTEM.CNF", FileMode.Open, FileAccess.Read));
            return systemConfig.ReadToEnd().Contains("SLUS_205.15");
        }
        catch (Exception e)
        {
            // Not an ISO9660 disc, or one without a SYSTEM.CNF
            Console.WriteLine($"Could not identify {filePath}: {e.Message}");
            return false;
        }
    }

    public void OpenIso(string filePath)
    {

        currentIsoPath = filePath;
        AutoGenExcluder.Load(filePath);

        lock (FileStreamLock)
        {
            fileStream?.Dispose();
            fileStream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.ReadWrite,
                FileShare.ReadWrite);
            IsVanillaSize = fileStream.Length == VanillaSize;
        }

        IsIsoLoaded = true;
    }

    public void LoadEnchantData()
    {
        EnchantData.EnchantIds.Clear();
        EnchantData.EnchantScores.Clear();
        ;
        lock (FileStreamLock)
        {
            for (int enchantId = 0; enchantId < EnchantDataCount; enchantId++)
            {
                byte[] buffer = new byte[1];
                fileStream.Seek(DataAccess.EnchantIdsOffset + enchantId, SeekOrigin.Begin);
                fileStream.Read(buffer, 0, buffer.Length);
                EnchantData.EnchantIds.Add(buffer[0]);
            }
            for (int enchantScoreIndex = 0; enchantScoreIndex < EnchantDataCount; enchantScoreIndex++)
            {
                byte[] buffer = new byte[EnchantScoresSize];
                int cardIndexOffset = EnchantScoresSize * enchantScoreIndex;
                fileStream.Seek(DataAccess.EnchantScoresOffset + cardIndexOffset, SeekOrigin.Begin);
                fileStream.Read(buffer, 0, buffer.Length);
                EnchantData.EnchantScores.Add(BitConverter.ToUInt16(buffer));
            }

        }
    }

    public void SaveEnchantData()
    {

        lock (FileStreamLock)
        {
            for (int enchantId = 0; enchantId < EnchantDataCount; enchantId++)
            {
                byte[] idBytes = EnchantData.EnchantIds.ToArray();
                fileStream.Seek(EnchantIdsOffset, SeekOrigin.Begin);
                fileStream.Write(idBytes, 0, idBytes.Length);
                fileStream.Flush();
            }
            for (int enchantScoreIndex = 0; enchantScoreIndex < EnchantDataCount; enchantScoreIndex++)
            {
                byte[] scoreBytes = EnchantData.EnchantIds.ToArray();
                fileStream.Seek(EnchantScoresOffset, SeekOrigin.Begin);
                fileStream.Write(EnchantData.EquipScoreBytes, 0, EnchantData.EquipScoreBytes.Length);
                fileStream.Flush();
            }
        }
    }

    public byte[][] LoadCardConstantData()
    {
        byte[][] cardConstantsBytes = new byte[CardConstantCount][];

        lock (FileStreamLock)
        {
            for (int cardIndex = 0; cardIndex < CardConstantCount; cardIndex++)
            {
                byte[] buffer = new byte[CardConstantByteLength];
                int cardIndexOffset = CardConstantByteLength * cardIndex;
                fileStream.Seek(DataAccess.CardConstantsByteOffset + cardIndexOffset, SeekOrigin.Begin);
                fileStream.Read(buffer, 0, buffer.Length);
                cardConstantsBytes[cardIndex] = buffer;
            }
        }

        return cardConstantsBytes;
    }

    public byte[][] WriteCardConstantData(byte[] byteData)
    {

        lock (FileStreamLock)
        {
            fileStream.Seek(DataAccess.CardConstantsByteOffset, SeekOrigin.Begin);
            fileStream.Write(byteData, 0, byteData.Length);
            fileStream.Flush();
        }

        return this.LoadCardConstantData();
    }

    public void LoadLeaderThresholdData()
    {
        byte[] buffer = new byte[24];

        lock (FileStreamLock)
        {
            fileStream.Seek(DeckLeaderRankThresholdsByteOffset, SeekOrigin.Begin);
            fileStream.Read(buffer, 0, buffer.Length);
        }
        for (int i = 0; i < 12; i++)
        {
            GameplayPatchesWindow.rankExp[i] = BitConverter.ToUInt16(buffer, i * 2);
        }

    }

    public void SaveDeckLeaderThresholds()
    {
        byte[] buffer = new byte[24];
        buffer = GameplayPatchesWindow.rankExp.SelectMany(a => BitConverter.GetBytes((ushort)a)).ToArray();
        lock (FileStreamLock)
        {
            fileStream.Seek(DeckLeaderRankThresholdsByteOffset, SeekOrigin.Begin);
            fileStream.Write(buffer, 0, DataAccess.DeckLeaderRankThresholdByteLength);
            fileStream.Flush();
        }


    }

    public void LoadFusionData()
    {
        FusionData.FusionTableData.Clear();
        byte[] buffer = new byte[FusionListByteLength];
        lock (FileStreamLock)
        {
            fileStream.Seek(FusionListByteOffset, SeekOrigin.Begin);
            fileStream.Read(buffer, 0, buffer.Length);
        }

        for (int i = 0; i < buffer.Length; i += 4)
        {
            byte[] fusionByteArray = new byte[] { buffer[i], buffer[i + 1], buffer[i + 2], buffer[i + 3] };
            FusionData.FusionTableData.Add(i / 4, new FusionData(fusionByteArray));
        }
    }


    public void SaveFusionData(byte[] byteData)
    {
        lock (FileStreamLock)
        {
            fileStream.Seek(DataAccess.FusionListByteOffset, SeekOrigin.Begin);
            fileStream.Write(byteData, 0, byteData.Length);
            fileStream.Flush();
        }
    }

    public void LoadEffectData()
    {
        byte[] monsterEffectsBytes = new byte[EffectByteCount * MonsterEffectsCount * MonsterEffectsTypeCount];
        byte[] magicEffectsBytes = new byte[EffectByteCount * MagicEffectsCount];
        Effects.MonsterEffectsList.Clear();
        Effects.NonMonsterEffectsList.Clear();
        lock (FileStreamLock)
        {
            fileStream.Seek(MonsterEffectsOffset, SeekOrigin.Begin);
            fileStream.Read(monsterEffectsBytes, 0, monsterEffectsBytes.Length);
            fileStream.Seek(MagicEffectsOffset, SeekOrigin.Begin);
            fileStream.Read(magicEffectsBytes, 0, magicEffectsBytes.Length);
        }

        for (int i = 0; i < MonsterEffectsCount; i++)
        {
            MonsterEffects monsterEffect = new MonsterEffects();
            for (int j = 0; j < 5; j++)
            {
                int startIndex = i * 40 + j * 8;
                Span<byte> effectByteSpan = new Span<byte>(monsterEffectsBytes, startIndex, 8);
                monsterEffect.Effects[j] = new Effect(effectByteSpan.ToArray());
            }
            Effects.MonsterEffectsList.Add(monsterEffect);
        }

        bool extendedRows = new ExtendedMonsterEffects().IsApplied();
        ExtendedMonsterEffects.LoadedFromIso(extendedRows);
        if (extendedRows)
        {
            byte[] extendedBytes = ReadBytes(ExtendedMonsterEffects.Table, ExtendedMonsterEffects.TableByteSize);
            for (int i = 0; i < ExtendedMonsterEffects.ExtraRows; i++)
            {
                Effects.MonsterEffectsList.Add(ExtendedMonsterEffects.RowFromBytes(extendedBytes, i * ExtendedMonsterEffects.RowByteSize));
            }
        }

        for (int i = 0; i < MagicEffectsCount; i++)
        {
            Span<byte> effectByteSpan = new Span<byte>(magicEffectsBytes, i * 8, 8);

            Effects.NonMonsterEffectsList.Add(new Effect(effectByteSpan.ToArray()));
        }

        Effects.ReloadStrings();
    }

    public void SaveStringData()
    {
        lock (FileStreamLock)
        {
            fileStream.Seek(EnglishOffsetStart, SeekOrigin.Begin);
            fileStream.Write(StringEditor.OffsetBytes.ToArray(), 0, StringEditor.OffsetBytes.Count);
            fileStream.Flush();

            fileStream.Seek(EnglishTextStart, SeekOrigin.Begin);
            fileStream.Write(StringEditor.StringBytes.ToArray(), 0, StringEditor.StringBytes.Count);
            fileStream.Flush();
        }
    }

    public void SaveEffectData(byte[] monsterEffectBytes, byte[] magicEffectsBytes)
    {
        int extendedLength = Math.Min(monsterEffectBytes.Length - MonsterEffectsCount * ExtendedMonsterEffects.RowByteSize,
            ExtendedMonsterEffects.TableByteSize);
        if (extendedLength > 0 && new ExtendedMonsterEffects().IsApplied())
        {
            ApplyPatch(ExtendedMonsterEffects.Table,
                monsterEffectBytes.AsSpan(MonsterEffectsCount * ExtendedMonsterEffects.RowByteSize, extendedLength).ToArray());
        }
        lock (FileStreamLock)
        {
            int vanillaLength = Math.Min(monsterEffectBytes.Length, MonsterEffectsCount * ExtendedMonsterEffects.RowByteSize);
            fileStream.Seek(MonsterEffectsOffset, SeekOrigin.Begin);
            fileStream.Write(monsterEffectBytes, 0, vanillaLength);
            fileStream.Flush();

            fileStream.Seek(MagicEffectsOffset, SeekOrigin.Begin);
            fileStream.Write(magicEffectsBytes, 0, magicEffectsBytes.Length);
            fileStream.Flush();
        }
    }

    public void LoadEnemyAIData()
    {
        Enemies.EnemyList.Clear();
        byte[] buffer = new byte[EnemyAiByteLength * EnemyAiCount];

        lock (FileStreamLock)
        {
            fileStream.Seek(DataAccess.EnemyAiByteOffset, SeekOrigin.Begin);
            fileStream.Read(buffer, 0, buffer.Length);
        }
        Enemies.LoadEnemies(buffer);

    }

    public void SaveEnemyAiData(byte[] byteData)
    {
        lock (FileStreamLock)
        {
            fileStream.Seek(DataAccess.EnemyAiByteOffset, SeekOrigin.Begin);
            fileStream.Write(byteData, 0, byteData.Length);
            fileStream.Flush();
        }
    }

    public byte[] GetTreasureCardData()
    {
        byte[] buffer = new byte[DataAccess.TreasureCardByteSize * DataAccess.TreasureCardCount];

        lock (FileStreamLock)
        {

            fileStream.Seek(DataAccess.TreasureCardByteOffset, SeekOrigin.Begin);
            fileStream.Read(buffer, 0, buffer.Length);
        }


        return buffer;
    }

    public void SaveTreasureCard(int index, byte[] treasureCardBytes)
    {
        int writeOffset = DataAccess.TreasureCardByteOffset + (index * DataAccess.TreasureCardByteSize);

        lock (FileStreamLock)
        {

            fileStream.Seek(writeOffset, SeekOrigin.Begin);
            fileStream.Write(treasureCardBytes, 0, DataAccess.TreasureCardByteSize);
            fileStream.Flush();
        }
    }

    public void SaveAllTreasureCards()
    {
        lock (FileStreamLock)
        {
            for (int i = 0; i < TreasureCardCount; i++)
            {
                int writeOffset = TreasureCardByteOffset + (i * TreasureCardByteSize);
                fileStream.Seek(writeOffset, SeekOrigin.Begin);
                fileStream.Write(TreasureCards.Instance.Treasures[i].Bytes, 0, TreasureCardByteSize);
            }
            fileStream.Flush();
        }
    }

    public void LoadDestinyDrawCards()
    {

        byte[] buffer = new byte[DestinyPoolSize * DestinyPoolCount];

        lock (FileStreamLock)
        {
            fileStream.Seek(DestinyCardsOffset, SeekOrigin.Begin);
            fileStream.Read(buffer, 0, buffer.Length);
        }
        for (int i = 0; i < DestinyPoolCount; i++)
        {
            int byteOffset = i * DestinyPoolSize;
            ushort[] ushorts = new ushort[DestinyPoolSize / 2];
            Buffer.BlockCopy(buffer, byteOffset, ushorts, 0, DestinyPoolSize);
            DestinyDrawData.DestinyCardPools[i] = Array.ConvertAll(ushorts, x => (int)x);
        }
    }

    public void SaveDestinyDrawCards()
    {
        for (var i = 0; i < DestinyDrawData.DestinyCardPools.Length; i++)
        {
            lock (FileStreamLock)
            {
                int writeOffset = DestinyCardsOffset + (i * DestinyPoolSize);
                byte[] buffer = new byte[DestinyPoolSize];
                ushort[] ushorts = Array.ConvertAll(DestinyDrawData.DestinyCardPools[i], x => (ushort)x);
                Buffer.BlockCopy(ushorts, 0, buffer, 0, buffer.Length);
                fileStream.Seek(writeOffset, SeekOrigin.Begin);
                fileStream.Write(buffer, 0, buffer.Length);
            }
        }
    }

    public void LoadDestinyDrawModifiers()
    {
        new GameplayPatches.DestinyDrawModifierPatch().Read();
    }

    public void SaveDestinyDrawModifiers()
    {
        new GameplayPatches.DestinyDrawModifierPatch().ApplyOrRemove(!DestinyDrawData.ModifiersAreVanilla());
    }

    public void LoadRitualData()
    {
        if (!CheckIfPatchApplied(RitualSacrificeFunctionOffset, RitualData.TableLookupCode))
        {
            RitualData.LoadVanilla();
            return;
        }
        RitualData.LoadFromBytes(ReadBytes(RitualSacrificeTableOffset, RitualSacrificeEntryByteSize * RitualData.RitualCount));
    }

    public void SaveRitualData()
    {
        byte[] tableBytes = RitualData.TableBytes;
        if (!CheckIfPatchApplied(RitualSacrificeFunctionOffset, RitualData.TableLookupCode) && tableBytes.SequenceEqual(RitualData.VanillaTableBytes))
        {
            return;
        }
        ApplyPatch(RitualSacrificeFunctionOffset, RitualData.TableLookupCode);
        ApplyPatch(RitualSacrificeTableOffset, tableBytes);
    }

    public void LoadEffectOverrides()
    {
        if (!SlusExtension.IsInstalled())
        {
            EffectOverrides.Entries = new List<EffectOverrideEntry>();
            return;
        }
        EffectOverrides.LoadFromBytes(ReadBytes(SlusExtension.RamToIso(EffectOverrides.RamAddress), EffectOverrides.ByteSize));
    }

    public void SaveEffectOverrides()
    {
        if (!EffectCapabilities.UnifiedEffectsApplied || !SlusExtension.IsInstalled())
        {
            return;
        }
        EffectOverrides.Prune();
        ApplyPatch(SlusExtension.RamToIso(EffectOverrides.RamAddress), EffectOverrides.ToBytes());
    }

    public bool CheckIfPatchApplied(int offset, byte[] patch)
    {
        byte[] buffer = new byte[patch.Length];

        lock (FileStreamLock)
        {
            fileStream.Seek(offset, SeekOrigin.Begin);
            fileStream.Read(buffer, 0, buffer.Length);
        }

        return buffer.SequenceEqual(patch);
    }


    public void ApplyPatch(int offset, byte[] patch)
    {
        lock (FileStreamLock)
        {
            fileStream.Seek(offset, SeekOrigin.Begin);
            fileStream.Write(patch, 0, patch.Length);
            fileStream.Flush();
        }
    }

    public byte[] ReadBytes(int offset, int length)
    {

        byte[] bytes = new byte[length];
        lock (FileStreamLock)
        {

            fileStream.Seek(offset, SeekOrigin.Begin);
            fileStream.Read(bytes, 0, bytes.Length);
        }
        return bytes;
    }


    public void NopInstructions(int offset, int instructions)
    {
        int length = instructions * 4;
        lock (FileStreamLock)
        {
            fileStream.Seek(offset, SeekOrigin.Begin);
            for (int i = 0; i < length; i++)
            {
                fileStream.WriteByte(0x00);
            }
            fileStream.Flush();
        }
    }


    public void WritePicPackImage(int CardArtIndex, int PicPackIndex)
    {
        byte[] picture = GameImageManager.PictureBytes[CardArtIndex];
        if (picture.Length == PictureSize)
        {
            lock (FileStreamLock)
            {
                fileStream.Seek(PicPackIsoOffset + PicPackIndex * PicPackSize, SeekOrigin.Begin);
                fileStream.Write(GameImageManager.ConvertPictureToPicPack(picture), 0, PicPackSize);
                fileStream.Flush();
            }
        }
    }

    public void LoadImageData()
    {
        lock (FileStreamLock)
        {
            GlobalImages.Instance.ModifiedCards.Clear();
            fileStream.Seek(PictureIsoOffset, SeekOrigin.Begin);
            for (int i = 0; i < PictureCount; i++)
            {
                byte[] picture = new byte[PictureSize];
                fileStream.ReadExactly(picture, 0, PictureSize);
                GameImageManager.PictureBytes[i] = picture;
                if (i < 854)
                {
                    GlobalImages.Instance.ModifiedCards.Add(Card.cardNameList[i].Default, ImageCreator.LoadBytesToRaylibImage(picture));
                }

            }

            byte[] picPackCardIndices = new byte[PicPackCount * 2];
            fileStream.Seek(picPackArtsSLUSArray, SeekOrigin.Begin);
            fileStream.ReadExactly(picPackCardIndices, 0, picPackCardIndices.Length);

            fileStream.Seek(PicPackIsoOffset, SeekOrigin.Begin);
            GameImageManager.PicPackImages.Clear();
            GameImageManager.InexactPicPackSources.Clear();
            for (int i = 0; i < PicPackCount; i++)
            {
                byte[] picture = new byte[PicPackSize];
                fileStream.ReadExactly(picture, 0, PicPackSize);
                GameImageManager.PicPackBytes[i] = picture;
                GameImageManager.MapPicPackSlot(i, BitConverter.ToUInt16(picPackCardIndices, i * 2));
            }
            fileStream.Seek(PicMiniOffset, SeekOrigin.Begin);
            for (int i = 0; i < PicMiniCount; i++)
            {
                byte[] picture = new byte[PicMiniSize];
                fileStream.ReadExactly(picture, 0, PicMiniSize);
                GameImageManager.PicMiniBytes[i] = picture;
            }

            for (int i = 0; i < IconImageCount; i++)
            {
                GameImageManager.IconImageBytes[i] = new byte[IconImageSize];
                fileStream.Seek(IconImageOffset + PS2Icon.TextureOffsets[i], SeekOrigin.Begin);
                fileStream.ReadExactly(GameImageManager.IconImageBytes[i], 0, IconImageSize);
            }


            ImageCreator.CreateImageFromBytes(GameImageManager.PictureBytes[0], ImageMrgFile.Picture, Path.Combine(Directory.GetCurrentDirectory(), ""), false);




        }
    }

    public async Task LoadAllImages()
    {
        AllImagesLoaded = false;
        await Task.Run(() =>
        {
            LoadGenericTextureData(NonMonsterModelTexturesSize, NonMonsterModelTextureOffset, NonMonsterModelTextureCount, GameImageManager.ModelTextureBytes);
            LoadGenericTextureData(TexEtcSize, TexEtcOffset, TexEtcCount, GameImageManager.TexEtcBytes);
            LoadGenericTextureData(TexSysSize, TexSysOffset, TexSysCount, GameImageManager.TexSysBytes);
            LoadGenericTextureData(TexAnmSize, TexAnmOffset, TexAnmCount, GameImageManager.TexAnmBytes);
            LoadGenericTextureData(TexEffSize, TexEffOffset, TexEffCount, GameImageManager.TexEffBytes);
            LoadGenericTextureData(TexEveSize, TexEveOffset, TexEveCount, GameImageManager.TexEveBytes);
            LoadGenericTextureData(MonsterModelSize, MonsterModelOffset, MonsterModelCount, GameImageManager.MonsterModelBytes);
            GameImageManager.MonsterModelExlusions.Clear();
            for (int i = 0; i < GameImageManager.MonsterModelBytes.Length; i++)
            {
                var bytes = GameImageManager.MonsterModelBytes[i];
                int totalImageSize = BitConverter.ToInt32(bytes, 0x8);
                var (_, paletteSize) = ImageCreator.FindPaletteStartAndSize(bytes, totalImageSize);
                if (paletteSize == 0x20)
                    GameImageManager.MonsterModelExlusions.Add(i);
            }
        });
        AllImagesLoaded = true;
    }

    public static void LoadGenericTextureData(int size, int offset, int count, byte[][] targetArray)
    {
        lock (FileStreamLock)
        {
            byte[] fileData = new byte[size];
            fileStream.Seek(offset, SeekOrigin.Begin);
            fileStream.ReadExactly(fileData, 0, size);

            int imagesLoaded = 0;

            for (int i = 0; i < fileData.Length - ImageCreator.startOfImageSig.Length; i++)
            {
                if (!fileData.AsSpan(i, ImageCreator.startOfImageSig.Length).SequenceEqual(ImageCreator.startOfImageSig)) continue;

                int imageSize = BitConverter.ToInt32(fileData, i + 8);
                if (imageSize <= 0 || i + imageSize > fileData.Length) continue;

                targetArray[imagesLoaded] = new byte[imageSize];
                Buffer.BlockCopy(fileData, i, targetArray[imagesLoaded], 0, imageSize);

                i += imageSize - 1;
                if (++imagesLoaded >= count) break;
            }
        }
    }

    void SaveGenericTextureData(int size, int offset, int count, byte[][] sourceArray)
    {
        lock (FileStreamLock)
        {

            byte[] fileData = new byte[size];
            fileStream.Seek(offset, SeekOrigin.Begin);
            fileStream.ReadExactly(fileData, 0, size);

            int imageIndex = 0;

            for (int i = 0; i < fileData.Length - ImageCreator.startOfImageSig.Length; i++)
            {
                if (!fileData.AsSpan(i, ImageCreator.startOfImageSig.Length).SequenceEqual(ImageCreator.startOfImageSig)) continue;

                int imageSize = BitConverter.ToInt32(fileData, i + 8);
                if (imageSize <= 0 || i + imageSize > fileData.Length) continue;

                Buffer.BlockCopy(sourceArray[imageIndex], 0, fileData, i, imageSize);

                i += imageSize - 1;
                if (++imageIndex >= count) break;
            }

            fileStream.Seek(offset, SeekOrigin.Begin);
            fileStream.Write(fileData, 0, size);
        }
    }


    public async Task SaveImageData()
    {

        if (fileStream != null)
        {

            lock (FileStreamLock)
            {
                for (int i = 0; i < PictureCount; i++)
                {

                    fileStream.Seek(PictureIsoOffset + i * PictureSize, SeekOrigin.Begin);
                    byte[] picture = GameImageManager.PictureBytes[i];
                    fileStream.Write(picture, 0, PictureSize);
                    fileStream.Flush();
                }
            }


            for (int i = 0; i < GameImageManager.PicPackImages.Count; i++)
            {
                int pictureIndex = GameImageManager.PicPackImages[i];
                if (pictureIndex == -1)
                {
                    continue;
                }
                // Rewriting an inexact entry from an unchanged picture would alter vanilla data
                bool keepInexactEntry = GameImageManager.InexactPicPackSources.TryGetValue(i, out var source)
                    && source.PictureIndex == pictureIndex
                    && source.PictureBytes.AsSpan().SequenceEqual(GameImageManager.PictureBytes[pictureIndex]);
                if (!keepInexactEntry)
                {
                    WritePicPackImage(pictureIndex, i);
                }
                byte[] bytes = BitConverter.GetBytes((ushort)GameImageManager.PicPackImages[i]);
                lock (FileStreamLock)
                {
                    fileStream.Seek(picPackArtsSLUSArray + i * 2, SeekOrigin.Begin);
                    fileStream.Write(bytes, 0, 2);
                    fileStream.Flush();

                }
            }
            lock (FileStreamLock)
            {
                for (int i = 0; i < PicMiniCount; i++)
                {

                    fileStream.Seek(PicMiniOffset + i * PicMiniSize, SeekOrigin.Begin);
                    byte[] picture = GameImageManager.PicMiniBytes[i];
                    fileStream.Write(picture, 0, PicMiniSize);
                    fileStream.Flush();

                }
            }
            lock (FileStreamLock)
            {
                for (int i = 0; i < IconImageCount; i++)
                {
                    fileStream.Seek(IconImageOffset + PS2Icon.TextureOffsets[i], SeekOrigin.Begin);
                    fileStream.Write(GameImageManager.IconImageBytes[i], 0, IconImageSize);
                    fileStream.Flush();
                }
            }
            if (AllImagesLoaded)
            {
                EditorWindow.Disabled = true;
                await Task.Run(() =>
                {

                    SaveGenericTextureData(TexAnmSize, TexAnmOffset, TexAnmCount, GameImageManager.TexAnmBytes);
                    SaveGenericTextureData(NonMonsterModelTexturesSize, NonMonsterModelTextureOffset, NonMonsterModelTextureCount, GameImageManager.ModelTextureBytes);
                    SaveGenericTextureData(TexEtcSize, TexEtcOffset, TexEtcCount, GameImageManager.TexEtcBytes);
                    SaveGenericTextureData(TexEffSize, TexEffOffset, TexEffCount, GameImageManager.TexEffBytes);
                    SaveGenericTextureData(TexEveSize, TexEveOffset, TexEveCount, GameImageManager.TexEveBytes);
                    SaveGenericTextureData(TexSysSize, TexSysOffset, TexSysCount, GameImageManager.TexSysBytes);
                    SaveGenericTextureData(MonsterModelSize, MonsterModelOffset, MonsterModelCount, GameImageManager.MonsterModelBytes);
                });
                EditorWindow.Disabled = false;
            }
        }
    }
}