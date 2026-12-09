using System;
using PB.Domain;

namespace PB.Gameplay
{
    /// <summary>
    /// One game: owns the engine and the tray. UI sends commands (CanPlace/Place); everything that changes the board
    /// goes through GameEngine. Pure C#, no Unity references. There is deliberately no "resolving" state: the model
    /// is final the moment Place returns, so the next move is allowed while effects are still playing.
    /// </summary>
    public sealed class GameSession
    {
        public const int TraySize = 3;
        public readonly GameEngine Engine;
        public readonly TrayPiece[] Tray = new TrayPiece[TraySize];
        readonly IHandGenerator generator;

        public int Score => Engine.Score;
        public int Placements { get; private set; }
        public bool IsGameOver { get; private set; }

        public GameSession(ShapeLibrary library, IHandGenerator generator, ScoringRules rules = null)
        {
            Engine = new GameEngine(library, rules);
            this.generator = generator ?? throw new ArgumentNullException(nameof(generator));
            NewHand();
        }

        /// <summary>Convenience for tests and the sandbox: a simple random generator over some shape families.</summary>
        public GameSession(ShapeLibrary library, string[] poolFamilies, int styleCount, ulong seed, ScoringRules rules = null)
            : this(library, new SimpleHandGenerator(library, poolFamilies, styleCount, seed), rules) { }

        public bool CanPlace(int slot, CellCoord anchor) =>
            !IsGameOver && (uint)slot < TraySize && Tray[slot].HasPiece && Engine.CanPlace(Tray[slot].Shape, anchor);

        /// <summary>
        /// Place the slot's piece. Throws (and changes nothing) if the game is over, the slot is empty/used or the placement is invalid.
        /// The returned MoveResult is reused by the next call. After the last tray piece a new hand is generated and
        /// Game Over is evaluated against that hand (GDD R9).
        /// </summary>
        public MoveResult Place(int slot, CellCoord anchor, out bool trayRefilled)
        {
            if (!CanPlace(slot, anchor)) throw new InvalidOperationException("Cannot place slot " + slot + " at " + anchor);
            var piece = Tray[slot];
            var res = Engine.Place(piece.Shape, anchor, (byte)piece.StyleIndex);
            Tray[slot].Used = true;
            Placements++;
            trayRefilled = false;
            bool any = false;
            for (int i = 0; i < TraySize; i++) any |= Tray[i].HasPiece;
            if (!any) { NewHand(); trayRefilled = true; }
            IsGameOver = GameOverValidator.IsGameOver(Engine.Board, Tray);
            return res;
        }

        public void NewGame()
        {
            Engine.Reset();
            Placements = 0;
            NewHand();
        }

        void NewHand()
        {
            generator.Generate(Engine.Board, Tray);
            IsGameOver = GameOverValidator.IsGameOver(Engine.Board, Tray);
        }
    }
}
