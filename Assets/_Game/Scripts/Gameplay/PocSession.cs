using System;
using PB.Domain;
using PB.Utils;

namespace PB.Gameplay
{
    public struct TraySlot
    {
        public CatShape Shape;
        public int StyleIndex;   // index into the visual palette (presentation decides what it means)
        public bool Used;
        public bool HasPiece => Shape != null && !Used;
    }

    /// <summary>
    /// Phase 1 sandbox session: a tray of 3 random pieces from the PoC shape pool and placement only (no clears yet).
    /// Pure C#, seeded, no Unity references. Shape choice and visual style use separate RNG streams so changing the
    /// palette never changes the sequence of shapes (ARCHITECTURE §6).
    /// </summary>
    public sealed class PocSession
    {
        public const int TraySize = 3;
        public readonly GameEngine Engine = new GameEngine();
        public readonly Pcg32 ShapeRng;
        public readonly Pcg32 StyleRng;
        public readonly TraySlot[] Tray = new TraySlot[TraySize];
        readonly CatShape[] pool;
        readonly int styleCount;
        public int Score { get; private set; }
        public int Placements { get; private set; }

        public PocSession(ShapeLibrary library, string[] poolFamilies, int styleCount, ulong seed)
        {
            this.styleCount = Math.Max(1, styleCount);
            ShapeRng = new Pcg32(seed, 54);
            StyleRng = new Pcg32(seed, 55);
            var list = new System.Collections.Generic.List<CatShape>();
            foreach (var s in library.Shapes)
                foreach (var f in poolFamilies) if (s.Family == f) { list.Add(s); break; }
            if (list.Count == 0) throw new ArgumentException("No shapes match the requested families: " + string.Join(",", poolFamilies));
            pool = list.ToArray();
            Refill();
        }

        public void Refill()
        {
            for (int i = 0; i < TraySize; i++)
                Tray[i] = new TraySlot { Shape = pool[ShapeRng.NextInt(pool.Length)], StyleIndex = StyleRng.NextInt(styleCount), Used = false };
        }

        public bool CanPlace(int slot, CellCoord anchor) => Tray[slot].HasPiece && Engine.CanPlace(Tray[slot].Shape, anchor);

        /// <summary>Place the slot's piece. Throws (and changes nothing) if the slot is empty/used or the placement is invalid.</summary>
        public PlaceResult Place(int slot, CellCoord anchor, out bool trayRefilled)
        {
            if (!CanPlace(slot, anchor)) throw new InvalidOperationException("Cannot place slot " + slot + " at " + anchor);
            var piece = Tray[slot];
            var res = Engine.Place(piece.Shape, anchor, (byte)piece.StyleIndex);
            Tray[slot].Used = true;
            Score += piece.Shape.CellCount;   // Phase 1 placeholder: replaced by ScoreSystem + ScoringConfig in Phase 3
            Placements++;
            trayRefilled = false;
            bool any = false;
            for (int i = 0; i < TraySize; i++) any |= Tray[i].HasPiece;
            if (!any) { Refill(); trayRefilled = true; }
            return res;
        }

        public void ResetBoard()
        {
            Engine.Reset();
            Score = 0; Placements = 0;
            Refill();
        }

        /// <summary>True when no remaining tray piece fits anywhere (placeholder for Phase 2 GameOverValidator).</summary>
        public bool IsStuck()
        {
            for (int i = 0; i < TraySize; i++)
                if (Tray[i].HasPiece && Engine.Board.CanPlaceAnywhere(Tray[i].Shape)) return false;
            return true;
        }
    }
}
