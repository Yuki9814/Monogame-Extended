namespace MonoGame.Extended.Tilemaps
{
    /// <summary>
    /// Specifies the orientation of a tilemap.
    /// </summary>
    public enum TilemapOrientation
    {
        /// <summary>
        /// Standard grid layout where tiles are arranged in rows and columns.
        /// </summary>
        Orthogonal,

        /// <summary>
        /// Diamond-shaped grid layout where tiles are rotated 45 degrees.
        /// </summary>
        Isometric,

        /// <summary>
        /// Hexagonal or isometric layout with staggered rows or columns.
        /// </summary>
        Staggered,

        /// <summary>
        /// Hexagonal grid layout.
        /// </summary>
        Hexagonal
    }
}
