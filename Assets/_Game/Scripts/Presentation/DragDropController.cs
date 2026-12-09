using PB.Domain;
using PB.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PB.Presentation
{
    /// <summary>
    /// Pointer to piece interaction. It never decides rules: it asks GameSession/GameEngine (Domain) whether a
    /// placement is valid and sends the placement; the cat view just plays the matching animation.
    /// </summary>
    public sealed class DragDropController : MonoBehaviour
    {
        public float LiftOffsetCells = 1.5f;      // piece centre is held this far above the finger (towards the top of the screen)
        public float TrayBandTop = 1400f / 1920f; // tray band as screen fractions from the top
        public float TrayBandBottom = 1780f / 1920f;

        PocGameView game;
        CameraController cameraController;
        IPointerSource pointer;
        int activeSlot = -1;
        CatView activeView;
        int lastRow = int.MinValue, lastCol = int.MinValue; bool lastValid;

        public bool Dragging => activeSlot >= 0;

        public void Init(PocGameView game, CameraController cam, IPointerSource pointer)
        {
            this.game = game; cameraController = cam; this.pointer = pointer;
        }

        void Update()
        {
            if (game == null) return;
            var s = pointer.Poll();
            if (!s.Available) return;

            if (activeSlot < 0)
            {
                if (s.WentDown && !IsOverUi(s.Position)) TryPick(s.Position);
            }
            else
            {
                if (s.Pressed) UpdateDrag(s.Position);
                if (s.WentUp || !s.Pressed) Release(s.Position);
            }
        }

        static bool IsOverUi(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screen };
            var results = new System.Collections.Generic.List<RaycastResult>(4);
            es.RaycastAll(data, results);
            return results.Count > 0;
        }

        void TryPick(Vector2 screen)
        {
            var c = cameraController.Cam;
            float vy = 1f - screen.y / c.pixelHeight;            // 0 at the top
            if (vy < TrayBandTop || vy > TrayBandBottom) return;
            int slot = Mathf.Clamp((int)(screen.x / c.pixelWidth * GameSession.TraySize), 0, GameSession.TraySize - 1);
            var view = game.TrayView(slot);
            if (view == null || !game.Session.Tray[slot].HasPiece) return;
            activeSlot = slot; activeView = view;
            view.Anim.BeginDrag(1f);
            lastRow = lastCol = int.MinValue;
            UpdateDrag(screen);
        }

        Vector3 CentreTarget(Vector2 screen)
        {
            Vector3 p = cameraController.GroundAtScreen(screen);
            p.z += LiftOffsetCells;      // up the screen = away from the camera = +Z on the board plane
            return p;
        }

        void UpdateDrag(Vector2 screen)
        {
            Vector3 centre = CentreTarget(screen);
            var shape = game.Session.Tray[activeSlot].Shape;
            // Root origin = footprint top-left; the footprint centre is (w/2, 0, -h/2) from it.
            activeView.Anim.DragTo(centre - new Vector3(shape.Width * 0.5f, 0f, -shape.Height * 0.5f));
            BoardGeometry.SnapAnchor(centre, shape.Width, shape.Height, out int row, out int col);
            // Only show a ghost when the footprint overlaps the board at all.
            bool overlaps = row + shape.Height > 0 && row < BoardModel.Size && col + shape.Width > 0 && col < BoardModel.Size;
            if (!overlaps) { if (lastRow != int.MinValue) game.Board.HideGhost(); lastRow = lastCol = int.MinValue; return; }
            bool inside = row >= 0 && col >= 0;
            bool valid = inside && game.Session.CanPlace(activeSlot, new CellCoord(row, col));
            if (row == lastRow && col == lastCol && valid == lastValid) return;
            lastRow = row; lastCol = col; lastValid = valid;
            ulong glow = valid ? CompletedLines(shape, row, col) : 0UL;
            game.Board.ShowGhost(shape, row, col, valid, glow);
        }

        /// <summary>Cells of every row/column that placing the piece would complete (the "almost there" hint).</summary>
        ulong CompletedLines(CatShape shape, int row, int col)
        {
            ulong occ = game.Session.Engine.Board.Occupancy | shape.PlacementMasks[row * BoardModel.Size + col];
            ulong glow = 0;
            for (int i = 0; i < BoardModel.Size; i++)
            {
                ulong rowMask = 0xFFUL << (i * BoardModel.Size);
                if ((occ & rowMask) == rowMask) glow |= rowMask;
                ulong colMask = 0x0101010101010101UL << i;
                if ((occ & colMask) == colMask) glow |= colMask;
            }
            return glow & ~game.Session.Engine.Board.Occupancy; // highlight only the cells that are still empty
        }

        void Release(Vector2 screen)
        {
            var shape = game.Session.Tray[activeSlot].Shape;
            Vector3 centre = CentreTarget(screen);
            BoardGeometry.SnapAnchor(centre, shape.Width, shape.Height, out int row, out int col);
            bool valid = row >= 0 && col >= 0 && row < BoardModel.Size && col < BoardModel.Size && game.Session.CanPlace(activeSlot, new CellCoord(row, col));
            game.Board.HideGhost();
            if (valid) game.PlaceFromTray(activeSlot, new CellCoord(row, col));
            else game.RejectToTray(activeSlot);
            activeSlot = -1; activeView = null;
        }
    }
}
