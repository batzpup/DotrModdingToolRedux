using DotrModdingTool2IMGUI;

namespace GameplayPatches
{
    // *_GetMinimumTask_RevoltMission counts enemy units in slots 1..10 until it reaches the
    // Change of Heart target, but compares the slot number against the target's full ownerId
    // (side << 8 | slot). For an AI on side 0 the target is on side 1, so the compare never
    // matches and the AI always picks the last enemy unit. Mask the target to its slot.
    public class AiRevoltFix : Patch
    {
        // andi s5,v0,0xffff -> andi s5,v0,0xff
        static int Pegasus = 0x138A30 - DataAccess.IsoSlusRamOffset;
        static int Yugi = 0x161F80 - DataAccess.IsoSlusRamOffset;
        static int DeckMasterK = 0x1720E0 - DataAccess.IsoSlusRamOffset;

        static readonly byte[] Fixed = { 0xFF, 0x00, 0x55, 0x30 };
        static readonly byte[] Vanilla = { 0xFF, 0xFF, 0x55, 0x30 };

        public override bool IsApplied()
        {
            return dataAccess.CheckIfPatchApplied(DeckMasterK, Fixed);
        }

        protected override void Apply()
        {
            dataAccess.ApplyPatch(Pegasus, Fixed);
            dataAccess.ApplyPatch(Yugi, Fixed);
            dataAccess.ApplyPatch(DeckMasterK, Fixed);
        }

        protected override void Remove()
        {
            dataAccess.ApplyPatch(Pegasus, Vanilla);
            dataAccess.ApplyPatch(Yugi, Vanilla);
            dataAccess.ApplyPatch(DeckMasterK, Vanilla);
        }
    }
}
