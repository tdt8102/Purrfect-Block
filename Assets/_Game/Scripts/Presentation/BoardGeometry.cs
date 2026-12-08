using PB.Domain;
using UnityEngine;

namespace PB.Presentation
{
    /// <summary>
    /// Board space. The board lies on the XZ plane (y = 0) centred on the origin, 1 world unit per cell.
    /// Row 0 is the top row (+Z, away from the camera), column 0 is the left column (-X).
    /// A cat's footprint space has the same orientation, so world = AnchorOrigin(anchor) + footprintPoint.
    /// </summary>
    public static class BoardGeometry
    {
        public const float Half = BoardModel.Size * 0.5f;

        /// <summary>World position of the top-left corner of a cell.</summary>
        public static Vector3 CellOrigin(int row, int col) => new Vector3(col - Half, 0f, Half - row);
        public static Vector3 CellCenter(int row, int col) => new Vector3(col + 0.5f - Half, 0f, Half - row - 0.5f);

        public static void WorldToCell(Vector3 world, out float row, out float col)
        {
            col = world.x + Half;
            row = Half - world.z;
        }

        /// <summary>Snap a footprint (width x height) whose centre is at 'world' to the nearest anchor (may be outside the board).</summary>
        public static void SnapAnchor(Vector3 centreWorld, int width, int height, out int row, out int col)
        {
            WorldToCell(centreWorld, out float r, out float c);
            col = Mathf.RoundToInt(c - width * 0.5f);
            row = Mathf.RoundToInt(r - height * 0.5f);
        }
    }
}
