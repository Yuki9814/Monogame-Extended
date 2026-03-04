using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace MonoGame.Extended.Tilemaps.Ogmo.Converters;

/// <summary>
/// Converts Ogmo grid layers to <see cref="TilemapTileLayer"/>.
/// </summary>
internal static class OgmoGridLayerConverter
{
    /// <summary>
    /// Converts an Ogmo grid layer to a <see cref="TilemapTileLayer"/>.
    /// </summary>
    /// <param name="layerData">The Ogmo grid layer data.</param>
    /// <param name="template">The layer template from the project.</param>
    /// <param name="project">The Ogmo project.</param>
    /// <returns>A <see cref="TilemapTileLayer"/> instance with grid data in properties.</returns>
    public static TilemapTileLayer Convert(
        OgmoGridLayerData layerData,
        OgmoLayerTemplate template,
        OgmoProject project)
    {
        if (layerData == null)
            throw new ArgumentNullException(nameof(layerData));
        if (template == null)
            throw new ArgumentNullException(nameof(template));

        TilemapTileLayer layer = new TilemapTileLayer(
            name: layerData.Name,
            width: layerData.GridCellsX,
            height: layerData.GridCellsY,
            tileWidth: layerData.GridCellWidth,
            tileHeight: layerData.GridCellHeight
        );

        layer.Offset = new Vector2(layerData.OffsetX, layerData.OffsetY);
        layer.ParallaxFactor = new Vector2(1, 1);
        layer.TintColor = null;
        layer.Opacity = 1.0f;
        layer.IsVisible = true;

        if (layerData.ArrayMode == 0 && layerData.Grid != null)
        {
            string gridJson = JsonSerializer.Serialize(layerData.Grid);
            layer.Properties.SetString("Ogmo_GridValues", gridJson);
        }
        else if (layerData.ArrayMode == 1 && layerData.Grid2D != null)
        {
            string gridJson = JsonSerializer.Serialize(layerData.Grid2D);
            layer.Properties.SetString("Ogmo_GridValues", gridJson);
        }

        layer.Properties.SetInt("Ogmo_GridArrayMode", layerData.ArrayMode);

        if (template.Legend != null && template.Legend.Count > 0)
        {
            string legendJson = JsonSerializer.Serialize(template.Legend);
            layer.Properties.SetString("Ogmo_GridLegend", legendJson);
        }

        return layer;
    }
}
