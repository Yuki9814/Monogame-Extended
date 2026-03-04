using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.LDtk.Converters;

/// <summary>
/// Converts LDtk layer instances to TilemapLayer.
/// </summary>
internal static class LDtkLayerConverter
{
    /// <summary>
    /// Converts an LDtk layer instance to one or more TilemapLayers.
    /// </summary>
    /// <param name="layerInstance">The LDtk layer instance.</param>
    /// <param name="tilesets">The tileset collection for resolving tile GIDs.</param>
    /// <param name="tileWidth">The width of tiles in pixels.</param>
    /// <param name="tileHeight">The height of tiles in pixels.</param>
    /// <returns>A list of converted TilemapLayers. May contain multiple layers if LDtk has multiple tiles per position.</returns>
    public static List<TilemapLayer> Convert(
        LDtkLayerInstance layerInstance,
        TilemapTilesetCollection tilesets,
        int tileWidth,
        int tileHeight)
    {
        if (layerInstance == null)
            throw new ArgumentNullException(nameof(layerInstance));

        List<TilemapLayer> layers = layerInstance.Type switch
        {
            "Tiles" => ConvertTileLayer(layerInstance, tilesets, tileWidth, tileHeight),
            "IntGrid" => ConvertIntGridLayer(layerInstance, tilesets, tileWidth, tileHeight),
            "Entities" => new List<TilemapLayer> { ConvertEntityLayer(layerInstance) },
            "AutoLayer" => ConvertAutoLayer(layerInstance, tilesets, tileWidth, tileHeight),
            _ => throw new TilemapParseException($"Unknown LDtk layer type: {layerInstance.Type}")
        };

        foreach (TilemapLayer layer in layers)
        {
            ApplyCommonProperties(layer, layerInstance);
        }

        return layers;
    }

