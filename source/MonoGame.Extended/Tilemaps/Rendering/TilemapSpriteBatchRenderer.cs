using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MonoGame.Extended.Tilemaps.Rendering;

/// <summary>
/// Tilemap renderer using SpriteBatch for simple integration with existing SpriteBatch-based code.
/// </summary>
/// <remarks>
/// <para>
/// This renderer draws tiles by issuing one SpriteBatch.Draw call per visible tile. Frustum
/// culling is applied per layer so only tiles within the camera's view are submitted, keeping
/// the per-frame draw call count proportional to the number of visible tiles rather than the
/// total tile count.
/// </para>
/// <para>
/// Consecutive visible tile layers that share the same parallax factor are batched into a single
/// SpriteBatch.Begin/End pair to minimize state-change overhead. Layers with different parallax
/// factors each require a separate Begin/End pair.
/// </para>
/// <para>
/// For best performance with large maps or many layers, use <see cref="TilemapRenderer"/>,
/// which merges layers into shared vertex buffers for a fixed draw call count regardless of
/// tile count.
/// </para>
/// <para>
/// All eight Tiled flip combinations are supported. The diagonal flip flag is implemented using
/// SpriteBatch rotation; tiles with diagonal flip are rendered with a 90-degree rotation around
/// the tile center.
/// </para>
/// </remarks>
public sealed class TilemapSpriteBatchRenderer
{
    private Tilemap _tilemap;

    /// <summary>
    /// Gets or sets the blend state used when drawing tiles.
    /// </summary>
    /// <remarks>
    /// The default is <see cref="BlendState.NonPremultiplied"/>, which is correct for tileset
    /// textures loaded directly from file where the PNG pixel data has not been premultiplied.
    /// Set this to <see cref="BlendState.AlphaBlend"/> if your textures are loaded through
    /// the MonoGame content pipeline, which premultiplies alpha by default.
    /// </remarks>
    public BlendState BlendState { get; set; } = BlendState.NonPremultiplied;

    /// <summary>
    /// Gets or sets the sampler state used when drawing tiles.
    /// </summary>
    public SamplerState SamplerState { get; set; } = SamplerState.PointClamp;

    /// <summary>
    /// Gets or sets the sprite sort mode used for each SpriteBatch.Begin call.
    /// </summary>
    /// <remarks>
    /// The default is <see cref="SpriteSortMode.Deferred"/>, which preserves draw order within
    /// a layer. <see cref="SpriteSortMode.Texture"/> can reduce GPU state changes for layers
    /// that reference tiles from multiple tilesets, at the cost of rendering order guarantees.
    /// </remarks>
    public SpriteSortMode SpriteSortMode { get; set; } = SpriteSortMode.Deferred;

    /// <summary>
    /// Gets or sets the custom shader effect applied when drawing tiles, or null to use the default.
    /// </summary>
    public Effect Effect { get; set; }

    /// <summary>
    /// Loads a tilemap for rendering.
    /// </summary>
    /// <param name="tilemap">The tilemap to load.</param>
    /// <exception cref="ArgumentNullException">Thrown if tilemap is null.</exception>
    public void LoadTilemap(Tilemap tilemap)
    {
        _tilemap = tilemap ?? throw new ArgumentNullException(nameof(tilemap));
    }

    /// <summary>
    /// Unloads the current tilemap.
    /// </summary>
    public void UnloadTilemap()
    {
        _tilemap = null;
    }

