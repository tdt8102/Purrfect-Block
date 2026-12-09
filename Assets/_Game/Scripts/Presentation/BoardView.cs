using System.Collections.Generic;
using PB.Domain;
using UnityEngine;

namespace PB.Presentation
{
    /// <summary>
    /// Presentation of the board: one 64-quad mesh for ghost/highlight (single draw call) and the registry of cat
    /// views placed on the board. The BoardModel stays the truth; AssertMatchesModel verifies the view agrees.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        public Material GhostMaterial;
        public float GhostHeight = 0.03f;

        public static readonly Color ValidColor = new Color(0.953f, 0.827f, 0.545f, 1f);   // Honey Yellow
        public static readonly Color InvalidColor = new Color(0.85f, 0.38f, 0.38f, 1f);
        public static readonly Color GlowColor = new Color(1f, 0.89f, 0.62f, 1f);

        Mesh mesh;
        readonly Color[] colors = new Color[BoardModel.Size * BoardModel.Size * 4];
        readonly Vector2[] styles = new Vector2[BoardModel.Size * BoardModel.Size * 4];
        bool ghostDirty;

        readonly Dictionary<int, PlacedCat> placed = new Dictionary<int, PlacedCat>();
        struct PlacedCat { public CatView View; public CatShape Shape; public CellCoord Anchor; }

        void Awake() { Build(); }

        void Build()
        {
            if (mesh != null) return;
            const int n = BoardModel.Size;
            var verts = new Vector3[n * n * 4];
            var uv = new Vector2[n * n * 4];
            var tris = new int[n * n * 6];
            for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                int q = r * n + c, vi = q * 4;
                Vector3 o = BoardGeometry.CellOrigin(r, c);
                verts[vi + 0] = new Vector3(o.x, GhostHeight, o.z - 1f);
                verts[vi + 1] = new Vector3(o.x + 1f, GhostHeight, o.z - 1f);
                verts[vi + 2] = new Vector3(o.x + 1f, GhostHeight, o.z);
                verts[vi + 3] = new Vector3(o.x, GhostHeight, o.z);
                uv[vi + 0] = new Vector2(0, 0); uv[vi + 1] = new Vector2(1, 0); uv[vi + 2] = new Vector2(1, 1); uv[vi + 3] = new Vector2(0, 1);
                int ti = q * 6;
                tris[ti + 0] = vi; tris[ti + 1] = vi + 2; tris[ti + 2] = vi + 1;
                tris[ti + 3] = vi; tris[ti + 4] = vi + 3; tris[ti + 5] = vi + 2;
            }
            mesh = new Mesh { name = "GhostCells" };
            mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tris;
            mesh.colors = colors; mesh.SetUVs(1, styles);
            mesh.bounds = new Bounds(new Vector3(0, 0, 0), new Vector3(9, 1, 9));
            if (!TryGetComponent(out MeshFilter mf)) mf = gameObject.AddComponent<MeshFilter>();
            if (!TryGetComponent(out MeshRenderer mr)) mr = gameObject.AddComponent<MeshRenderer>();
            mf.sharedMesh = mesh; mr.sharedMaterial = GhostMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            HideGhost();
        }

        void SetCell(int row, int col, float style, Color color)
        {
            int vi = (row * BoardModel.Size + col) * 4;
            for (int i = 0; i < 4; i++) { styles[vi + i] = new Vector2(style, 0f); colors[vi + i] = color; }
        }

        public void HideGhost()
        {
            if (mesh == null) Build();
            System.Array.Clear(styles, 0, styles.Length);
            ghostDirty = true; Flush();
        }

        /// <summary>
        /// Show the ghost footprint (valid or invalid, clipped to the board) and glow the rows/columns that the
        /// placement would complete (glowMask = bitboard of cells in those lines).
        /// </summary>
        public void ShowGhost(CatShape shape, int row, int col, bool valid, ulong glowMask)
        {
            System.Array.Clear(styles, 0, styles.Length);
            for (int i = 0; i < BoardModel.Size * BoardModel.Size; i++)
                if ((glowMask >> i & 1UL) != 0) SetCell(i / BoardModel.Size, i % BoardModel.Size, 3f, GlowColor);
            foreach (var cell in shape.Cells)
            {
                int r = row + cell.Row, c = col + cell.Col;
                if (r < 0 || r >= BoardModel.Size || c < 0 || c >= BoardModel.Size) continue;
                SetCell(r, c, valid ? 1f : 2f, valid ? ValidColor : InvalidColor);
            }
            ghostDirty = true; Flush();
        }

        void Flush()
        {
            if (!ghostDirty) return;
            mesh.SetColors(colors); mesh.SetUVs(1, styles);
            ghostDirty = false;
        }

        // ------------------------------------------------------------------ placed cats
        public void AddPlaced(int instanceId, CatView view, CatShape shape, CellCoord anchor)
        {
            placed[instanceId] = new PlacedCat { View = view, Shape = shape, Anchor = anchor };
            view.InstanceId = instanceId;
        }

        /// <summary>Drop a view from the registry (its cat left the board). The caller returns the view to the pool.</summary>
        public bool RemovePlaced(int instanceId, out CatView view)
        {
            if (placed.TryGetValue(instanceId, out var p)) { view = p.View; placed.Remove(instanceId); return true; }
            view = null; return false;
        }

        public IEnumerable<CatView> AllPlacedViews() { foreach (var p in placed.Values) yield return p.View; }
        public void ClearPlacedRegistry() { placed.Clear(); }
        public int PlacedCount => placed.Count;

        /// <summary>
        /// Debug/test: the views must cover exactly the occupied cells of the model, with matching owners, and each
        /// view's root must sit exactly on its anchor once settled. Returns false with a description otherwise.
        /// </summary>
        public bool AssertMatchesModel(BoardModel board, bool requireSettled, out string error)
        {
            ulong covered = 0;
            foreach (var kv in placed)
            {
                var p = kv.Value;
                foreach (var cell in p.Shape.Cells)
                {
                    int r = p.Anchor.Row + cell.Row, c = p.Anchor.Col + cell.Col;
                    if (board.Get(r, c).CatInstanceId != kv.Key) { error = $"cell ({r},{c}) owned by {board.Get(r, c).CatInstanceId}, view says {kv.Key}"; return false; }
                    covered |= 1UL << (r * BoardModel.Size + c);
                }
                if (requireSettled)
                {
                    Vector3 expected = BoardGeometry.CellOrigin(p.Anchor.Row, p.Anchor.Col);
                    Vector3 actual = p.View.transform.position;
                    if (Mathf.Abs(expected.x - actual.x) > 1e-3f || Mathf.Abs(expected.z - actual.z) > 1e-3f)
                    { error = $"view {kv.Key} off grid: expected {expected} actual {actual}"; return false; }
                }
            }
            if (covered != board.Occupancy) { error = $"views cover {covered:X} but model occupancy is {board.Occupancy:X}"; return false; }
            error = null; return true;
        }
    }
}
