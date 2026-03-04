using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.Tiled.Converters;

/// <summary>
/// Converts Tiled tileset XML to TilemapTileset.
/// </summary>
internal static class TilesetConverter
{
    /// <summary>
    /// Converts a TiledTilesetXml to a TilemapTileset.
    /// </summary>
    public static TilemapTileset Convert(TiledTilesetXml xml, int firstGlobalId)
    {
        if (xml == null)
        {
            throw new ArgumentNullException(nameof(xml));
        }

        Texture2D texture = xml.Image?.Texture;

        TilemapTileset tileset = new TilemapTileset(
            name: xml.Name ?? "Untitled",
            texture: texture,
            tileWidth: xml.TileWidth,
            tileHeight: xml.TileHeight,
            tileCount: xml.TileCount,
            columns: xml.Columns,
            spacing: xml.Spacing,
            margin: xml.Margin
        );

        tileset.FirstGlobalId = firstGlobalId;

        if (xml.TileOffset != null)
        {
            tileset.TileOffset = new Vector2(xml.TileOffset.X, xml.TileOffset.Y);
        }

        if (xml.Tiles != null)
        {
            foreach (TiledTileXml tileXml in xml.Tiles)
            {
                TilemapTileData tileData = ConvertTile(tileXml);
                tileset.AddTileData(tileData);
            }
        }

        if (xml.Properties != null)
        {
            TiledPropertyConverter.Convert(xml.Properties, tileset.Properties);
        }

        return tileset;
    }

    private static TilemapTileData ConvertTile(TiledTileXml xml)
    {
        TilemapTileData tileData = new TilemapTileData(xml.Id);

        if (!string.IsNullOrEmpty(xml.Type))
        {
            tileData.Class = xml.Type;
        }

        if (xml.Probability > 0)
        {
            tileData.Probability = xml.Probability;
        }

        if (xml.Image != null && xml.Image.Texture != null)
        {
            tileData.CustomImage = xml.Image.Texture;
        }

        if (xml.Animation != null && xml.Animation.Frames != null)
        {
            List<TilemapTileAnimationFrame> frames = new List<TilemapTileAnimationFrame>();

            foreach (TiledAnimationFrameXml frameXml in xml.Animation.Frames)
            {
                frames.Add(new TilemapTileAnimationFrame(
                    tileId: frameXml.TileId,
                    duration: frameXml.Duration
                ));
            }

            tileData.Animation = new TilemapTileAnimation(frames.ToArray());
        }

        if (xml.ObjectGroup != null && xml.ObjectGroup.Objects != null)
        {
            foreach (TiledObjectXml objXml in xml.ObjectGroup.Objects)
            {
                TilemapObject obj = ObjectConverter.Convert(objXml);
                tileData.CollisionObjects.Add(obj);
            }
        }

        if (xml.Properties != null)
        {
            TiledPropertyConverter.Convert(xml.Properties, tileData.Properties);
        }

        return tileData;
    }
}
