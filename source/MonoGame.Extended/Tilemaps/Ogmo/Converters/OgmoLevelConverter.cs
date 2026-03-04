using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.Ogmo.Converters;

/// <summary>
/// Converts Ogmo level data to <see cref="Tilemap"/>.
/// </summary>
internal static class OgmoLevelConverter
{
    /// <summary>
    /// Converts an Ogmo level to a <see cref="Tilemap"/>.
    /// </summary>
    /// <param name="level">The Ogmo level data.</param>
    /// <param name="project">The Ogmo project.</param>
    /// <param name="graphicsDevice">The graphics device for loading textures.</param>
    /// <param name="baseDirectory">The base directory for resolving relative paths.</param>
    /// <returns>A <see cref="Tilemap"/> instance.</returns>
    public static Tilemap Convert(
        OgmoLevel level,
        OgmoProject project,
        GraphicsDevice graphicsDevice,
        string baseDirectory)
    {
        if (level == null)
            throw new ArgumentNullException(nameof(level));
        if (project == null)
            throw new ArgumentNullException(nameof(project));
        if (graphicsDevice == null)
            throw new ArgumentNullException(nameof(graphicsDevice));

        int gridSize = (int)(project.LayerGridDefaultSize?.X ?? 16);

        int mapWidth = (int)(level.Width / gridSize);
        int mapHeight = (int)(level.Height / gridSize);

        Tilemap tilemap = new Tilemap(
            name: Path.GetFileNameWithoutExtension(level.OgmoVersion) ?? "Ogmo Level",
            width: mapWidth,
            height: mapHeight,
            tileWidth: gridSize,
            tileHeight: gridSize,
            orientation: TilemapOrientation.Orthogonal  // Ogmo only supports orthogonal
        );

        if (!string.IsNullOrEmpty(project.BackgroundColor))
        {
            tilemap.BackgroundColor = OgmoColorParser.ParseColor(project.BackgroundColor);
        }

        int currentFirstGid = 1;
        Dictionary<string, TilemapTileset> tilesetsByName = new Dictionary<string, TilemapTileset>();

        if (project.Tilesets != null)
        {
            foreach (OgmoTilesetTemplate tilesetTemplate in project.Tilesets)
            {
                TilemapTileset tileset = OgmoTilesetConverter.Convert(
                    tilesetTemplate,
                    currentFirstGid,
                    graphicsDevice,
                    baseDirectory);

                tilemap.Tilesets.Add(tileset);
                tilesetsByName[tileset.Name] = tileset;

                currentFirstGid += tileset.TileCount;
            }
        }

        // Convert layers (in order - Ogmo layers are already back-to-front)
        if (level.Layers != null && project.Layers != null)
        {
            for (int i = 0; i < level.Layers.Count; i++)
            {
                OgmoLayerData layerData = level.Layers[i];

                OgmoLayerTemplate template = FindLayerTemplate(project, layerData.Name);
                if (template == null)
                {
                    // Skip layers without templates
                    continue;
                }

                try
                {
                TilemapLayer layer = OgmoLayerConverter.Convert(
                    layerData,
                    template,
                    project,
                    tilemap.Tilesets,
                    graphicsDevice,
                    baseDirectory);

                    if (layer != null)
                    {
                        tilemap.Layers.Add(layer);
                    }
                }
                catch (Exception ex)
                {
                    throw new TilemapParseException(
                        $"Failed to convert Ogmo layer '{layerData.Name}': {ex.Message}",
                        ex);
                }
            }
        }

        tilemap.Properties.SetString("Ogmo_Version", level.OgmoVersion ?? string.Empty);
        tilemap.Properties.SetInt("Ogmo_PixelWidth", (int)level.Width);
        tilemap.Properties.SetInt("Ogmo_PixelHeight", (int)level.Height);
        tilemap.Properties.SetInt("Ogmo_OffsetX", (int)level.OffsetX);
        tilemap.Properties.SetInt("Ogmo_OffsetY", (int)level.OffsetY);

        if (level.Values != null && level.Values.Count > 0)
        {
            foreach (KeyValuePair<string, object> kvp in level.Values)
            {
                ConvertCustomValue(tilemap.Properties, $"Level_{kvp.Key}", kvp.Value);
            }
        }

        return tilemap;
    }

    private static OgmoLayerTemplate FindLayerTemplate(OgmoProject project, string layerName)
    {
        if (project.Layers == null || string.IsNullOrEmpty(layerName))
            return null;

        foreach (OgmoLayerTemplate template in project.Layers)
        {
            if (template.Name == layerName)
                return template;
        }

        return null;
    }

    private static void ConvertCustomValue(TilemapProperties properties, string key, object value)
    {
        if (value == null)
        {
            properties.SetString(key, string.Empty);
            return;
        }

        if (value is string str)
        {
            properties.SetString(key, str);
        }
        else if (value is bool boolValue)
        {
            properties.SetBool(key, boolValue);
        }
        else if (value is int intValue)
        {
            properties.SetInt(key, intValue);
        }
        else if (value is long longValue)
        {
            properties.SetInt(key, (int)longValue);
        }
        else if (value is float floatValue)
        {
            properties.SetFloat(key, floatValue);
        }
        else if (value is double doubleValue)
        {
            properties.SetFloat(key, (float)doubleValue);
        }
        else
        {
            // Fallback: convert to string
            properties.SetString(key, value.ToString() ?? string.Empty);
        }
    }
}
