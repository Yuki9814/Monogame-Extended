using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.LDtk.Converters;

/// <summary>
/// Converts LDtk levels to Tilemap.
/// </summary>
internal static class LDtkLevelConverter
{
    /// <summary>
    /// Converts an LDtk level to a Tilemap.
    /// </summary>
    /// <param name="level">The LDtk level to convert.</param>
    /// <param name="project">The parent LDtk project containing definitions.</param>
    /// <param name="graphicsDevice">The graphics device for loading textures.</param>
    /// <param name="baseDirectory">The base directory for resolving relative paths.</param>
    /// <returns>The converted Tilemap.</returns>
    public static Tilemap Convert(LDtkLevel level, LDtkProject project, GraphicsDevice graphicsDevice, string baseDirectory)
    {
        if (level == null)
            throw new ArgumentNullException(nameof(level));
        if (project == null)
            throw new ArgumentNullException(nameof(project));
        if (graphicsDevice == null)
            throw new ArgumentNullException(nameof(graphicsDevice));

        int tileSize = project.DefaultGridSize;
        if (tileSize <= 0)
            tileSize = 16; // Fallback default

        int mapWidth = level.PxWid / tileSize;
        int mapHeight = level.PxHei / tileSize;

        Tilemap tilemap = new Tilemap(
            name: level.Identifier ?? "Untitled",
            width: mapWidth,
            height: mapHeight,
            tileWidth: tileSize,
            tileHeight: tileSize,
            orientation: TilemapOrientation.Orthogonal // LDtk only supports orthogonal
        );

        if (!string.IsNullOrEmpty(level.BgColor))
        {
            tilemap.BackgroundColor = LDtkColorParser.ParseColor(level.BgColor);
        }

        ConvertTilesets(project.Defs.Tilesets, tilemap.Tilesets, graphicsDevice, baseDirectory);

        if (level.LayerInstances != null && level.LayerInstances.Count > 0)
        {
            // LDtk layers are in reverse order (top to bottom), reverse them for Tilemap
            for (int i = level.LayerInstances.Count - 1; i >= 0; i--)
            {
                LDtkLayerInstance layerInstance = level.LayerInstances[i];
                List<TilemapLayer> layers = LDtkLayerConverter.Convert(
                    layerInstance,
                    tilemap.Tilesets,
                    tileSize,
                    tileSize
                );

                foreach (TilemapLayer layer in layers)
                {
                    tilemap.Layers.Add(layer);
                }
            }
        }

        tilemap.Properties["LDtk_Iid"] = TilemapPropertyValue.CreateString(level.Iid ?? string.Empty);
        tilemap.Properties["LDtk_Uid"] = TilemapPropertyValue.CreateInt(level.Uid);
        tilemap.Properties["LDtk_WorldX"] = TilemapPropertyValue.CreateInt(level.WorldX);
        tilemap.Properties["LDtk_WorldY"] = TilemapPropertyValue.CreateInt(level.WorldY);
        tilemap.Properties["LDtk_WorldDepth"] = TilemapPropertyValue.CreateInt(level.WorldDepth);

        if (level.Neighbours != null && level.Neighbours.Count > 0)
        {
            System.Text.StringBuilder neighboursJson = new System.Text.StringBuilder("[");
            for (int i = 0; i < level.Neighbours.Count; i++)
            {
                LDtkNeighbourLevel neighbour = level.Neighbours[i];
                if (i > 0)
                    neighboursJson.Append(",");

                neighboursJson.Append("{\"dir\":\"");
                neighboursJson.Append(neighbour.Dir ?? string.Empty);
                neighboursJson.Append("\",\"levelIid\":\"");
                neighboursJson.Append(neighbour.LevelIid ?? string.Empty);
                neighboursJson.Append("\"}");
            }
            neighboursJson.Append("]");

            tilemap.Properties["LDtk_Neighbours"] = TilemapPropertyValue.CreateString(neighboursJson.ToString());
        }

        if (level.FieldInstances != null && level.FieldInstances.Count > 0)
        {
            LDtkFieldConverter.Convert(level.FieldInstances.ToArray(), tilemap.Properties);
        }

        return tilemap;
    }

    private static void ConvertTilesets(
        List<LDtkTilesetDefinition> tilesetDefs,
        TilemapTilesetCollection tilesets,
        GraphicsDevice graphicsDevice,
        string baseDirectory)
    {
        int currentFirstGid = 1;

        foreach (LDtkTilesetDefinition tilesetDef in tilesetDefs)
        {
            Texture2D texture = null;
            if (!string.IsNullOrEmpty(tilesetDef.RelPath))
            {
                string texturePath = System.IO.Path.Combine(baseDirectory, tilesetDef.RelPath);
                texture = LoadTexture(texturePath, graphicsDevice, tilesetDef.PxWid, tilesetDef.PxHei);
            }

            if (texture == null)
            {
                texture = new Texture2D(graphicsDevice, tilesetDef.PxWid, tilesetDef.PxHei);
            }

            TilemapTileset tileset = LDtkTilesetConverter.Convert(
                tilesetDef,
                currentFirstGid,
                texture
            );

            tilesets.Add(tileset);
            currentFirstGid += tileset.TileCount;
        }
    }

    private static Texture2D LoadTexture(string filePath, GraphicsDevice graphicsDevice, int width, int height)
    {
        if (!System.IO.File.Exists(filePath))
        {
            throw new System.IO.FileNotFoundException(
                $"Tileset texture file not found: {filePath}",
                filePath);
        }

        try
        {
            using (System.IO.Stream stream = System.IO.File.OpenRead(filePath))
            {
                return Texture2D.FromStream(graphicsDevice, stream);
            }
        }
        catch (System.Exception ex) when (!(ex is System.IO.FileNotFoundException))
        {
            throw new TilemapParseException(
                $"Failed to load tileset texture from file: {filePath}",
                ex);
        }
    }
}
