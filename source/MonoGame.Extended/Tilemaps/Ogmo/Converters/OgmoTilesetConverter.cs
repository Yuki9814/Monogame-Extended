using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.Ogmo.Converters;

/// <summary>
/// Converts Ogmo tileset definitions to <see cref="TilemapTileset"/>.
/// </summary>
internal static class OgmoTilesetConverter
{
    /// <summary>
    /// Converts an Ogmo tileset template to a <see cref="TilemapTileset"/>.
    /// </summary>
    /// <param name="template">The Ogmo tileset template.</param>
    /// <param name="firstGlobalId">The first global tile ID for this tileset.</param>
    /// <param name="graphicsDevice">The graphics device for loading textures.</param>
    /// <param name="baseDirectory">The base directory for resolving relative paths.</param>
    /// <returns>A <see cref="TilemapTileset"/> instance.</returns>
    public static TilemapTileset Convert(
        OgmoTilesetTemplate template,
        int firstGlobalId,
        GraphicsDevice graphicsDevice,
        string baseDirectory)
    {
        if (template == null)
            throw new ArgumentNullException(nameof(template));
        if (graphicsDevice == null)
            throw new ArgumentNullException(nameof(graphicsDevice));

        Texture2D texture = LoadTexture(template, graphicsDevice, baseDirectory);

        int columns = CalculateColumns(texture.Width, template.TileWidth, template.TileSeparationX);
        int rows = CalculateRows(texture.Height, template.TileHeight, template.TileSeparationY);
        int tileCount = columns * rows;

        TilemapTileset tileset = new TilemapTileset(
            name: template.Label,
            texture: texture,
            tileWidth: template.TileWidth,
            tileHeight: template.TileHeight,
            tileCount: tileCount,
            columns: columns,
            spacing: template.TileSeparationX,  // Use X separation for spacing
            margin: 0  // Ogmo doesn't support margin
        );

        tileset.FirstGlobalId = firstGlobalId;

        return tileset;
    }

    private static Texture2D LoadTexture(
        OgmoTilesetTemplate template,
        GraphicsDevice graphicsDevice,
        string baseDirectory)
    {
        if (!string.IsNullOrEmpty(template.Image) && template.Image.StartsWith("data:image"))
        {
            try
            {
                return LoadTextureFromBase64(template.Image, graphicsDevice);
            }
            catch
            {
                // Fall through to file path loading
            }
        }

        if (!string.IsNullOrEmpty(template.Path))
        {
            string texturePath = Path.IsPathRooted(template.Path)
                ? template.Path
                : Path.Combine(baseDirectory, template.Path);

            return LoadTextureFromFile(texturePath, graphicsDevice);
        }

        throw new TilemapParseException(
            $"Tileset '{template.Label}' has no valid image data or path.");
    }

    private static Texture2D LoadTextureFromBase64(string dataUri, GraphicsDevice graphicsDevice)
    {
        // Format: "data:image/png;base64,iVBORw0KGg..."
        int commaIndex = dataUri.IndexOf(',');
        if (commaIndex < 0)
            throw new TilemapParseException("Invalid data URI format: missing comma");

        string base64Data = dataUri.Substring(commaIndex + 1);
        byte[] imageBytes = System.Convert.FromBase64String(base64Data);

        using (MemoryStream memoryStream = new MemoryStream(imageBytes))
        {
            return Texture2D.FromStream(graphicsDevice, memoryStream);
        }
    }

    private static Texture2D LoadTextureFromFile(string filePath, GraphicsDevice graphicsDevice)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                $"Tileset texture file not found: {filePath}",
                filePath);
        }

        try
        {
            using (FileStream stream = File.OpenRead(filePath))
            {
                return Texture2D.FromStream(graphicsDevice, stream);
            }
        }
        catch (Exception ex) when (!(ex is FileNotFoundException))
        {
            throw new TilemapParseException(
                $"Failed to load tileset texture from file: {filePath}",
                ex);
        }
    }

    private static int CalculateColumns(int textureWidth, int tileWidth, int separationX)
    {
        if (tileWidth <= 0)
            return 0;

        int effectiveTileWidth = tileWidth + separationX;
        int columns = (textureWidth + separationX) / effectiveTileWidth;

        return Math.Max(0, columns);
    }

    private static int CalculateRows(int textureHeight, int tileHeight, int separationY)
    {
        if (tileHeight <= 0)
            return 0;

        int effectiveTileHeight = tileHeight + separationY;
        int rows = (textureHeight + separationY) / effectiveTileHeight;

        return Math.Max(0, rows);
    }
}
