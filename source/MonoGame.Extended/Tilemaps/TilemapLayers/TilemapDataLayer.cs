using Microsoft.Xna.Framework;

namespace MonoGame.Extended.Tilemaps;

/// <summary>
/// Represents a layer that carries data but has no visual tiles.
/// The renderer skips data layers entirely.
/// </summary>
/// <remarks>
/// <para>
/// Data layers exist to hold format-specific information that does not
/// correspond to renderable content. Common examples include LDtk IntGrid
/// layers used purely for game logic (collision types, region tags, etc.)
/// when no auto-tileset is assigned to them.
/// </para>
/// <para>
/// Format-specific data is stored in <see cref="TilemapLayer.Properties"/>.
/// Consumers cast to <see cref="TilemapDataLayer"/> and read the properties
/// they need. MGE does not interpret the property values; the meaning of
/// each property is defined by the source format and the game.
/// </para>
/// </remarks>
public class TilemapDataLayer : TilemapLayer
{
    /// <summary>Gets the width of the layer in tiles.</summary>
    public int Width { get; }

    /// <summary>Gets the height of the layer in tiles.</summary>
    public int Height { get; }

    /// <summary>Gets the width of each cell in pixels.</summary>
    public int TileWidth { get; }

    /// <summary>Gets the height of each cell in pixels.</summary>
    public int TileHeight { get; }

    /// <inheritdoc/>
    public override Rectangle Bounds =>
        new Rectangle(0, 0, Width * TileWidth, Height * TileHeight);

    /// <summary>
    /// Initializes a new instance of the <see cref="TilemapDataLayer"/> class.
    /// </summary>
    /// <param name="name">The name of the layer.</param>
    /// <param name="width">The width of the layer in tiles.</param>
    /// <param name="height">The height of the layer in tiles.</param>
    /// <param name="tileWidth">The width of each cell in pixels.</param>
    /// <param name="tileHeight">The height of each cell in pixels.</param>
    public TilemapDataLayer(string name, int width, int height, int tileWidth, int tileHeight)
        : base(name)
    {
        Width = width;
        Height = height;
        TileWidth = tileWidth;
        TileHeight = tileHeight;
    }
}
