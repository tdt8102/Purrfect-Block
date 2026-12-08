using System;

namespace PB.Domain
{
    /// <summary>Result of a successful placement. Phase 2 extends this with clears, score and fragments.</summary>
    public readonly struct PlaceResult
    {
        public readonly ushort InstanceId;
        public readonly CatShape Shape;
        public readonly CellCoord Anchor;
        public PlaceResult(ushort id, CatShape shape, CellCoord anchor) { InstanceId = id; Shape = shape; Anchor = anchor; }
    }

    /// <summary>The only entry point that mutates the board. Phase 1: placement only (no clears yet).</summary>
    public sealed class GameEngine
    {
        public BoardModel Board { get; } = new BoardModel();
        ushort nextInstanceId = 1;

        public bool CanPlace(CatShape shape, CellCoord anchor) => Board.CanPlace(shape, anchor);

        /// <summary>Atomic: an invalid placement throws and changes nothing (no id is consumed).</summary>
        public PlaceResult Place(CatShape shape, CellCoord anchor, byte colorId = 0)
        {
            if (!Board.CanPlace(shape, anchor)) throw new InvalidOperationException("Invalid placement " + shape.Id + " at " + anchor);
            ushort id = nextInstanceId;
            // NOTE (Phase 2): ids are only meaningful while a cat is on the board; the real instance table must recycle
            // ids. Until then wrap around but never hand out 0 (= empty) .
            nextInstanceId = (ushort)(nextInstanceId + 1);
            if (nextInstanceId == 0) nextInstanceId = 1;
            Board.Place(shape, anchor, id, colorId);
            return new PlaceResult(id, shape, anchor);
        }

        public void Reset()
        {
            Board.Clear();
            nextInstanceId = 1;
        }
    }
}
