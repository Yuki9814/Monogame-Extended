using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace MonoGame.Extended.Tilemaps.Ogmo.Converters;

/// <summary>
/// Converts Ogmo tile layers to <see cref="TilemapTileLayer"/>.
/// </summary>
internal static class OgmoTileLayerConverter
{
    /// <summary>
    /// Converts an Ogmo tile layer to a <see cref="TilemapTileLayer"/>.
    /// </summary>
    /// <param name="layerData">The Ogmo tile layer data.</param>
    /// <param name="template">The layer template from the project.</param>
    /// <param name="project">The Ogmo project.</param>
    /// <param name="tilesets">The tileset collection for looking up FirstGlobalId.</param>
    /// <returns>A <see cref="TilemapTileLayer"/> instance.</returns>
    public static TilemapTileLayer Convert(
        OgmoTileLayerData layerData,
        OgmoLayerTemplate template,
        OgmoProject project,
        TilemapTilesetCollection tilesets)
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
        layer.ParallaxFactor = new Vector2(1, 1);  // Ogmo doesn't have parallax
        layer.TintColor = null;  // Ogmo doesn't have tint color
        layer.Opacity = 1.0f;  // Ogmo doesn't have layer opacity
        layer.IsVisible = true;  // Ogmo doesn't have visibility toggle

        TilemapTileset tileset = FindTileset(layerData.Tileset, tilesets);
        if (tileset == null)
        {
            // No tileset found, return empty layer
            return layer;
        }

        if (layerData.ExportMode == 0)  // IDs mode
        {
            if (layerData.ArrayMode == 0)  // 1D array
            {
                ParseTileData1D(layer, layerData.Data, tileset.FirstGlobalId);
            }
            else  // 2D array
            {
                ParseTileData2D(layer, layerData.Data2D, tileset.FirstGlobalId);
            }
        }
        else  // Coordinates mode
        {
            if (layerData.ArrayMode == 0)  // 1D array
            {
                ParseTileCoords1D(layer, layerData.DataCoords, tileset);
            }
            else  // 2D array
            {
                ParseTileCoords2D(layer, layerData.DataCoords2D, tileset);
            }
        }

        return layer;
    }

    private static TilemapTileset FindTileset(string tilesetName, TilemapTilesetCollection tilesets)
    {
        if (string.IsNullOrEmpty(tilesetName))
            return null;

        foreach (TilemapTileset tileset in tilesets)
        {
            if (tileset.Name == tilesetName)
                return tileset;
        }

        return null;
    }

    private static void ParseTileData1D(TilemapTileLayer layer, List<int> data, int firstGlobalId)
    {
        if (data == null || data.Count == 0)
            return;

        for (int i = 0; i < data.Count; i++)
        {
            int tileId = data[i];
            if (tileId == -1)  // Empty tile
                continue;

            int x = i % layer.Width;
            int y = i / layer.Width;

            int globalId = tileId + firstGlobalId;

            // Ogmo tiles don't support flip flags
            layer.SetTile(x, y, new TilemapTile(globalId, TilemapTileFlipFlags.None));
        }
    }

    private static void ParseTileData2D(TilemapTileLayer layer, List<List<int>> data2D, int firstGlobalId)
    {
        if (data2D == null || data2D.Count == 0)
            return;

        for (int y = 0; y < data2D.Count && y < layer.Height; y++)
        {
            List<int> row = data2D[y];
            if (row == null)
                continue;

            for (int x = 0; x < row.Count && x < layer.Width; x++)
            {
                int tileId = row[x];
                if (tileId == -1)  // Empty tile
                    continue;

                int globalId = tileId + firstGlobalId;

                // Ogmo tiles don't support flip flags
                layer.SetTile(x, y, new TilemapTile(globalId, TilemapTileFlipFlags.None));
            }
        }
    }

    private static void ParseTileCoords1D(TilemapTileLayer layer, List<List<int>> dataCoords, TilemapTileset tileset)
    {
        if (dataCoords == null || dataCoords.Count == 0)
            return;

        for (int i = 0; i < dataCoords.Count; i++)
        {
            List<int> coord = dataCoords[i];
            if (coord == null || coord.Count == 0)
                continue;

            if (coord.Count == 1 && coord[0] == -1)  // Empty tile marker
                continue;

            if (coord.Count < 2)
                continue;

            int tileX = coord[0];  // X coordinate in tileset
            int tileY = coord[1];  // Y coordinate in tileset

            int localId = tileY * tileset.Columns + tileX;

            int x = i % layer.Width;
            int y = i / layer.Width;

            int globalId = localId + tileset.FirstGlobalId;

            // Ogmo tiles don't support flip flags
            layer.SetTile(x, y, new TilemapTile(globalId, TilemapTileFlipFlags.None));
        }
    }

    private static void ParseTileCoords2D(TilemapTileLayer layer, List<List<List<int>>> dataCoords2D, TilemapTileset tileset)
    {
        if (dataCoords2D == null || dataCoords2D.Count == 0)
            return;

        for (int y = 0; y < dataCoords2D.Count && y < layer.Height; y++)
        {
            List<List<int>> row = dataCoords2D[y];
            if (row == null)
                continue;

            for (int x = 0; x < row.Count && x < layer.Width; x++)
            {
                List<int> coord = row[x];
                if (coord == null || coord.Count == 0)
                    continue;

                if (coord.Count == 1 && coord[0] == -1)  // Empty tile marker
                    continue;

                if (coord.Count < 2)
                    continue;

                int tileX = coord[0];  // X coordinate in tileset
                int tileY = coord[1];  // Y coordinate in tileset

                int localId = tileY * tileset.Columns + tileX;

                int globalId = localId + tileset.FirstGlobalId;

                // Ogmo tiles don't support flip flags
                layer.SetTile(x, y, new TilemapTile(globalId, TilemapTileFlipFlags.None));
            }
        }
    }
}