    /// <summary>
    /// Draws all visible tile layers.
    /// </summary>
    /// <param name="spriteBatch">The sprite batch to draw with.</param>
    /// <param name="camera">The camera providing the view transform and visible bounds.</param>
    /// <exception cref="ArgumentNullException">Thrown if spriteBatch or camera is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if no tilemap is loaded.</exception>
    public void Draw(SpriteBatch spriteBatch, OrthographicCamera camera)
    {
        if (spriteBatch == null)
            throw new ArgumentNullException(nameof(spriteBatch));
        if (camera == null)
            throw new ArgumentNullException(nameof(camera));

        ThrowIfNoTilemap();

        bool inBatch = false;
        Vector2 currentParallax = default;

        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (!layer.IsVisible || layer is not TilemapTileLayer tileLayer)
            {
                if (inBatch)
                {
                    spriteBatch.End();
                    inBatch = false;
                }

                continue;
            }

            Vector2 parallax = tileLayer.ParallaxFactor;

            if (!inBatch || currentParallax != parallax)
            {
                if (inBatch)
                    spriteBatch.End();

                currentParallax = parallax;
                BeginLayerBatch(spriteBatch, camera, parallax);
                inBatch = true;
            }

            DrawTileLayerCore(spriteBatch, camera, tileLayer);
        }

