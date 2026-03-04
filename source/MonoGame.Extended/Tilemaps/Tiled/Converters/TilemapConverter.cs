using System;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.Tiled.Converters;

/// <summary>
/// Converts Tiled map XML to Tilemap.
/// </summary>
internal static class TilemapConverter
{
    /// <summary>
    /// Converts a TiledMapXml to a Tilemap.
    /// </summary>
    public static Tilemap Convert(TiledMapXml xml)
    {
        if (xml == null)
        {
            throw new ArgumentNullException(nameof(xml));
        }

        TilemapOrientation orientation = ConvertOrientation(xml.Orientation);

        Tilemap tilemap = new Tilemap(
            name: "Untitled",
            width: xml.Width,
            height: xml.Height,
            tileWidth: xml.TileWidth,
            tileHeight: xml.TileHeight,
            orientation: orientation
        );

        if (!string.IsNullOrEmpty(xml.BackgroundColor))
        {
            tilemap.BackgroundColor = TiledColorParser.Parse(xml.BackgroundColor);
        }

        foreach (TiledTilesetRefXml tilesetRef in xml.Tilesets)
        {
            TiledTilesetXml tilesetXml = tilesetRef.TilesetData ?? tilesetRef;
            TilemapTileset tileset = TilesetConverter.Convert(tilesetXml, tilesetRef.FirstGlobalId);
            tilemap.Tilesets.Add(tileset);
        }

        foreach (TiledLayerXml layerXml in xml.Layers)
        {
            TilemapLayer layer = LayerConverter.Convert(layerXml, tilemap.Tilesets, xml.TileWidth, xml.TileHeight);

            if (layer != null)
            {
                tilemap.Layers.Add(layer);
            }
        }

        if (xml.Properties != null)
        {
            TiledPropertyConverter.Convert(xml.Properties, tilemap.Properties);
        }

        return tilemap;
    }

    private static TilemapOrientation ConvertOrientation(string orientation)
    {
        if (string.IsNullOrEmpty(orientation))
        {
            return TilemapOrientation.Orthogonal;
        }

        return orientation.ToLowerInvariant() switch
        {
            "orthogonal" => TilemapOrientation.Orthogonal,
            "isometric" => TilemapOrientation.Isometric,
            "staggered" => TilemapOrientation.Staggered,
            "hexagonal" => TilemapOrientation.Hexagonal,
            _ => throw new TilemapParseException($"Unknown map orientation: '{orientation}'")
        };
    }
}