    private static List<TilemapLayer> ConvertTileLayer(
        LDtkLayerInstance layerInstance,
        TilemapTilesetCollection tilesets,
        int tileWidth,
        int tileHeight)
    {
        int gridWidth = layerInstance.CWid;
        int gridHeight = layerInstance.CHei;
        string layerName = layerInstance.Identifier ?? "Untitled";

        // LDtk allows multiple manually placed tiles at a single grid cell.
        // The array is in display order: index 0 is the bottommost tile, last index is the topmost.
        Dictionary<Point, List<LDtkTileInstance>> tilesByPosition =
            new Dictionary<Point, List<LDtkTileInstance>>();

        if (layerInstance.GridTiles != null)
        {
            foreach (LDtkTileInstance tile in layerInstance.GridTiles)
            {
                int tileX = tile.Px[0] / layerInstance.GridSize;
                int tileY = tile.Px[1] / layerInstance.GridSize;

                if (!tilesByPosition.ContainsKey(new Point(tileX, tileY)))
                    tilesByPosition[new Point(tileX, tileY)] = new List<LDtkTileInstance>();

                tilesByPosition[new Point(tileX, tileY)].Add(tile);
            }
        }

        int maxDepth = tilesByPosition.Count > 0 ? tilesByPosition.Values.Max(list => list.Count) : 0;

        List<TilemapLayer> layers = new List<TilemapLayer>();

        for (int depth = 0; depth < maxDepth; depth++)
        {
            string name = maxDepth == 1
                ? layerName
                : $"{layerName}_Sub{depth}";

            TilemapTileLayer layer = new TilemapTileLayer(name, gridWidth, gridHeight, tileWidth, tileHeight);

            foreach (KeyValuePair<Point, List<LDtkTileInstance>> kvp in tilesByPosition)
            {
                if (depth < kvp.Value.Count)
                {
                    LDtkTileInstance tile = kvp.Value[depth];
                    int globalId = ConvertToGlobalId(tile.T, tilesets, layerInstance.TilesetDefUid);
                    TilemapTileFlipFlags flags = ConvertFlipFlags(tile.F);
                    layer.SetTile(kvp.Key.X, kvp.Key.Y, new TilemapTile(globalId, flags));
                }
            }

            layers.Add(layer);
        }

        // AutoLayerTiles on a Tiles layer are auto-generated tiles that sit on top of the gridTiles.
        // Apply the same multi-depth approach for consistency.
        if (layerInstance.AutoLayerTiles != null && layerInstance.AutoLayerTiles.Count > 0)
        {
            Dictionary<Point, List<LDtkTileInstance>> autoTilesByPosition =
                new Dictionary<Point, List<LDtkTileInstance>>();

            foreach (LDtkTileInstance tile in layerInstance.AutoLayerTiles)
            {
                int tileX = tile.Px[0] / layerInstance.GridSize;
                int tileY = tile.Px[1] / layerInstance.GridSize;

                if (!autoTilesByPosition.ContainsKey(new Point(tileX, tileY)))
                    autoTilesByPosition[new Point(tileX, tileY)] = new List<LDtkTileInstance>();

                autoTilesByPosition[new Point(tileX, tileY)].Add(tile);
            }

            int autoMaxDepth = autoTilesByPosition.Values.Max(list => list.Count);

            for (int depth = 0; depth < autoMaxDepth; depth++)
            {
                string name = autoMaxDepth == 1
                    ? $"{layerName}_Auto"
                    : $"{layerName}_Auto{depth}";

                TilemapTileLayer autoLayer = new TilemapTileLayer(name, gridWidth, gridHeight, tileWidth, tileHeight);

                foreach (KeyValuePair<Point, List<LDtkTileInstance>> kvp in autoTilesByPosition)
                {
                    if (depth < kvp.Value.Count)
                    {
                        LDtkTileInstance tile = kvp.Value[depth];
                        int globalId = ConvertToGlobalId(tile.T, tilesets, layerInstance.TilesetDefUid);
                        TilemapTileFlipFlags flags = ConvertFlipFlags(tile.F);
                        autoLayer.SetTile(kvp.Key.X, kvp.Key.Y, new TilemapTile(globalId, flags));
                    }
                }

                layers.Add(autoLayer);
            }
        }

        // If no tiles at all, return a single empty layer to preserve the layer entry.
        if (layers.Count == 0)
        {
            layers.Add(new TilemapTileLayer(layerName, gridWidth, gridHeight, tileWidth, tileHeight));
        }

        return layers;
    }

    private static List<TilemapLayer> ConvertIntGridLayer(
        LDtkLayerInstance layerInstance,
        TilemapTilesetCollection tilesets,
        int tileWidth,
        int tileHeight)
    {
        int gridWidth = layerInstance.CWid;
        int gridHeight = layerInstance.CHei;
        string name = layerInstance.Identifier ?? "Untitled";

        List<TilemapLayer> result = new List<TilemapLayer>();

        // IntGrid values are always a data concern, regardless of whether the layer
        // also has a visual auto-tileset. The auto-tiles are pre-baked by LDtk at
        // export time and do not depend on the IntGrid values at parse time.
        TilemapDataLayer dataLayer = new TilemapDataLayer(name, gridWidth, gridHeight, tileWidth, tileHeight);

        if (layerInstance.IntGridCsv != null && layerInstance.IntGridCsv.Count > 0)
        {
            string csvData = string.Join(",", layerInstance.IntGridCsv);
            dataLayer.Properties["LDtk_IntGridCsv"] = TilemapPropertyValue.CreateString(csvData);
        }

        result.Add(dataLayer);

        // If the IntGrid layer also has an auto-tileset, the pre-baked visual tiles
        // are a separate visual concern. Produce a TilemapTileLayer for the renderer.
        if (layerInstance.AutoLayerTiles != null && layerInstance.AutoLayerTiles.Count > 0)
        {
            TilemapTileLayer tileLayer = new TilemapTileLayer(name, gridWidth, gridHeight, tileWidth, tileHeight);

            foreach (LDtkTileInstance tile in layerInstance.AutoLayerTiles)
            {
                int tileX = tile.Px[0] / layerInstance.GridSize;
                int tileY = tile.Px[1] / layerInstance.GridSize;
                int globalId = ConvertToGlobalId(tile.T, tilesets, layerInstance.TilesetDefUid);
                tileLayer.SetTile(tileX, tileY, new TilemapTile(globalId, ConvertFlipFlags(tile.F)));
            }

            result.Add(tileLayer);
        }

        return result;
    }

