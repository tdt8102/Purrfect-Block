using System;
using System.Collections.Generic;
using PB.Domain;
using PB.Utils;

namespace PB.Gameplay
{
    /// <summary>
    /// Fills the tray with a new hand. Sees only gameplay data (the board): never ads, IAP or the wallet (AGENTS.md).
    /// Phase 3 replaces the simple generator with the adaptive one behind this interface.
    /// </summary>
    public interface IHandGenerator
    {
        void Generate(BoardModel board, TrayPiece[] tray);
    }

    /// <summary>Uniform random pick from a family pool. Shape and style use separate RNG streams (ARCHITECTURE §6).</summary>
    public sealed class SimpleHandGenerator : IHandGenerator
    {
        public readonly Pcg32 ShapeRng;
        public readonly Pcg32 StyleRng;
        readonly CatShape[] pool;
        readonly int styleCount;

        public SimpleHandGenerator(ShapeLibrary library, string[] poolFamilies, int styleCount, ulong seed)
        {
            this.styleCount = Math.Max(1, styleCount);
            ShapeRng = new Pcg32(seed, 54);
            StyleRng = new Pcg32(seed, 55);
            var list = new List<CatShape>();
            foreach (var s in library.Shapes)
                foreach (var f in poolFamilies) if (s.Family == f) { list.Add(s); break; }
            if (list.Count == 0) throw new ArgumentException("No shapes match the requested families: " + string.Join(",", poolFamilies));
            pool = list.ToArray();
        }

        public void Generate(BoardModel board, TrayPiece[] tray)
        {
            for (int i = 0; i < tray.Length; i++)
                tray[i] = new TrayPiece { Shape = pool[ShapeRng.NextInt(pool.Length)], StyleIndex = StyleRng.NextInt(styleCount), Used = false };
        }
    }
}
