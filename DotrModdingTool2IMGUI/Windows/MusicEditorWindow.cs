using System.Drawing;
using System.Numerics;
using DiscUtils.Iso9660;
using GameplayPatches;
using ImGuiNET;
using NAudio;
using NAudio.MediaFoundation;
using NAudio.Wave;
namespace DotrModdingTool2IMGUI;

public class MusicEditorWindow : IImGuiWindow
{
    
    public static MusicEditorWindow Instance;
    
    static int AddCustomMusicPtr = 0x17ac58;
    static int TaTuto_DrawTrapArea = 0x24f800;

    const float PlaybackVolume = 0.2f;
    WaveOutEvent? waveOut;
    Mp3FileReader? mp3Reader;
    bool isMusicPlaying = false;
    bool hasAudioDevice;

    volatile bool audioDeviceLost;
    DateTime nextAudioDeviceCheck = DateTime.MinValue;
    DataAccess dataAccess = DataAccess.Instance;
    public Dictionary<int, int> DuelistMusic = new Dictionary<int, int>();
    string MusicDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Music");
    string playStopButton = "Play";
    string playStopDisabled = "No Audio Device Detected";
    string playStopDisplay;
    int currentDuelistSelected;
    int currentTrackIndex;
    int currentSlotMusicIndex;
    int currentDeckEditMusicIndex = DeckEditMusicPatch.DefaultTrack - 1;
    int playerTrackIndex;
    bool scrollToTrack = true;
    public bool bSaveMusicChanges;
    ImFontPtr font;
    public static Action<bool> OnSaveCustomMusic;

    Vector4 WarningColor = new Vector4(192f / 256f, 100f / 256f,  24f / 256f, 0.80f);
    Vector4 WarningHover = new Vector4(234f / 256f,  96f / 256f,  72f / 256f, 0.92f);
    
    #region StringsArrays

    public static ModdedStringName[] MusicTargets;

    public static string[] defaultMusicTargets = new[] {
        "Tutorial",
        "Seto",
        "Weevil Underwood",
        "Rex Raptor",
        "Keith",
        "Ishtar",
        "Necromancer",
        "Darkness-ruler",
        "Labyrinth-ruler",
        "Pegasus Crawford",
        "Richard Slysheen of York",
        "Tea",
        "T.Tristan Grey",
        "Margaret Mai Beaufort",
        "Mako",
        "Joey",
        "J.Shadi Morton",
        "Jasper Dice Tudor",
        "Bakura",
        "Yugi",
        "MFL Skull Knight",
        "MFL Chakra"
    };

    public static string[] musicTracks = new[] {
        "01_Opening_Cutscene",
        "02_Main_Menu",
        "03_Custom_Duel",
        "04_Map_Music",
        "05_Deck_Creation",
        "06_N/A",
        "07_Tutorial_Duel",
        "08_Battle_Music_Red",
        "09_Battle_Music_White",
        "10_Seto",
        "11_Yugi",
        "12_MFL_White",
        "13_Normal_Battle",
        "14_Meadow_Battle",
        "15_Mountain_Battle",
        "16_Sea_Battle",
        "17_Forest_Battle",
        "18_Wasteland_Battle",
        "19_Crush_Battle",
        "20_Dark_Battle",
        "21_Toon_Battle",
        "22_Lab_Battle",
        "23_Victory",
        "24_New_Game",
        "25_Simon_Summoning",
        "26_Setos_Arrival",
        "27_Talk_With_Yugi",
        "28_Yugi_Arrives_At_Dover",
        "29_Pegasus_Betrayal",
        "30_Defeat_Richard_Cutscene",
        "31_Seto_Summoning_Ritual1",
        "32_Seto_Summong_Ritual2",
        "33_Summon_MFLS",
        "34_Find_Setos_Book",
        "35_Mako_Theme",
        "36_Summon_MFLC",
        "37_Seto_Hands_You_Badge",
        "38_End_Game_Yorkist",
        "39_N/A",
        "40_Custom_Duel",
        "41_Trade",
        "42_Defeat",
        "43_Exodia",
        "44_MFL_Red"
    };

    #endregion