    private static TilemapObjectLayer ConvertEntityLayer(LDtkLayerInstance layerInstance)
    {
        TilemapObjectLayer layer = new TilemapObjectLayer(
            name: layerInstance.Identifier ?? "Untitled"
        );

        if (layerInstance.EntityInstances != null)
        {
            foreach (LDtkEntityInstance entity in layerInstance.EntityInstances)
            {
                // LDtk entities are always rectangles
                // LDtk uses string IIDs, we need to hash to int for compatibility
                int objectId = entity.Iid != null ? entity.Iid.GetHashCode() : Guid.NewGuid().GetHashCode();

                TilemapRectangleObject obj = new TilemapRectangleObject(
                    id: objectId,
                    position: new Vector2(entity.Px[0], entity.Px[1]),
                    size: new Vector2(entity.Width, entity.Height)
                )
                {
                    Name = entity.Identifier ?? "Entity",
                    Class = entity.Tags != null ? string.Join(",", entity.Tags) : string.Empty,
                    Rotation = 0,
                    IsVisible = true
                };

                if (entity.FieldInstances != null)
                {
                    LDtkFieldConverter.Convert(entity.FieldInstances.ToArray(), obj.Properties);
                }

                obj.Properties["LDtk_DefUid"] = TilemapPropertyValue.CreateInt(entity.DefUid);
                obj.Properties["LDtk_Iid"] = TilemapPropertyValue.CreateString(entity.Iid ?? string.Empty);

                layer.AddObject(obj);
            }
        }

        return layer;
    }

    private static List<TilemapLayer> ConvertAutoLayer(
        LDtkLayerInstance layerInstance,
        TilemapTilesetCollection tilesets,
        int tileWidth,
        int tileHeight)
    {
        int gridWidth = layerInstance.CWid;
        int gridHeight = layerInstance.CHei;

        Dictionary<Point, List<LDtkTileInstance>> tilesByPosition =
            new Dictionary<Point, List<LDtkTileInstance>>();

        if (layerInstance.AutoLayerTiles != null)
        {
            foreach (LDtkTileInstance tile in layerInstance.AutoLayerTiles)
            {
                // Note: LDtk pre-filters tiles and only includes those that should be visible.
                // The array is already sorted in display order (back-to-front).
                // If multiple tiles exist at the same position, LDtk has already determined
                // they should ALL be rendered (tiles behind opaque ones are discarded by LDtk).
                int tileX = tile.Px[0] / layerInstance.GridSize;
                int tileY = tile.Px[1] / layerInstance.GridSize;

                if (!tilesByPosition.ContainsKey(new Point(tileX, tileY)))
                    tilesByPosition[new Point(tileX, tileY)] = new List<LDtkTileInstance>();

                tilesByPosition[new Point(tileX, tileY)].Add(tile);
            }
        }

        int maxDepth = tilesByPosition.Count > 0 ? tilesByPosition.Values.Max(list => list.Count) : 1;

        List<TilemapLayer> layers = new List<TilemapLayer>();

        for (int depth = 0; depth < maxDepth; depth++)
        {
            string layerName = maxDepth == 1
                ? layerInstance.Identifier ?? "Untitled"
                : $"{layerInstance.Identifier ?? "Untitled"}_Sub{depth}";

            TilemapTileLayer layer = new TilemapTileLayer(
                name: layerName,
                width: gridWidth,
                height: gridHeight,
                tileWidth: tileWidth,
                tileHeight: tileHeight
            );

            foreach (KeyValuePair<Point, List<LDtkTileInstance>> kvp in tilesByPosition)
            {
                if (depth < kvp.Value.Count)
                {
                    LDtkTileInstance tile = kvp.Value[depth];

                    int localId = tile.T;
                    int globalId = ConvertToGlobalId(localId, tilesets, layerInstance.TilesetDefUid);

                    TilemapTileFlipFlags flags = ConvertFlipFlags(tile.F);

                    layer.SetTile(kvp.Key.X, kvp.Key.Y, new TilemapTile(globalId, flags));
                }
            }

            layers.Add(layer);
        }

        // If no tiles, return single empty layer
        if (layers.Count == 0)
        {
            layers.Add(new TilemapTileLayer(
                name: layerInstance.Identifier ?? "Untitled",
                width: gridWidth,
                height: gridHeight,
                tileWidth: tileWidth,
                tileHeight: tileHeight
            ));
        }

        return layers;
    }

