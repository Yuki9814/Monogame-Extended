using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace MonoGame.Extended.Tilemaps.Ogmo.Converters;

/// <summary>
/// Converts Ogmo entity and decal layers to <see cref="TilemapObjectLayer"/>.
/// </summary>
internal static class OgmoEntityConverter
{
    /// <summary>
    /// Converts an Ogmo entity layer to a <see cref="TilemapObjectLayer"/>.
    /// </summary>
    /// <param name="layerData">The Ogmo entity layer data.</param>
    /// <param name="template">The layer template from the project.</param>
    /// <param name="project">The Ogmo project.</param>
    /// <returns>A <see cref="TilemapObjectLayer"/> instance.</returns>
    public static TilemapObjectLayer ConvertEntityLayer(
        OgmoEntityLayerData layerData,
        OgmoLayerTemplate template,
        OgmoProject project)
    {
        if (layerData == null)
            throw new ArgumentNullException(nameof(layerData));
        if (template == null)
            throw new ArgumentNullException(nameof(template));

        TilemapObjectLayer layer = new TilemapObjectLayer(name: layerData.Name);

        layer.Offset = new Vector2(layerData.OffsetX, layerData.OffsetY);
        layer.ParallaxFactor = new Vector2(1, 1);
        layer.TintColor = null;
        layer.Opacity = 1.0f;
        layer.IsVisible = true;

        if (layerData.Entities != null)
        {
            foreach (OgmoEntity entity in layerData.Entities)
            {
                TilemapObject obj = ConvertEntity(entity, project);
                if (obj != null)
                {
                    layer.AddObject(obj);
                }
            }
        }

        return layer;
    }

    /// <summary>
    /// Converts an Ogmo decal layer to a <see cref="TilemapObjectLayer"/>.
    /// </summary>
    /// <param name="layerData">The Ogmo decal layer data.</param>
    /// <param name="template">The layer template from the project.</param>
    /// <param name="project">The Ogmo project.</param>
    /// <param name="baseDirectory">The base directory for resolving relative paths.</param>
    /// <returns>A <see cref="TilemapObjectLayer"/> instance.</returns>
    public static TilemapObjectLayer ConvertDecalLayer(
        OgmoDecalLayerData layerData,
        OgmoLayerTemplate template,
        OgmoProject project,
        string baseDirectory)
    {
        if (layerData == null)
            throw new ArgumentNullException(nameof(layerData));
        if (template == null)
            throw new ArgumentNullException(nameof(template));

        TilemapObjectLayer layer = new TilemapObjectLayer(name: layerData.Name);

        layer.Offset = new Vector2(layerData.OffsetX, layerData.OffsetY);
        layer.ParallaxFactor = new Vector2(1, 1);
        layer.TintColor = null;
        layer.Opacity = 1.0f;
        layer.IsVisible = true;

        if (layerData.Decals != null)
        {
            int decalId = 0;
            foreach (OgmoDecal decal in layerData.Decals)
            {
                TilemapObject obj = ConvertDecal(decal, decalId++, layerData.Folder, baseDirectory);
                if (obj != null)
                {
                    layer.AddObject(obj);
                }
            }
        }

        return layer;
    }

    private static TilemapObject ConvertEntity(OgmoEntity entity, OgmoProject project)
    {
        // Ogmo entities are always rectangles
        TilemapRectangleObject obj = new TilemapRectangleObject(
            id: entity.Id,
            position: new Vector2(entity.X, entity.Y),
            size: new Vector2(entity.Width, entity.Height)
        );

        obj.Name = entity.Name ?? string.Empty;
        obj.Class = string.Empty;  // Ogmo doesn't have object types/classes
        obj.IsVisible = true;

        if (project.AnglesRadians)
        {
            // Already in radians, MonoGame uses radians
            obj.Rotation = entity.Rotation;
        }
        else
        {
            obj.Rotation = MathHelper.ToRadians(entity.Rotation);
        }

        // Store flip flags in properties (entities DO support flipping in Ogmo)
        if (entity.FlippedX)
        {
            obj.Properties.SetBool("Ogmo_FlippedX", true);
        }

        if (entity.FlippedY)
        {
            obj.Properties.SetBool("Ogmo_FlippedY", true);
        }

        obj.Properties.SetFloat("Ogmo_OriginX", entity.OriginX);
        obj.Properties.SetFloat("Ogmo_OriginY", entity.OriginY);

        if (!string.IsNullOrEmpty(entity.ExportID))
        {
            obj.Properties.SetString("Ogmo_ExportID", entity.ExportID);
        }

        if (entity.Nodes != null && entity.Nodes.Count > 0)
        {
            string nodesJson = JsonSerializer.Serialize(entity.Nodes);
            obj.Properties.SetString("Ogmo_Nodes", nodesJson);
        }

        if (entity.Values != null)
        {
            foreach (KeyValuePair<string, object> kvp in entity.Values)
            {
                ConvertCustomValue(obj.Properties, kvp.Key, kvp.Value);
            }
        }

        return obj;
    }

    private static TilemapObject ConvertDecal(OgmoDecal decal, int id, string folder, string baseDirectory)
    {
        if (!string.IsNullOrEmpty(decal.Texture))
        {
            string texturePath = System.IO.Path.Combine(baseDirectory, folder ?? string.Empty, decal.Texture);

            if (!System.IO.File.Exists(texturePath))
            {
                throw new System.IO.FileNotFoundException(
                    $"Decal texture file not found: {texturePath}",
                    texturePath);
            }
        }

        // Note: We don't know the actual size, so we use a placeholder size
        // The texture path is stored in properties for the game to load and get actual size
        TilemapRectangleObject obj = new TilemapRectangleObject(
            id: id,
            position: new Vector2(decal.X, decal.Y),
            size: new Vector2(16, 16)  // Placeholder size
        );

        obj.Name = decal.Texture ?? string.Empty;
        obj.Class = "Decal";  // Mark as decal type
        obj.IsVisible = true;

        obj.Properties.SetString("Ogmo_Texture", decal.Texture ?? string.Empty);
        obj.Properties.SetString("Ogmo_Folder", folder ?? string.Empty);

        obj.Properties.SetFloat("Ogmo_ScaleX", decal.ScaleX);
        obj.Properties.SetFloat("Ogmo_ScaleY", decal.ScaleY);

        // Store rotation (already in project's angle units)
        obj.Rotation = decal.Rotation;

        if (decal.Values != null)
        {
            foreach (KeyValuePair<string, object> kvp in decal.Values)
            {
                ConvertCustomValue(obj.Properties, kvp.Key, kvp.Value);
            }
        }

        return obj;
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
        else if (value is JsonElement jsonElement)
        {
            switch (jsonElement.ValueKind)
            {
                case JsonValueKind.String:
                    properties.SetString(key, jsonElement.GetString() ?? string.Empty);
                    break;
                case JsonValueKind.Number:
                    if (jsonElement.TryGetInt32(out int intVal))
                        properties.SetInt(key, intVal);
                    else
                        properties.SetFloat(key, jsonElement.GetSingle());
                    break;
                case JsonValueKind.True:
                    properties.SetBool(key, true);
                    break;
                case JsonValueKind.False:
                    properties.SetBool(key, false);
                    break;
                default:
                    properties.SetString(key, jsonElement.ToString());
                    break;
            }
        }
        else
        {
            // Fallback: convert to string
            properties.SetString(key, value.ToString() ?? string.Empty);
        }
    }
}
