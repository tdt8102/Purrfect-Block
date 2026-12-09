namespace PB.Domain
{
    /// <summary>A piece waiting in the tray. Style is opaque to the Domain.</summary>
    public struct TrayPiece
    {
        public CatShape Shape;
        public int StyleIndex;
        public bool Used;
        public bool HasPiece => Shape != null && !Used;
    }

    public static class GameOverValidator
    {
        /// <summary>True when no piece still in the tray fits anywhere. Used pieces are ignored.</summary>
        public static bool IsGameOver(BoardModel board, TrayPiece[] tray)
        {
            for (int i = 0; i < tray.Length; i++)
                if (tray[i].HasPiece && board.CanPlaceAnywhere(tray[i].Shape)) return false;
            return true;
        }
    }
}
