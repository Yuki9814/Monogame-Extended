using BenchmarkDotNet.Attributes;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Tilemaps;

namespace MonoGame.Extended.Benchmarks.Tilemaps;

/// <summary>
/// Benchmarks for the tilemap data model and rendering pipeline CPU work.
/// </summary>
/// <remarks>
/// <para>
/// These benchmarks measure the CPU cost of tile data iteration and vertex array
/// accumulation, which is the dominant work in the tilemap renderer's buffer-build path.
/// All benchmarks are GPU-free so they run in BenchmarkDotNet's forked process.
/// </para>
/// <para>
/// The key comparison is BuildVertexData_Separate vs BuildVertexData_Merged:
/// - Separate allocates one List per layer (N allocations)
/// - Merged pre-sizes one List for all tiles (1 allocation)
/// Both iterate the same total number of tiles, so any difference is allocation overhead.
/// </para>
/// <para>
/// Scenarios (LayerCount x MapSize combinations):
/// - SmallMap: 5 layers, 32x32
/// - MixedLayers: 10 layers, 128x128
/// - ManySmallLayers (Vic's scenario): 30 layers, 128x128
/// - FewLargeLayers: 3 layers, 256x256
/// </para>
/// <para>
/// Run with:
///   dotnet run -c Release --project benchmarks/MonoGame.Extended.Benchmarks.Tilemaps
/// </para>
/// <para>
/// Expected result: BuildVertexData_Merged has lower allocations than BuildVertexData_Separate
/// for all scenarios with multiple layers, validating RenderMode.Merged as the default.
/// The CPU iteration cost is the same in both modes; the advantage of Merged at runtime
/// is fewer GPU draw calls (1 vs N), which cannot be measured without a running game loop.
/// </para>
/// </remarks>
[MemoryDiagnoser]
public class TilemapLoadBenchmarks
{
    private Tilemap _tilemap = null!;

    [Params(3, 10, 30)]
    public int LayerCount { get; set; }

    [Params(32, 128, 256)]
    public int MapSize { get; set; }

    [GlobalSetup]
    public void GlobalSetup()
    {
        _tilemap = CreateTilemap(MapSize, MapSize, LayerCount);
    }

    /// <summary>
    /// Baseline: raw tile iteration cost over all layers with no accumulation.
    /// Establishes the floor cost that any buffer-build path must pay.
    /// </summary>
    [Benchmark(Baseline = true)]
    public int TileIteration_AllLayers()
    {
        int total = 0;
        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (layer is not TilemapTileLayer tileLayer)
                continue;

            foreach (TilemapTileEntry entry in tileLayer.GetTiles())
                total += entry.Tile.GlobalId;
        }
        return total;
    }

    /// <summary>
    /// Separate mode: one position list allocated per layer.
    /// This is the allocation pattern for RenderMode.Separate (N lists, N GPU buffers).
    /// </summary>
    [Benchmark]
    public int BuildVertexData_Separate()
    {
        int total = 0;
        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (layer is not TilemapTileLayer tileLayer)
                continue;

            var positions = new List<Vector2>(tileLayer.Width * tileLayer.Height);
            foreach (TilemapTileEntry entry in tileLayer.GetTiles())
            {
                Point worldPos = _tilemap.TileToWorldPosition(entry.X, entry.Y);
                positions.Add(new Vector2(worldPos.X, worldPos.Y));
            }
            total += positions.Count;
        }
        return total;
    }

    /// <summary>
    /// Merged mode: one position list pre-sized for all layers combined.
    /// This is the allocation pattern for RenderMode.Merged (1 list, 1 GPU buffer).
    /// </summary>
    [Benchmark]
    public int BuildVertexData_Merged()
    {
        int totalTiles = 0;
        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (layer is TilemapTileLayer tileLayer)
                totalTiles += tileLayer.Width * tileLayer.Height;
        }

        var positions = new List<Vector2>(totalTiles);
        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (layer is not TilemapTileLayer tileLayer)
                continue;

            foreach (TilemapTileEntry entry in tileLayer.GetTiles())
            {
                Point worldPos = _tilemap.TileToWorldPosition(entry.X, entry.Y);
                positions.Add(new Vector2(worldPos.X, worldPos.Y));
            }
        }
        return positions.Count;
    }

    /// <summary>
    /// Tilemap creation cost: allocating and populating the tile arrays for N layers.
    /// Represents the one-time setup cost before any rendering.
    /// </summary>
    [Benchmark]
    public int CreateTilemap_Cost()
    {
        Tilemap tilemap = CreateTilemap(MapSize, MapSize, LayerCount);
        return tilemap.Layers.Count;
    }

    private Tilemap CreateTilemap(int width, int height, int layerCount)
    {
        Tilemap tilemap = new Tilemap(
            name: "BenchmarkMap",
            width: width,
            height: height,
            tileWidth: 16,
            tileHeight: 16,
            orientation: TilemapOrientation.Orthogonal);

        for (int i = 0; i < layerCount; i++)
        {
            TilemapTileLayer layer = new TilemapTileLayer(
                name: $"Layer{i}",
                width: width,
                height: height,
                tileWidth: 16,
                tileHeight: 16);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    layer.SetTile(x, y, new TilemapTile(globalId: 1));
                }
            }

            tilemap.Layers.Add(layer);
        }

        return tilemap;
    }
}
