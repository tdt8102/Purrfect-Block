using PB.Domain;
using PB.Gameplay;
using UnityEngine;

namespace PB.Presentation
{
    /// <summary>
    /// Binds the PocSession (Domain/Gameplay) to cat views: owns the tray views and board registry.
    /// Model first: the placement is committed to the session, then the view animates toward the exact anchor.
    /// </summary>
    public sealed class PocGameView : MonoBehaviour
    {
        public PocSession Session { get; private set; }
        public BoardView Board { get; private set; }
        public System.Action<int> OnPlaced; // placement cell count (HUD hook)
        public System.Action OnReset;

        CatVisualFactory factory;
        CameraController cam;
        readonly CatView[] trayViews = new CatView[PocSession.TraySize];
        public Transform[] TrayCushions;
        public float TrayScaleMax = 0.78f;
        public float TrayBoxCells = 3.3f;   // each slot's footprint box in world units at tray scale 1

        public CatView TrayView(int i) => trayViews[i];

        public void Init(PocSession session, BoardView board, CatVisualFactory factory, CameraController cam)
        {
            Session = session; Board = board; this.factory = factory; this.cam = cam;
            RebuildTray(true);
        }

        public Vector3 SlotCentre(int slot)
        {
            float x = (slot + 0.5f) / PocSession.TraySize;
            return cam.GroundAtViewport(new Vector2(x, 1f - 1590f / 1920f));
        }

        float TrayScale(CatShape s) => Mathf.Min(TrayScaleMax, TrayBoxCells / Mathf.Max(s.Width, s.Height));

        /// <summary>Re-seat tray views at their slot homes (also called after camera or aspect changes).</summary>
        public void LayoutTray(bool snap)
        {
            if (TrayCushions != null)
                for (int i = 0; i < TrayCushions.Length && i < PocSession.TraySize; i++)
                    if (TrayCushions[i] != null) TrayCushions[i].position = SlotCentre(i);
            for (int i = 0; i < PocSession.TraySize; i++)
            {
                var v = trayViews[i];
                if (v == null) continue;
                var shape = Session.Tray[i].Shape;
                float sc = TrayScale(shape);
                Vector3 centre = SlotCentre(i);
                Vector3 root = centre - new Vector3(shape.Width * 0.5f, 0f, -shape.Height * 0.5f) * sc;
                if (snap) v.Anim.Snap(root, sc, CatMode.Tray); else v.Anim.SetTrayHome(root, sc);
            }
        }

        void RebuildTray(bool snap)
        {
            for (int i = 0; i < PocSession.TraySize; i++)
            {
                if (trayViews[i] != null && trayViews[i].Anim.Mode == CatMode.Tray) { factory.Release(trayViews[i]); }
                trayViews[i] = null;
                if (!Session.Tray[i].HasPiece) continue;
                var v = factory.Get(Session.Tray[i].Shape.Id, Session.Tray[i].StyleIndex);
                trayViews[i] = v;
            }
            LayoutTray(true);
        }

        public void PlaceFromTray(int slot, CellCoord anchor)
        {
            var view = trayViews[slot];
            var shape = Session.Tray[slot].Shape;
            int style = Session.Tray[slot].StyleIndex;
            var res = Session.Place(slot, anchor, out bool refilled);   // commit to the model first
            trayViews[slot] = null;
            Board.AddPlaced(res.InstanceId, view, shape, anchor);
            view.Anim.DropOnBoard(BoardGeometry.CellOrigin(anchor.Row, anchor.Col));
            OnPlaced?.Invoke(shape.CellCount);
            if (refilled) { RebuildTray(true); }
        }

        /// <summary>Place an already-committed model cat (prefill) without animation.</summary>
        public CatView SpawnStatic(CatShape shape, int style, CellCoord anchor, int instanceId)
        {
            var v = factory.Get(shape.Id, style);
            v.Anim.Snap(BoardGeometry.CellOrigin(anchor.Row, anchor.Col), 1f, CatMode.Placed);
            v.Expression.SetBase(CatExpression.Relaxed);
            Board.AddPlaced(instanceId, v, shape, anchor);
            return v;
        }

        public void RejectToTray(int slot)
        {
            var v = trayViews[slot];
            if (v != null) v.Anim.ReturnToTray();
        }

        public void ResetBoard()
        {
            foreach (var v in Board.AllPlacedViews()) factory.Release(v);
            Board.ClearPlacedRegistry();
            for (int i = 0; i < PocSession.TraySize; i++) if (trayViews[i] != null) { factory.Release(trayViews[i]); trayViews[i] = null; }
            Session.ResetBoard();
            Board.HideGhost();
            RebuildTray(true);
            OnReset?.Invoke();
        }
    }
}
