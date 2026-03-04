using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.Tiled.Converters;

/// <summary>
/// Converts Tiled object XML to TilemapObject.
/// </summary>
internal static class ObjectConverter
{
    /// <summary>
    /// Converts a TiledObjectXml to a TilemapObject.
    /// </summary>
    public static TilemapObject Convert(TiledObjectXml xml)
    {
        if (xml == null)
        {
            throw new ArgumentNullException(nameof(xml));
        }

        TilemapObject obj;

        if (xml.Text != null)
        {
            obj = ConvertTextObject(xml);
        }
        else if (xml.Gid > 0)
        {
            obj = ConvertTileObject(xml);
        }
        else if (xml.Point != null)
        {
            obj = ConvertPointObject(xml);
        }
        else if (xml.Ellipse != null)
        {
            obj = ConvertEllipseObject(xml);
        }
        else if (xml.Polygon != null)
        {
            obj = ConvertPolygonObject(xml);
        }
        else if (xml.Polyline != null)
        {
            obj = ConvertPolylineObject(xml);
        }
        else
        {
            obj = ConvertRectangleObject(xml);
        }

        obj.Name = xml.Name ?? string.Empty;
        obj.Class = xml.Type ?? string.Empty;
        obj.Rotation = xml.Rotation;
        obj.IsVisible = xml.Visible != 0;

        if (xml.Properties != null)
        {
            TiledPropertyConverter.Convert(xml.Properties, obj.Properties);
        }

        return obj;
    }

    private static TilemapRectangleObject ConvertRectangleObject(TiledObjectXml xml)
    {
        Vector2 position = new Vector2(xml.X, xml.Y);
        Vector2 size = new Vector2(xml.Width, xml.Height);
        return new TilemapRectangleObject(xml.Id, position, size);
    }

    private static TilemapEllipseObject ConvertEllipseObject(TiledObjectXml xml)
    {
        Vector2 position = new Vector2(xml.X, xml.Y);
        Vector2 size = new Vector2(xml.Width, xml.Height);
        return new TilemapEllipseObject(xml.Id, position, size);
    }

    private static PointObject ConvertPointObject(TiledObjectXml xml)
    {
        Vector2 position = new Vector2(xml.X, xml.Y);
        return new PointObject(xml.Id, position);
    }

    private static TilemapPolygonObject ConvertPolygonObject(TiledObjectXml xml)
    {
        Vector2 position = new Vector2(xml.X, xml.Y);
        Vector2[] points = ParsePoints(xml.Polygon.Points).ToArray();
        return new TilemapPolygonObject(xml.Id, position, points);
    }

    private static TilemapPolylineObject ConvertPolylineObject(TiledObjectXml xml)
    {
        Vector2 position = new Vector2(xml.X, xml.Y);
        Vector2[] points = ParsePoints(xml.Polyline.Points).ToArray();
        return new TilemapPolylineObject(xml.Id, position, points);
    }

    private static TilemapTileObject ConvertTileObject(TiledObjectXml xml)
    {
        Vector2 position = new Vector2(xml.X, xml.Y);
        Vector2 size = new Vector2(xml.Width, xml.Height);
        TilemapTile tile = new TilemapTile((int)xml.Gid, TilemapTileFlipFlags.None);
        return new TilemapTileObject(xml.Id, position, tile, size);
    }

    private static TilemapTextObject ConvertTextObject(TiledObjectXml xml)
    {
        TiledTextXml textXml = xml.Text;
        Vector2 position = new Vector2(xml.X, xml.Y);
        Vector2 size = new Vector2(xml.Width, xml.Height);
        string text = textXml.Value ?? string.Empty;

        TilemapTextObject textObj = new TilemapTextObject(xml.Id, position, size, text)
        {
            FontFamily = textXml.FontFamily ?? "sans-serif",
            PixelSize = textXml.PixelSize,
            WordWrap = textXml.Wrap != 0,
            Color = TiledColorParser.Parse(textXml.Color) ?? Color.Black,
            Bold = textXml.Bold != 0,
            Italic = textXml.Italic != 0,
            Underline = textXml.Underline != 0,
            Strikethrough = textXml.Strikeout != 0,
            HorizontalAlign = ConvertHorizontalAlignment(textXml.HAlign),
            VerticalAlign = ConvertVerticalAlignment(textXml.VAlign)
        };

        return textObj;
    }

    private static List<Vector2> ParsePoints(string pointsString)
    {
        List<Vector2> points = new List<Vector2>();

        if (string.IsNullOrWhiteSpace(pointsString))
        {
            return points;
        }

        string[] pairs = pointsString.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string pair in pairs)
        {
            string[] coords = pair.Split(',');

            if (coords.Length == 2 &&
                float.TryParse(coords[0], out float x) &&
                float.TryParse(coords[1], out float y))
            {
                points.Add(new Vector2(x, y));
            }
        }

        return points;
    }

    private static TilemapTextObjectHorizontalAlignment ConvertHorizontalAlignment(string align)
    {
        return align?.ToLowerInvariant() switch
        {
            "left" => TilemapTextObjectHorizontalAlignment.Left,
            "center" => TilemapTextObjectHorizontalAlignment.Center,
            "right" => TilemapTextObjectHorizontalAlignment.Right,
            "justify" => TilemapTextObjectHorizontalAlignment.Justify,
            _ => TilemapTextObjectHorizontalAlignment.Left
        };
    }

    private static TilemapTextObjectVerticalAlignment ConvertVerticalAlignment(string align)
    {
        return align?.ToLowerInvariant() switch
        {
            "top" => TilemapTextObjectVerticalAlignment.Top,
            "center" => TilemapTextObjectVerticalAlignment.Center,
            "bottom" => TilemapTextObjectVerticalAlignment.Bottom,
            _ => TilemapTextObjectVerticalAlignment.Top
        };
    }
}