    public static class MusicList
    {
        public static int[] defaultSongs = new int[22] { 7, 10, 8, 8, 8, 8, 8, 8, 8, 8, 8, 9, 9, 9, 9, 9, 9, 9, 9, 11, 12, 44 };
    }

    public MusicEditorWindow()
    {
        LoadDefaultMusic();
        font = FontManager.GetFont(FontManager.FontFamily.NotoSansJP,32);
        Instance = this;
    }

    static MusicEditorWindow()
    {
        MusicTargets = new ModdedStringName[defaultMusicTargets.Length];
    }

    public void LoadMusicFromIso()
    {
        bSaveMusicChanges = new CustomMusicPatch().IsApplied();
        LoadDefaultMusic();

        if (bSaveMusicChanges)
        {
            int j = 0;
            byte[] bytes = dataAccess.ReadBytes(TaTuto_DrawTrapArea, 288);
            for (int i = 12; j < 22; i += 12)
            {
                DuelistMusic[j] = bytes[i];
                j++;
            }
        }
        currentTrackIndex = DuelistMusic[currentDuelistSelected] - 1;
        currentSlotMusicIndex = Math.Clamp(dataAccess.ReadBytes(SlotMusicPatch.SlotTrackPtr, 1)[0] - 1, 0, musicTracks.Length - 1);
        currentDeckEditMusicIndex = Math.Clamp(dataAccess.ReadBytes(DeckEditMusicPatch.DeckEditTrackPtr, 1)[0] - 1, 0, musicTracks.Length - 1);
        ReloadStrings();
    }

    public static void ReloadStrings()
    {
        for (int i = 0; i < MusicTargets.Length; i++)
        {
            if (i > 0 && i < 20)
            {
                MusicTargets[i] = new ModdedStringName(defaultMusicTargets[i], Enemies.EnemyNameList[i].Current);
            }
            else if (i == 20 || i == 21)
            {
                MusicTargets[i] = new ModdedStringName(defaultMusicTargets[i], $"{StringEditor.StringTable[i + StringEditor.DuelistNameOffsetStart]} ({Deck.DeckList[i + 26].DeckLeader.Name.Current})");
            }
            else
            {
                MusicTargets[i] = new ModdedStringName(defaultMusicTargets[i], defaultMusicTargets[i]);
            }

        }
        
    }

