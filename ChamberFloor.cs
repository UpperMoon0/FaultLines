namespace FaultLines
{
    // The atlas builder and xTile must agree on the order of the 47 floor shapes.
    internal static class ChamberFloor
    {
        private static readonly int[] Offsets = BuildOffsets();

        public static int Canonical(int walls)
        {
            // A solid edge already casts over its two adjoining diagonal walls.
            if ((walls & 5) != 0) walls &= ~16;
            if ((walls & 6) != 0) walls &= ~32;
            if ((walls & 9) != 0) walls &= ~64;
            if ((walls & 10) != 0) walls &= ~128;
            return walls;
        }

        private static int[] BuildOffsets()
        {
            var offsets = new int[256];
            int next = 928; // after the wall and entrance rows
            for (int mask = 16; mask < offsets.Length; mask++)
                if (mask == Canonical(mask))
                {
                    offsets[mask] = next;
                    next += 8;
                }
            return offsets;
        }

        public static int Tile(int walls, bool paved, int variant)
        {
            int mask = Canonical(walls);
            return mask < 16
                ? mask * 4 + (paved ? 64 : 0) + variant
                : Offsets[mask] + (paved ? 4 : 0) + variant;
        }
    }
}
