using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.Tiled.Converters;

/// <summary>
/// Converts Tiled layer XML to TilemapLayer.
/// </summary>
internal static class LayerConverter
{
    /// <summary>
    /// Converts a Tiled layer XML to a TilemapLayer.
    /// </summary>
    public static TilemapLayer Convert(TiledLayerXml xml, TilemapTilesetCollection tilesets, int tileWidth, int tileHeight)
    {
        if (xml == null)
        {
            throw new ArgumentNullException(nameof(xml));
        }

        TilemapLayer layer = xml switch
        {
            TiledTileLayerXml tileLayer => ConvertTileLayer(tileLayer, tileWidth, tileHeight),
            TiledObjectLayerXml objectLayer => ConvertObjectLayer(objectLayer),
            TiledImageLayerXml imageLayer => ConvertImageLayer(imageLayer),
            TiledGroupLayerXml groupLayer => ConvertGroupLayer(groupLayer, tilesets, tileWidth, tileHeight),
            _ => throw new TilemapParseException($"Unknown layer type: {xml.GetType().Name}")
        };

        ApplyCommonProperties(layer, xml);

        return layer;
    }

    private static TilemapTileLayer ConvertTileLayer(TiledTileLayerXml xml, int tileWidth, int tileHeight)
    {
        TilemapTile[,] tiles = TiledDataDecoder.DecodeTileData(xml.Data, xml.Width, xml.Height);

        TilemapTileLayer layer = new TilemapTileLayer(
            name: xml.Name ?? "Untitled",
            width: xml.Width,
            height: xml.Height,
            tileWidth: tileWidth,
            tileHeight: tileHeight
        );

        // Tiled uses GID 0 for empty cells; store null so the renderer skips them.
        for (int y = 0; y < xml.Height; y++)
        {
            for (int x = 0; x < xml.Width; x++)
            {
                TilemapTile tile = tiles[x, y];
                layer.SetTile(x, y, tile.GlobalId == 0 ? null : (TilemapTile?)tile);
            }
        }

        return layer;
    }

    private static TilemapObjectLayer ConvertObjectLayer(TiledObjectLayerXml xml)
    {
        TilemapObjectLayer layer = new TilemapObjectLayer(xml.Name ?? "Untitled");

        if (!string.IsNullOrEmpty(xml.DrawOrder))
        {
            layer.DrawOrder = xml.DrawOrder.ToLowerInvariant() switch
            {
                "topdown" => TilemapObjectDrawOrder.TopDown,
                "index" => TilemapObjectDrawOrder.Index,
                _ => TilemapObjectDrawOrder.TopDown
            };
        }

        if (xml.Objects != null)
        {
            foreach (TiledObjectXml objectXml in xml.Objects)
            {
                TilemapObject obj = ObjectConverter.Convert(objectXml);
                layer.AddObject(obj);
            }
        }

        return layer;
    }

    private static ImageLayer ConvertImageLayer(TiledImageLayerXml xml)
    {
        Texture2D texture = xml.Image?.Texture;
        Vector2 position = Vector2.Zero;

        ImageLayer layer = new ImageLayer(
            name: xml.Name ?? "Untitled",
            texture: texture,
            position: position
        );

        if (xml.RepeatX != 0)
        {
            layer.RepeatX = true;
        }

        if (xml.RepeatY != 0)
        {
            layer.RepeatY = true;
        }

        return layer;
    }

    private static TilemapGroupLayer ConvertGroupLayer(TiledGroupLayerXml xml, TilemapTilesetCollection tilesets, int tileWidth, int tileHeight)
    {
        TilemapGroupLayer layer = new TilemapGroupLayer(xml.Name ?? "Untitled");

        if (xml.Layers != null)
        {
            foreach (TiledLayerXml childXml in xml.Layers)
            {
                TilemapLayer childLayer = Convert(childXml, tilesets, tileWidth, tileHeight);

                if (childLayer != null)
                {
                    layer.AddLayer(childLayer);
                }
            }
        }

        return layer;
    }

    private static void ApplyCommonProperties(TilemapLayer layer, TiledLayerXml xml)
    {
        if (!string.IsNullOrEmpty(xml.Class))
        {
            layer.Class = xml.Class;
        }

        layer.Offset = new Vector2(xml.OffsetX, xml.OffsetY);
        layer.ParallaxFactor = new Vector2(xml.ParallaxX, xml.ParallaxY);
        layer.Opacity = xml.Opacity;
        layer.IsVisible = xml.Visible != 0;

        if (!string.IsNullOrEmpty(xml.TintColor))
        {
            layer.TintColor = TiledColorParser.Parse(xml.TintColor);
        }

        if (xml.Properties != null)
        {
            TiledPropertyConverter.Convert(xml.Properties, layer.Properties);
        }
    }
}