    public void Render()
    {
        ImGui.PushFont(font);

        if (!dataAccess.IsIsoLoaded)
        {
            ImGui.Text("Please load ISO file");
            ImGui.PopFont();
            return;
        }

        UpdateAudioDeviceState();
        if (!hasAudioDevice)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Red).value);
            ImGui.TextWrapped("No audio output device detected. Music preview is disabled until an audio output device is connected.");
            ImGui.PopStyleColor();
        }

        ImGui.PushStyleColor(ImGuiCol.Text, new GuiColour(Color.Orange).value);
        ImGui.TextWrapped(
            "Duelist music changes require (and will enable) Fast Intro, as they use spare bytes available from skipping the Tutorial. See Patches.");
        ImGui.PopStyleColor();
        if (ImGui.Checkbox("Save music changes", ref bSaveMusicChanges))
        {
            OnSaveCustomMusic?.Invoke(bSaveMusicChanges);
        }
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Enables Fast Intro");
        }

        Vector2 avail = ImGui.GetContentRegionAvail();
        float spacing = ImGui.GetStyle().ItemSpacing.X;
        float leftWidth = avail.X * 2f / 3f;
        float rightWidth = avail.X - leftWidth - spacing;

        float panelsTopScreenY = ImGui.GetCursorScreenPos().Y;
        float tabContentTopScreenY = panelsTopScreenY;
        if (ImGui.BeginChild("MusicTabsPanel", new Vector2(leftWidth, avail.Y), ImGuiChildFlags.None))
        {
            if (ImGui.BeginTabBar("MusicTabs"))
            {
                if (ImGui.BeginTabItem("Duelist Music"))
                {
                    tabContentTopScreenY = ImGui.GetCursorScreenPos().Y;
                    RenderDuelistMusicTab();
                    ImGui.EndTabItem();
                }
                if (ImGui.BeginTabItem("Misc Music"))
                {
                    tabContentTopScreenY = ImGui.GetCursorScreenPos().Y;
                    RenderMiscMusicTab();
                    ImGui.EndTabItem();
                }
                ImGui.EndTabBar();
            }
        }
        ImGui.EndChild();

        ImGui.SameLine();

        float tabBarHeight = tabContentTopScreenY - panelsTopScreenY;
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + tabBarHeight);
        float playerHeight = avail.Y - tabBarHeight;
        if (ImGui.BeginChild("MusicPlayerPanel", new Vector2(rightWidth, playerHeight), ImGuiChildFlags.Border))
        {
            RenderMusicPlayer(playerHeight);
        }
        ImGui.EndChild();

        ImGui.PopFont();
    }

    void RenderDuelistMusicTab()
    {
        Vector2 avail = ImGui.GetContentRegionAvail();
        float spacing = ImGui.GetStyle().ItemSpacing.X;
        float halfWidth = (avail.X - spacing) / 2f;

        if (ImGui.BeginChild("DuelistSelectPanel", new Vector2(halfWidth, avail.Y), ImGuiChildFlags.Border))
        {
            ImGui.Text("Duelist Select");
            if (ImGui.BeginListBox("##DuelistMusic", new Vector2(-1, ImGui.GetContentRegionAvail().Y)))
            {
                for (int i = 0; i < MusicTargets.Length; i++)
                {
                    bool isSelected = currentDuelistSelected == i;
                    if (ImGui.Selectable(MusicTargets[i].Current, isSelected))
                    {
                        currentDuelistSelected = i;
                        currentTrackIndex = DuelistMusic[currentDuelistSelected] - 1;
                        scrollToTrack = true;
                    }
                    if (isSelected)
                    {
                        ImGui.SetItemDefaultFocus();
                    }
                }
                ImGui.EndListBox();
            }
        }
        ImGui.EndChild();

        ImGui.SameLine();

        if (ImGui.BeginChild("MusicSelectPanel", new Vector2(halfWidth, avail.Y), ImGuiChildFlags.Border))
        {
            ImGui.Text("Music Select");
            if (ImGui.BeginListBox("##MusicSelect", new Vector2(-1, ImGui.GetContentRegionAvail().Y)))
            {
                for (int i = 0; i < musicTracks.Length; i++)
                {
                    bool isSelected = currentTrackIndex == i;
                    if (ImGui.Selectable(musicTracks[i], isSelected))
                    {
                        currentTrackIndex = i;
                        DuelistMusic[currentDuelistSelected] = currentTrackIndex + 1;
                    }
                    if (isSelected)
                    {
                        ImGui.SetItemDefaultFocus();
                        if (scrollToTrack)
                        {
                            ImGui.SetScrollHereY(0.5f);
                            scrollToTrack = false;
                        }
                    }
                }
                ImGui.EndListBox();
            }
        }
        ImGui.EndChild();
    }

    void RenderMiscMusicTab()
    {
        ImGui.Text("Slots Music");
        ImGui.SetNextItemWidth(-1);
        if (ImGui.BeginCombo("##SlotsMusic", musicTracks[currentSlotMusicIndex]))
        {
            for (int i = 0; i < musicTracks.Length; i++)
            {
                bool isSelected = currentSlotMusicIndex == i;
                if (ImGui.Selectable(musicTracks[i], isSelected))
                {
                    currentSlotMusicIndex = i;
                }
                if (isSelected)
                {
                    ImGui.SetItemDefaultFocus();
                }
            }
            ImGui.EndCombo();
        }

        ImGui.Spacing();
        ImGui.Text("Deck Edit Music");
        ImGui.SetNextItemWidth(-1);
        if (ImGui.BeginCombo("##DeckEditMusic", musicTracks[currentDeckEditMusicIndex]))
        {
            for (int i = 0; i < musicTracks.Length; i++)
            {
                bool isSelected = currentDeckEditMusicIndex == i;
                if (ImGui.Selectable(musicTracks[i], isSelected))
                {
                    currentDeckEditMusicIndex = i;
                }
                if (isSelected)
                {
                    ImGui.SetItemDefaultFocus();
                }
            }
            ImGui.EndCombo();
        }
    }

    void RenderMusicPlayer(float avail_Y)
    {
        ImGui.Text("Music Player");
        ImGui.Separator();

        float buttonHeight = Math.Max(ImGui.GetWindowSize().Y / 10, 72);
        Vector2 ButtonSize = new Vector2(ImGui.GetContentRegionAvail().X, buttonHeight);
     
        int smallBoxCount = 6 + Math.Clamp((int)(avail_Y - 504) / 36, 0, 6);
        float listHeight = smallBoxCount * 36;


        ImGui.BeginDisabled(!hasAudioDevice);
        if (ImGui.BeginListBox("##PlayerSelect", new Vector2(-1, listHeight)))
        {
            for (int i = 0; i < musicTracks.Length; i++)
            {
                bool isSelected = playerTrackIndex == i;
                if (ImGui.Selectable(musicTracks[i], isSelected))
                {
                    playerTrackIndex = i;
                    PlaySelectedTrack(playerTrackIndex);
                }
                if (isSelected)
                    ImGui.SetItemDefaultFocus();
            }
            ImGui.EndListBox();
        }

        playStopDisplay = hasAudioDevice ? playStopButton : playStopDisabled;
        if (ImGui.Button(playStopDisplay, ButtonSize))
        {
            if (!isMusicPlaying)
            {
                PlaySelectedTrack(playerTrackIndex);
            }
            else
            {
                StopMusic();
            }
        }
        ImGui.EndDisabled();

        if (ImGui.Button("Extract Music", ButtonSize))
        {
            Task.Run(async () => await StartMusicTask());
        }

        ImGui.PushStyleColor(ImGuiCol.Button, WarningColor);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, WarningHover);
        if (ImGui.Button("Reset to Default", ButtonSize))
        {
            LoadDefaultMusic();
            currentTrackIndex = DuelistMusic[currentDuelistSelected] - 1;
            scrollToTrack = true;
        }
        ImGui.PopStyleColor(2);
    }

    void UpdateAudioDeviceState()
    {
        if (audioDeviceLost)
        {
            audioDeviceLost = false;
            ReleaseAudioOutput();
            nextAudioDeviceCheck = DateTime.MinValue;
        }
     
        if (isMusicPlaying && waveOut?.PlaybackState == PlaybackState.Stopped)
        {
            mp3Reader?.Dispose();
            mp3Reader = null;
            isMusicPlaying = false;
            playStopButton = "Play";
        }
        if (DateTime.Now < nextAudioDeviceCheck)
        {
            return;
        }
        nextAudioDeviceCheck = DateTime.Now.AddSeconds(1);
        hasAudioDevice = WaveInterop.waveOutGetNumDevs() > 0;
        if (!hasAudioDevice)
        {
            ReleaseAudioOutput();
        }
    }

    void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception != null)
        {
            audioDeviceLost = true;
        }
    }

    void ReleaseAudioOutput()
    {
        if (waveOut != null)
        {
            waveOut.PlaybackStopped -= OnPlaybackStopped;
            try
            {
                waveOut.Dispose();
            }
            catch (MmException)
            {
                
            }
            waveOut = null;
        }
        mp3Reader?.Dispose();
        mp3Reader = null;
        isMusicPlaying = false;
        playStopButton = "Play";
    }


    public void Free()
    {

    }

    void LoadDefaultMusic()
    {
        DuelistMusic.Clear();
        for (int i = 0; i < 22; i++)
        {
            DuelistMusic.TryAdd(i, MusicList.defaultSongs[i]);
        }
        currentSlotMusicIndex = 20;
        currentDeckEditMusicIndex = DeckEditMusicPatch.DefaultTrack - 1;
    }


    public async Task StartMusicTask()
    {
        EditorWindow.Disabled = true;
        EditorWindow._modalPopup.Show("Extracting Music. Please wait.", "Loading Music");
        await Task.Run(() => GetMusicFiles());
        EditorWindow.Disabled = false;
    }

    Task GetMusicFiles()
    {

        if (!Directory.Exists(MusicDirectory))
        {
            Directory.CreateDirectory(MusicDirectory);
        }
        
        var extractedFiles = new List<(string IsoFile, string PcmPath)>();
        lock (DataAccess.FileStreamLock)
        {
            using FileStream isoStream = new FileStream(DataAccess.Instance.currentIsoPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using CDReader isoFile = new CDReader(isoStream, true);
          
            for (int i = 0; i < 5; i++)
            {
                var fileEntry = isoFile.GetFiles($"SOUND\\BGM\\0{i}");
                if (fileEntry == null)
                {
                    if (ImGui.BeginPopup("resultFailure"))
                    {
                        ImGui.Text("File not found in ISO");
                        if (ImGui.Button("Close"))
                        {
                            ImGui.CloseCurrentPopup();
                        }
                        ImGui.EndPopup();
                    }
                    return Task.CompletedTask;
                }

                
                foreach (var file in fileEntry)
                {
                    if (!Path.GetFileName(file).StartsWith("00"))
                        continue;
                    string fileName = Path.GetFileName(file);
                    string extractedFilePath = Path.Combine("Music", fileName.Substring(0, fileName.Length - 2));
                    using (FileStream fileStream = File.Create(extractedFilePath))
                    using (var pcm = isoFile.OpenFile(file, FileMode.Open))
                    {
                        pcm.CopyTo(fileStream);
                    }
                    extractedFiles.Add((file, extractedFilePath));
                }
            }
        }

        MediaFoundationApi.Startup();
        foreach (var (file, extractedFilePath) in extractedFiles)
        {
            using (FileStream fileStream = File.OpenRead(extractedFilePath))
            {
                string mp3FilePath = Path.Combine(MusicDirectory, Path.GetFileNameWithoutExtension(file) + ".mp3");
                var desiredBitRate = 0;
                var pcmReader = new RawSourceWaveStream(fileStream, new WaveFormat(48000, 16, 1));
                MediaFoundationEncoder.EncodeToMp3(pcmReader, mp3FilePath, desiredBitRate);
            }
        }

        CleanUpPcms();
        MediaFoundationApi.Shutdown();
        return Task.CompletedTask;
    }

    void CleanUpPcms()
    {
        string[] pcmFiles = Directory.GetFiles(MusicDirectory, "*.pcm");
        foreach (string pcmFile in pcmFiles)
        {
            File.Delete(pcmFile);
        }
    }

    void PlaySelectedTrack(int trackNumber)
    {
        StopMusic();
        if (!hasAudioDevice)
        {
            return;
        }
        if (musicTracks[trackNumber].EndsWith("N/A"))
        {
            return;
        }
        string selectedMp3FilePath = Path.Combine(MusicDirectory, "00" + musicTracks[trackNumber].Substring(0, 2) + ".mp3");
        if (File.Exists(selectedMp3FilePath))
        {
            try
            {
                if (waveOut == null)
                {
                    waveOut = new WaveOutEvent();
                    waveOut.PlaybackStopped += OnPlaybackStopped;
                }
                mp3Reader = new Mp3FileReader(selectedMp3FilePath);
                waveOut.Init(mp3Reader);
                waveOut.Volume = PlaybackVolume;
                waveOut.Play();
                playStopButton = "Stop";
                isMusicPlaying = true;
            }
            catch (MmException)
            {
                ReleaseAudioOutput();
                hasAudioDevice = false;
                nextAudioDeviceCheck = DateTime.Now.AddSeconds(1);
            }
        }
        else
        {
             EditorWindow._modalPopup.Show("No local music found please extract the music from the game", "Music needs extracting");
        }
    }

    public void StopMusic()
    {
        if (waveOut != null && waveOut.PlaybackState != PlaybackState.Stopped)
        {
            try
            {
                waveOut.Stop();
            }
            catch (MmException)
            {
                ReleaseAudioOutput();
                return;
            }
            mp3Reader?.Dispose();
            isMusicPlaying = false;
            playStopButton = "Play";
        }
    }

    void ChangeSlotMusic()
    {
        new SlotMusicPatch().Apply((byte)(currentSlotMusicIndex + 1));
    }

    public void SaveMusicChanges()
    {
        new CustomMusicPatch().ApplyOrRemove(bSaveMusicChanges, DuelistMusic);
        ChangeSlotMusic();
        new DeckEditMusicPatch().Apply((byte)(currentDeckEditMusicIndex + 1));

    }
}