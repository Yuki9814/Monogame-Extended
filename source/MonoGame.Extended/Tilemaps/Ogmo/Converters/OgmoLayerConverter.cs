using System;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.Ogmo.Converters;

/// <summary>
/// Routes Ogmo layer data to the appropriate converter based on layer type.
/// </summary>
internal static class OgmoLayerConverter
{
    /// <summary>
    /// Converts an Ogmo layer to a <see cref="TilemapLayer"/>.
    /// </summary>
    /// <param name="layerData">The Ogmo layer data.</param>
    /// <param name="template">The layer template from the project.</param>
    /// <param name="project">The Ogmo project.</param>
    /// <param name="tilesets">The tileset collection.</param>
    /// <param name="graphicsDevice">The graphics device.</param>
    /// <param name="baseDirectory">The base directory for resolving relative paths.</param>
    /// <returns>A <see cref="TilemapLayer"/> instance, or null if the layer type is not supported.</returns>
    public static TilemapLayer Convert(
        OgmoLayerData layerData,
        OgmoLayerTemplate template,
        OgmoProject project,
        TilemapTilesetCollection tilesets,
        GraphicsDevice graphicsDevice,
        string baseDirectory)
    {
        if (layerData == null)
            throw new ArgumentNullException(nameof(layerData));
        if (template == null)
            throw new ArgumentNullException(nameof(template));

        if (layerData is OgmoTileLayerData tileLayerData)
        {
            return OgmoTileLayerConverter.Convert(tileLayerData, template, project, tilesets);
        }
        else if (layerData is OgmoGridLayerData gridLayerData)
        {
            return OgmoGridLayerConverter.Convert(gridLayerData, template, project);
        }
        else if (layerData is OgmoEntityLayerData entityLayerData)
        {
            return OgmoEntityConverter.ConvertEntityLayer(entityLayerData, template, project);
        }
        else if (layerData is OgmoDecalLayerData decalLayerData)
        {
            return OgmoEntityConverter.ConvertDecalLayer(decalLayerData, template, project, baseDirectory);
        }
        else
        {
            throw new TilemapParseException(
                $"Unsupported Ogmo layer type: {layerData.GetType().Name}");
        }
    }
}
