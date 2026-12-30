namespace FaultLines
{
    // Rows 0-3 hold cardinal floors. The wall and portal art ends on row 28.
    // Keep all diagonal bits: a straight wall and a wall ending at a bend
    // can have the same cardinal neighbors, but cast different shadows.
    internal static class ChamberFloor
    {
        public const int AtlasRows = 89;
        public static int Tile(int walls, bool paved, int variant) =>
            walls < 16
                ? walls * 4 + (paved ? 64 : 0) + variant
                : 928 + (walls - 16) * 8 + (paved ? 4 : 0) + variant;
    }
}
