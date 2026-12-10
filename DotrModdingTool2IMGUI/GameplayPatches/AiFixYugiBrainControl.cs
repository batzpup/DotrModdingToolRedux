using DotrModdingTool2IMGUI;

namespace GameplayPatches
{
    // AI_Yugi_IsOpenUnit only flips a set Brain Control when AI_Yugi_IsUseRevolt(...) == 1,
    // but that function returns -1 (no target) or (targetOwnerId << 16 | ...), never 1.
    // Treat any non-negative result as "has a target".
    public class AiFixYugiBrainControl : Patch
    {
        // bne v0,v1,0x162364 -> bltz v0,0x162364
        static int patchLocation = 0x162348 - DataAccess.IsoSlusRamOffset;

        static readonly byte[] Fixed = { 0x06, 0x00, 0x40, 0x04 };
        static readonly byte[] Vanilla = { 0x06, 0x00, 0x43, 0x14 };

        public override bool IsApplied()
        {
            return dataAccess.CheckIfPatchApplied(patchLocation, Fixed);
        }

        protected override void Apply()
        {
            dataAccess.ApplyPatch(patchLocation, Fixed);
        }

        protected override void Remove()
        {
            dataAccess.ApplyPatch(patchLocation, Vanilla);
        }
    }
}
