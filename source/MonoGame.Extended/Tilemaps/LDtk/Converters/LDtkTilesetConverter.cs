using System;
using Microsoft.Xna.Framework.Graphics;

namespace MonoGame.Extended.Tilemaps.LDtk.Converters;

/// <summary>
/// Converts LDtk tileset definitions to TilemapTileset.
/// </summary>
internal static class LDtkTilesetConverter
{
    /// <summary>
    /// Converts an LDtk tileset definition to a TilemapTileset.
    /// </summary>
    /// <param name="tilesetDef">The LDtk tileset definition.</param>
    /// <param name="firstGlobalId">The first global tile ID for this tileset.</param>
    /// <param name="texture">The loaded texture for this tileset.</param>
    /// <returns>The converted TilemapTileset.</returns>
    public static TilemapTileset Convert(LDtkTilesetDefinition tilesetDef, int firstGlobalId, Texture2D texture)
    {
        if (tilesetDef == null)
            throw new ArgumentNullException(nameof(tilesetDef));

        if (texture == null)
            throw new ArgumentNullException(nameof(texture));

        int columns = tilesetDef.PxWid / tilesetDef.TileGridSize;
        int rows = tilesetDef.PxHei / tilesetDef.TileGridSize;
        int tileCount = columns * rows;

        TilemapTileset tileset = new TilemapTileset(
            name: tilesetDef.Identifier ?? "Untitled",
            texture: texture,
            tileWidth: tilesetDef.TileGridSize,
            tileHeight: tilesetDef.TileGridSize,
            tileCount: tileCount,
            columns: columns,
            spacing: tilesetDef.Spacing,
            margin: tilesetDef.Padding
        );

        tileset.FirstGlobalId = firstGlobalId;

        tileset.Properties["LDtk_Uid"] = TilemapPropertyValue.CreateInt(tilesetDef.Uid);

        if (!string.IsNullOrEmpty(tilesetDef.RelPath))
        {
            tileset.Properties["LDtk_RelPath"] = TilemapPropertyValue.CreateString(tilesetDef.RelPath);
        }

        return tileset;
    }
}