    private static void ApplyCommonProperties(TilemapLayer layer, LDtkLayerInstance layerInstance)
    {
        // Parallax factor (LDtk supports this since version 1.0.0)
        // LDtk uses 0 as normal speed (no parallax), with negative values for slower (background)
        // and positive values for faster (foreground). The range is typically -1 to +1.
        //
        // Tiled uses 1 as normal speed, with values <1 for slower (background) and >1 for faster (foreground).
        //
        // Conversion formula: Tiled = 1 + LDtk
        // Examples:
        //   LDtk: -1 → Tiled: 0 (stationary background)
        //   LDtk:  0 → Tiled: 1 (normal speed, no parallax)
        //   LDtk: +1 → Tiled: 2 (double speed foreground)
        float parallaxX = 1.0f + layerInstance.ParallaxFactorX;
        float parallaxY = 1.0f + layerInstance.ParallaxFactorY;
        layer.ParallaxFactor = new Vector2(parallaxX, parallaxY);

        // LDtk layers don't have tint color - use null
        layer.TintColor = null;

        layer.Opacity = layerInstance.Opacity;

        layer.IsVisible = layerInstance.Visible;

        layer.Offset = new Vector2(layerInstance.PxOffsetX, layerInstance.PxOffsetY);

        layer.Properties["LDtk_Uid"] = TilemapPropertyValue.CreateInt(layerInstance.LayerDefUid);
        layer.Properties["LDtk_Type"] = TilemapPropertyValue.CreateString(layerInstance.Type);
        layer.Properties["LDtk_GridSize"] = TilemapPropertyValue.CreateInt(layerInstance.GridSize);
    }

    private static int ConvertToGlobalId(int localId, TilemapTilesetCollection tilesets, int? tilesetDefUid = null)
    {
        if (tilesets.Count == 0)
            return localId;

        TilemapTileset tileset = null;
        if (tilesetDefUid.HasValue)
        {
            foreach (TilemapTileset ts in tilesets)
            {
                if (ts.Properties.TryGetValue("LDtk_Uid", out TilemapPropertyValue uidValue) &&
                    uidValue.AsInt() == tilesetDefUid.Value)
                {
                    tileset = ts;
                    break;
                }
            }
        }

        if (tileset == null)
            tileset = tilesets[0];

        return tileset.FirstGlobalId + localId;
    }

    private static TilemapTileFlipFlags ConvertFlipFlags(int ldtkFlags)
    {
        TilemapTileFlipFlags flags = TilemapTileFlipFlags.None;

        if ((ldtkFlags & 1) != 0)
            flags |= TilemapTileFlipFlags.FlipHorizontally;

        if ((ldtkFlags & 2) != 0)
            flags |= TilemapTileFlipFlags.FlipVertically;

        // LDtk doesn't support diagonal flip

        return flags;
    }
}