        if (inBatch)
            spriteBatch.End();
    }

    /// <summary>
    /// Draws a single tile layer by name.
    /// </summary>
    /// <param name="spriteBatch">The sprite batch to draw with.</param>
    /// <param name="camera">The camera providing the view transform and visible bounds.</param>
    /// <param name="layerName">The name of the layer to draw.</param>
    /// <exception cref="ArgumentNullException">Thrown if spriteBatch, camera, or layerName is null.</exception>
    /// <exception cref="KeyNotFoundException">Thrown if the layer name is not found.</exception>
    /// <exception cref="InvalidOperationException">Thrown if no tilemap is loaded.</exception>
    public void DrawLayer(SpriteBatch spriteBatch, OrthographicCamera camera, string layerName)
    {
        if (spriteBatch == null)
            throw new ArgumentNullException(nameof(spriteBatch));
        if (camera == null)
            throw new ArgumentNullException(nameof(camera));
        if (layerName == null)
            throw new ArgumentNullException(nameof(layerName));

        ThrowIfNoTilemap();

        TilemapLayer layer = _tilemap.Layers[layerName];
        DrawLayerInternal(spriteBatch, camera, layer);
    }

    /// <summary>
    /// Draws a single tile layer by index.
    /// </summary>
    /// <param name="spriteBatch">The sprite batch to draw with.</param>
    /// <param name="camera">The camera providing the view transform and visible bounds.</param>
    /// <param name="layerIndex">The zero-based index of the layer to draw.</param>
    /// <exception cref="ArgumentNullException">Thrown if spriteBatch or camera is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if layerIndex is out of range.</exception>
    /// <exception cref="InvalidOperationException">Thrown if no tilemap is loaded.</exception>
    public void DrawLayer(SpriteBatch spriteBatch, OrthographicCamera camera, int layerIndex)
    {
        if (spriteBatch == null)
            throw new ArgumentNullException(nameof(spriteBatch));
        if (camera == null)
            throw new ArgumentNullException(nameof(camera));

        ThrowIfNoTilemap();

        if (layerIndex < 0 || layerIndex >= _tilemap.Layers.Count)
            throw new ArgumentOutOfRangeException(nameof(layerIndex));

        TilemapLayer layer = _tilemap.Layers[layerIndex];
        DrawLayerInternal(spriteBatch, camera, layer);
    }

    /// <summary>
    /// Draws one or more tile layers by name, in the order specified.
    /// </summary>
    /// <param name="spriteBatch">The sprite batch to draw with.</param>
    /// <param name="camera">The camera providing the view transform and visible bounds.</param>
    /// <param name="layerNames">The names of the layers to draw.</param>
    /// <remarks>
    /// Consecutive layers with the same parallax factor share a single SpriteBatch.Begin/End pair.
    /// This method is suited for drawing groups of layers with entities interleaved between calls.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if spriteBatch, camera, or layerNames is null.</exception>
    /// <exception cref="KeyNotFoundException">Thrown if any layer name is not found.</exception>
    /// <exception cref="InvalidOperationException">Thrown if no tilemap is loaded.</exception>
    public void DrawLayers(SpriteBatch spriteBatch, OrthographicCamera camera, params string[] layerNames)
    {
        if (spriteBatch == null)
            throw new ArgumentNullException(nameof(spriteBatch));
        if (camera == null)
            throw new ArgumentNullException(nameof(camera));
        if (layerNames == null)
            throw new ArgumentNullException(nameof(layerNames));

        ThrowIfNoTilemap();

        bool inBatch = false;
        Vector2 currentParallax = default;

        foreach (string name in layerNames)
        {
            TilemapLayer layer = _tilemap.Layers[name];

            if (!layer.IsVisible || layer is not TilemapTileLayer tileLayer)
            {
                if (inBatch)
                {
                    spriteBatch.End();
                    inBatch = false;
                }

                continue;
            }

            Vector2 parallax = tileLayer.ParallaxFactor;

            if (!inBatch || currentParallax != parallax)
            {
                if (inBatch)
                    spriteBatch.End();

                currentParallax = parallax;
                BeginLayerBatch(spriteBatch, camera, parallax);
                inBatch = true;
            }

            DrawTileLayerCore(spriteBatch, camera, tileLayer);
        }

        if (inBatch)
            spriteBatch.End();
    }

    /// <summary>
    /// Updates animated tiles.
    /// </summary>
    /// <param name="gameTime">The game time.</param>
    /// <exception cref="ArgumentNullException">Thrown if gameTime is null.</exception>
    public void Update(GameTime gameTime)
    {
        if (gameTime == null)
            throw new ArgumentNullException(nameof(gameTime));

        // TODO: implement animation ....
    }

    private void DrawLayerInternal(SpriteBatch spriteBatch, OrthographicCamera camera, TilemapLayer layer)
    {
        if (!layer.IsVisible || layer is not TilemapTileLayer tileLayer)
            return;

        BeginLayerBatch(spriteBatch, camera, tileLayer.ParallaxFactor);
        DrawTileLayerCore(spriteBatch, camera, tileLayer);
        spriteBatch.End();
    }

    private void BeginLayerBatch(SpriteBatch spriteBatch, OrthographicCamera camera, Vector2 parallax)
    {
        spriteBatch.Begin(
            SpriteSortMode,
            BlendState,
            SamplerState,
            null,
            null,
            Effect,
            camera.GetViewMatrix(parallax));
    }

    private void DrawTileLayerCore(SpriteBatch spriteBatch, OrthographicCamera camera, TilemapTileLayer tileLayer)
    {
        Rectangle visibleRegion = ComputeVisibleTileRegion(camera, tileLayer);

        if (visibleRegion.Width <= 0 || visibleRegion.Height <= 0)
            return;

        Color layerColor = ComputeLayerColor(tileLayer);

        foreach (TilemapTileEntry entry in tileLayer.GetTilesInRegion(visibleRegion))
        {
            int localId = entry.Tile.GetLocalId(_tilemap.Tilesets, out TilemapTileset tileset);

            if (tileset == null)
                continue;

            Rectangle sourceRect = tileset.GetTileRegion(localId);
            Point worldPos = _tilemap.TileToWorldPosition(entry.X, entry.Y);
            Vector2 drawPosition = new Vector2(worldPos.X, worldPos.Y) + tileLayer.Offset + tileset.TileOffset;

            DrawTile(spriteBatch, tileset.Texture, drawPosition, sourceRect,
                entry.Tile.FlipFlags, tileLayer.TileWidth, tileLayer.TileHeight, layerColor);
        }
    }

    private static Rectangle ComputeVisibleTileRegion(OrthographicCamera camera, TilemapTileLayer tileLayer)
    {
        RectangleF camBounds = camera.BoundingRectangle;
        Vector2 parallax = tileLayer.ParallaxFactor;

        // Parallax shifts which part of the layer is visible. A parallax factor less than (1,1)
        // means the layer scrolls slower than the camera, so its visible region is offset from
        // the non-parallax camera bounds by camera.Position * (1 - parallaxFactor).
        float worldLeft = camBounds.X - camera.Position.X * (1f - parallax.X) - tileLayer.Offset.X;
        float worldTop = camBounds.Y - camera.Position.Y * (1f - parallax.Y) - tileLayer.Offset.Y;

        int startX = Math.Max(0, (int)Math.Floor(worldLeft / tileLayer.TileWidth));
        int startY = Math.Max(0, (int)Math.Floor(worldTop / tileLayer.TileHeight));
        int endX = Math.Min(tileLayer.Width, (int)Math.Ceiling((worldLeft + camBounds.Width) / tileLayer.TileWidth));
        int endY = Math.Min(tileLayer.Height, (int)Math.Ceiling((worldTop + camBounds.Height) / tileLayer.TileHeight));

        return new Rectangle(startX, startY, endX - startX, endY - startY);
    }

    private static Color ComputeLayerColor(TilemapTileLayer tileLayer)
    {
        if (tileLayer.TintColor.HasValue)
            return tileLayer.TintColor.Value * tileLayer.Opacity;

        return Color.White * tileLayer.Opacity;
    }

    private static void DrawTile(
        SpriteBatch spriteBatch,
        Texture2D texture,
        Vector2 position,
        Rectangle sourceRect,
        TilemapTileFlipFlags flipFlags,
        int tileWidth,
        int tileHeight,
        Color color)
    {
        bool flipH = (flipFlags & TilemapTileFlipFlags.FlipHorizontally) != 0;
        bool flipV = (flipFlags & TilemapTileFlipFlags.FlipVertically) != 0;
        bool flipD = (flipFlags & TilemapTileFlipFlags.FlipDiagonally) != 0;

        // Scale maps source rect dimensions to the tile's destination size.
        // For standard tilemaps this is (1,1) but may differ when the tileset tile size
        // does not match the layer tile size.
        Vector2 scale = new Vector2(
            (float)tileWidth / sourceRect.Width,
            (float)tileHeight / sourceRect.Height);

        if (!flipD)
        {
            SpriteEffects effects = SpriteEffects.None;
            if (flipH) effects |= SpriteEffects.FlipHorizontally;
            if (flipV) effects |= SpriteEffects.FlipVertically;

            spriteBatch.Draw(texture, position, sourceRect, color, 0f, Vector2.Zero, scale, effects, 0f);
        }
        else
        {
            // Diagonal flip encodes 90-degree rotations per Tiled's convention.
            // The four diagonal combinations map to specific rotation + flip pairs:
            //   H=0 V=1 D=1  →  rotate 90 degrees clockwise
            //   H=1 V=0 D=1  →  rotate 90 degrees counterclockwise
            //   H=1 V=1 D=1  →  rotate 90 degrees clockwise, flip horizontal
            //   H=0 V=0 D=1  →  rotate 90 degrees counterclockwise, flip horizontal
            float rotation;
            SpriteEffects effects;

            if (!flipH && flipV)
            {
                rotation = MathHelper.PiOver2;
                effects = SpriteEffects.None;
            }
            else if (flipH && !flipV)
            {
                rotation = -MathHelper.PiOver2;
                effects = SpriteEffects.None;
            }
            else if (flipH && flipV)
            {
                rotation = MathHelper.PiOver2;
                effects = SpriteEffects.FlipHorizontally;
            }
            else
            {
                rotation = -MathHelper.PiOver2;
                effects = SpriteEffects.FlipHorizontally;
            }

            // Rotation pivots around the tile's center in source space. Position is moved
            // to the world-space tile center so the tile renders in its correct grid cell.
            Vector2 origin = new Vector2(sourceRect.Width * 0.5f, sourceRect.Height * 0.5f);
            Vector2 center = position + new Vector2(tileWidth * 0.5f, tileHeight * 0.5f);

            spriteBatch.Draw(texture, center, sourceRect, color, rotation, origin, scale, effects, 0f);
        }
    }

    private void ThrowIfNoTilemap()
    {
        if (_tilemap == null)
            throw new InvalidOperationException("No tilemap loaded. Call LoadTilemap first.");
    }
}
