using DotrModdingTool2IMGUI;

namespace GameplayPatches
{
    // TaLogic_GetInputQueFromMinimumTask (Revive task) presses Down (task->loc & 0xf) times on the
    // graveyard screen, so any target at filtered index 16+ selects index % 16 instead. The mask
    // exists because the AI input queue only holds 32 inputs.
    //
    // Replacement loop: while the remaining index is >= 10 press R1 (page down, scroll + 5),
    // then press Down for the rest. Lands exactly on the target for every list size up to the
    // 120-card grave limit, and never needs more presses than vanilla for index <= 38.
    public class AiFixReviveSelection : Patch
    {
        static int patchLocation = 0x276A28 - DataAccess.IsoSlusRamOffset;

        static readonly byte[] Fixed =
        {
            0x21, 0x20, 0x22, 0x02, // addu  a0,s1,v0
            0x04, 0x00, 0x05, 0x92, // lbu   a1,4(s0)        ; target index (low byte of loc)
            0x0A, 0x00, 0xA2, 0x28, // slti  v0,a1,10
            0x00, 0x40, 0x03, 0x24, // li    v1,0x4000       ; Down
            0x03, 0x00, 0x40, 0x14, // bnez  v0,emit
            0xFF, 0xFF, 0xA5, 0x24, // addiu a1,a1,-1
            0x08, 0x00, 0x03, 0x24, // li    v1,0x8          ; R1 (page down)
            0xFC, 0xFF, 0xA5, 0x24, // addiu a1,a1,-4
            0x04, 0x00, 0xA0, 0x04, // emit: bltz a1,0x276A5C
            0x60, 0x01, 0x83, 0xA4, // sh    v1,0x160(a0)    ; overwritten by the final CROSS on exit
            0x02, 0x00, 0x84, 0x24, // addiu a0,a0,2
            0xF6, 0xFF, 0x00, 0x10, // b     0x276A30
            0x01, 0x00, 0x73, 0x26  // addiu s3,s3,1
        };

        static readonly byte[] Vanilla =
        {
            0x21, 0x20, 0x22, 0x02, 0x00, 0x40, 0x03, 0x24, 0x05, 0x00, 0x00, 0x10, 0x28, 0x2E, 0x00, 0x70,
            0x60, 0x01, 0x83, 0xA4, 0x02, 0x00, 0x84, 0x24, 0x01, 0x00, 0x73, 0x26, 0x01, 0x00, 0xA5, 0x24,
            0x04, 0x00, 0x02, 0x96, 0x0F, 0x00, 0x42, 0x30, 0x2A, 0x10, 0xA2, 0x00, 0xF8, 0xFF, 0x40, 0x14,
            0x00, 0x00, 0x00, 0x00
        };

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
