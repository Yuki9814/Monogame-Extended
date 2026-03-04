using Microsoft.Xna.Framework;

namespace MonoGame.Extended.Tilemaps
{
    /// <summary>
    /// Represents a point object in a tilemap with no spatial extent.
    /// </summary>
    public class PointObject : TilemapObject
    {
        /// <inheritdoc/>
        public override RectangleF Bounds
        {
            get
            {
                return new(Position.X, Position.Y, 0, 0);
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PointObject"/> class.
        /// </summary>
        /// <param name="id">The unique identifier for the object.</param>
        /// <param name="position">The position of the point.</param>
        public PointObject(int id, Vector2 position) : base(id, position)
        {
        }
    }
}
