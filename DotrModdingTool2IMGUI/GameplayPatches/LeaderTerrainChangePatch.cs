using DotrModdingTool2IMGUI;
//AI assisted
namespace GameplayPatches
{
    /// Rewrites LDChangeLand (0x2717A0, 0x8C bytes) in place as a table lookup, so the Terrain created by the
    /// Terrain Change Leader Ability can be chosen for every monster kind.
    /// Only caller is Ta_Do_MoveEfc (0x24F894): a0 = leader kind, returns the new terrain in v0.
    ///
    /// Code: 8 words. Table: 21 bytes (one Terrain per kind, Dragon 0 .. Immortal 20) right after the code.
    /// Kinds >= 21 return Normal, like vanilla's default case. Only v0 and v1 are used, also like vanilla,
    /// so ToonLeadersMovePatch (hooks the caller at 0x24F89C and reads v0) still works on top of this.
    public class LeaderTerrainChangePatch : Patch
    {
        public const int KindCount = CardKind.MonsterKindCount;

        const int FunctionRam = 0x2717A0;
        const int FunctionByteLength = 0x8C;
        public static readonly int patchLocation = FunctionRam - DataAccess.IsoSlusRamOffset;

        const int TableRam = 0x2717C0; // right after the 8 code words
        public static readonly int tableLocation = TableRam - DataAccess.IsoSlusRamOffset;

        /// Vanilla terrain for each kind, indexed by CardKind.CardKindEnum.
        public static Terrain[] Vanilla()
        {
            Terrain[] terrains = new Terrain[KindCount];
            Array.Fill(terrains, Terrain.Normal);
            terrains[(int)CardKind.CardKindEnum.Spellcaster] = Terrain.Dark;
            terrains[(int)CardKind.CardKindEnum.Fiend] = Terrain.Dark;
            terrains[(int)CardKind.CardKindEnum.Insect] = Terrain.Forest;
            terrains[(int)CardKind.CardKindEnum.Dinosaur] = Terrain.Wasteland;
            terrains[(int)CardKind.CardKindEnum.Aqua] = Terrain.Sea;
            terrains[(int)CardKind.CardKindEnum.Immortal] = Terrain.Crush;
            return terrains;
        }

        static readonly uint[] rewriteCode = {
            0x2C830015, // sltiu v1, a0, 21             ; monster kind?
            0x10600004, // beqz  v1, end
            0x24020007, //  li   v0, 7                  ; default: Normal
            0x3C030027, // lui   v1, 0x0027
            0x00641821, // addu  v1, v1, a0
            0x906217C0, // lbu   v0, 0x17C0(v1)         ; table[kind] at 0x2717C0
            // end:
            0x03E00008, // jr    ra
            0x00000000, //  nop
        };

        static readonly byte[] originalBytes = new byte[FunctionByteLength] { 0x14, 0x00, 0x02, 0x24, 0x1F, 0x00, 0x82, 0x10, 0x09, 0x00, 0x02, 0x24, 0x10, 0x00, 0x02, 0x24, 0x19, 0x00, 0x82, 0x10, 0x04, 0x00, 0x02, 0x24, 0x0A, 0x00, 0x02, 0x24, 0x13, 0x00, 0x82, 0x10, 0x01, 0x00, 0x02, 0x24, 0x09, 0x00, 0x02, 0x24, 0x0D, 0x00, 0x82, 0x10, 0x28, 0x16, 0x00, 0x70, 0x07, 0x00, 0x02, 0x24, 0x07, 0x00, 0x82, 0x50, 0x05, 0x00, 0x02, 0x24, 0x01, 0x00, 0x03, 0x24, 0x03, 0x00, 0x83, 0x10, 0x00, 0x00, 0x00, 0x00, 0x0E, 0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00, 0x05, 0x00, 0x02, 0x24, 0x0B, 0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00, 0x28, 0x16, 0x00, 0x70, 0x08, 0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x02, 0x24, 0x05, 0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00, 0x04, 0x00, 0x02, 0x24, 0x02, 0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00, 0x09, 0x00, 0x02, 0x24, 0x08, 0x00, 0xE0, 0x03, 0x00, 0x00, 0x00, 0x00 };

        public override bool IsApplied()
        {
            // Rewrite starts with sltiu v1,a0,21; beqz v1 where vanilla starts with li v0,0x14; beq a0,v0.
            return dataAccess.CheckIfPatchApplied(patchLocation, ToBytes([rewriteCode[0], rewriteCode[1]]));
        }

        public void Apply(Terrain[] terrains)
        {
            byte[] code = new byte[FunctionByteLength]; // everything after the table stays 0 = nop
            byte[] codeBytes = ToBytes(rewriteCode);
            Array.Copy(codeBytes, code, codeBytes.Length);

            for (int kind = 0; kind < KindCount; kind++)
            {
                code[codeBytes.Length + kind] = (byte)terrains[kind];
            }

            dataAccess.ApplyPatch(patchLocation, code);
        }

        /// Reads the kind -> terrain table back from an ISO that has this patch applied.
        public Terrain[] ReadFromIso()
        {
            byte[] table = dataAccess.ReadBytes(tableLocation, KindCount);
            Terrain[] terrains = new Terrain[KindCount];
            for (int kind = 0; kind < KindCount; kind++)
            {
                terrains[kind] = (Terrain)table[kind];
            }
            return terrains;
        }

        protected override void Remove()
        {
            if (IsApplied())
            {
                dataAccess.ApplyPatch(patchLocation, originalBytes);
            }
        }

        public void ApplyOrRemove(bool apply, Terrain[] terrains)
        {
            if (apply)
            {
                Apply(terrains);
            }
            else
            {
                Remove();
            }
        }
    }
}
