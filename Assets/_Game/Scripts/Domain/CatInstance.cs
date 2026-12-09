namespace PB.Domain
{
    /// <summary>
    /// A cat on the board: a label for a group of cells. Fragments left by a partial clear are ordinary instances
    /// (ParentId traces where they came from). Cells, not instances, decide gameplay.
    /// </summary>
    public readonly struct CatInstance
    {
        public readonly ushort Id;
        public readonly ushort ParentId;   // 0 when placed directly by the player
        public readonly CatShape Shape;
        public readonly byte ColorId;
        public readonly CellCoord Anchor;
        public readonly ulong CellMask;
        public bool Alive => Id != 0;
        public CatInstance(ushort id, ushort parentId, CatShape shape, byte colorId, CellCoord anchor, ulong cellMask)
        { Id = id; ParentId = parentId; Shape = shape; ColorId = colorId; Anchor = anchor; CellMask = cellMask; }
    }

    /// <summary>One piece produced by resolving a clear against one instance. Cleared fragments are VFX actors only (NewInstanceId = 0).</summary>
    public struct FragmentPlan
    {
        public ushort ParentId;
        public ushort NewInstanceId;   // 0 for cleared fragments
        public CatShape Shape;
        public CellCoord Anchor;
        public ulong CellMask;
        public byte ColorId;
        public bool Cleared;
    }
}
