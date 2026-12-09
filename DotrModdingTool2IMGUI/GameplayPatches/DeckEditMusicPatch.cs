using DotrModdingTool2IMGUI;
namespace GameplayPatches;

// SzGame_ReqBGM case 6 (SzGame mode 6 = BuildDeck): delay slot "li a0,0x5" at RAM 0x1AACE4 before jal SzSound_PlayBGM
public class DeckEditMusicPatch : Patch
{
    public static int DeckEditTrackPtr = 0x1AACE4 - DataAccess.IsoSlusRamOffset;
    public const byte DefaultTrack = 0x05;

    public override bool IsApplied()
    {
        return !dataAccess.CheckIfPatchApplied(DeckEditTrackPtr, new byte[4] { DefaultTrack, 0x00, 0x04, 0x24 });
    }

    public void Apply(byte trackNumber)
    {
        dataAccess.ApplyPatch(DeckEditTrackPtr, new byte[4] { trackNumber, 0x00, 0x04, 0x24 });
    }

    protected override void Remove()
    {
        dataAccess.ApplyPatch(DeckEditTrackPtr, new byte[4] { DefaultTrack, 0x00, 0x04, 0x24 });
    }
}
