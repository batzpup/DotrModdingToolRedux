using DotrModdingTool2IMGUI;
namespace GameplayPatches {
/// Makes the slot reel stop delay fixed instead of random.
/// When a reel is stopped, ShSlot_Act adds (rand() >> 4) % 3 extra card-lengths before it snaps.
/// Each of the three rand() calls (one per reel) is replaced with "li v0, 0x10", so the
/// extra delay is always one card-length. With no extra delay at all, reels with an even
/// number of cards could only stop every other card in the middle row; one card-length avoids that.
public class RemoveRNGFromSlots : Patch {
    static readonly int[] randCallLocations = {
        0x2861B4 - DataAccess.IsoSlusRamOffset, // Square reel
        0x286324 - DataAccess.IsoSlusRamOffset, // Triangle reel
        0x286488 - DataAccess.IsoSlusRamOffset, // Circle reel
    };

    static readonly byte[] fixedDelay = ToBytes(new uint[] { 0x24020010 }); // li v0, 0x10
    static readonly byte[] callRand = ToBytes(new uint[] { 0x0C066972 });   // jal rand (0x0019a5c8)

    // Older versions of this patch cleared Slots.useRandomDelay in TaSlot_SetSlotInitialData,
    // which caused the every-other-card problem. Always put the original instruction back.
    static readonly int legacyLocation = 0x2511B4 - DataAccess.IsoSlusRamOffset;
    static readonly byte[] legacyPatched = { 0x01, 0x00, 0x60, 0xa2 };  // sb zero, 0x1(s3)
    static readonly byte[] legacyOriginal = { 0x01, 0x00, 0x62, 0xa2 }; // sb v0, 0x1(s3)

    public override bool IsApplied() {
        // Treat an ISO that still has the old patch as applied, so saving upgrades it.
        return dataAccess.CheckIfPatchApplied(randCallLocations[0], fixedDelay) ||
               dataAccess.CheckIfPatchApplied(legacyLocation, legacyPatched);
    }

    protected override void Apply() {
        dataAccess.ApplyPatch(legacyLocation, legacyOriginal);
        foreach (int location in randCallLocations) {
            dataAccess.ApplyPatch(location, fixedDelay);
        }
    }

    protected override void Remove() {
        dataAccess.ApplyPatch(legacyLocation, legacyOriginal);
        foreach (int location in randCallLocations) {
            dataAccess.ApplyPatch(location, callRand);
        }
    }
}
}
