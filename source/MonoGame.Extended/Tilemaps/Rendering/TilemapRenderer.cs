using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Graphics.Effects;

namespace MonoGame.Extended.Tilemaps.Rendering;

/// <summary>
/// High-performance tilemap renderer using GraphicsDevice directly.
/// </summary>
/// <remarks>
/// <para>
/// This renderer provides optimal performance by rendering tiles using vertex and index buffers.
/// Supports layer grouping to merge multiple layers into a single draw call, significantly
/// reducing draw call overhead for maps with many layers.
/// </para>
/// <para>
/// Layer groups can be defined dynamically and updated at runtime. Groups are rebuilt
/// automatically when modified. For best performance with static maps, define groups
/// once during initialization.
/// </para>
/// <para>
/// Use <see cref="TilemapSpriteBatchRenderer"/> for simpler integration with SpriteBatch-based
/// code at the cost of some performance.
/// </para>
/// </remarks>
public sealed class TilemapRenderer : IDisposable
{
    private readonly GraphicsDevice _graphicsDevice;
    private DefaultEffect _effect;
    private Tilemap _tilemap;
    private RenderMode _defaultRenderMode;
    private BlendState _blendState;
    private bool _isDisposed;

    private readonly List<WorldTilemap> _worldTilemaps;
    private bool _isWorldMode;

    private BlendState _savedBlendState;
    private SamplerState _savedSamplerState;
    private RasterizerState _savedRasterizerState;
    private DepthStencilState _savedDepthStencilState;

    private readonly Dictionary<string, LayerGroup> _layerGroups;
    private readonly Dictionary<TilemapLayer, string> _layerToGroup;
    private readonly Dictionary<TilemapTileLayer, LayerModel> _layerModels;
    private readonly List<LayerModel> _mergedUngroupedModels;
    private bool _mergedUngroupedDirty;
    private readonly HashSet<string> _drawnGroupsBuffer;

    private bool _isDrawing;

    /// <summary>
    /// Initializes a new instance of the <see cref="TilemapRenderer"/> class.
    /// </summary>
    /// <param name="graphicsDevice">The graphics device.</param>
    /// <exception cref="ArgumentNullException">Thrown if graphicsDevice is null.</exception>
    public TilemapRenderer(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));

        _effect = new DefaultEffect(_graphicsDevice)
        {
            TextureEnabled = true,
            VertexColorEnabled = true
        };

        _layerGroups = new Dictionary<string, LayerGroup>();
        _layerToGroup = new Dictionary<TilemapLayer, string>();
        _layerModels = new Dictionary<TilemapTileLayer, LayerModel>();
        _mergedUngroupedModels = new List<LayerModel>();
        _drawnGroupsBuffer = new HashSet<string>();
        _worldTilemaps = new List<WorldTilemap>();

        _defaultRenderMode = RenderMode.Merged;
        _blendState = BlendState.NonPremultiplied;
    }

    /// <summary>
    /// Gets the current default rendering mode.
    /// </summary>
    public RenderMode DefaultRenderMode
    {
        get
        {
            ThrowIfDisposed();
            return _defaultRenderMode;
        }
    }

    /// <summary>
    /// Gets or sets the blend state used when drawing tiles.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The default is <see cref="BlendState.NonPremultiplied"/>, which is correct for tileset
    /// textures loaded directly from file (e.g., via a stream or custom loader) where the PNG
    /// pixel data has not been modified.
    /// </para>
    /// <para>
    /// Set this to <see cref="BlendState.AlphaBlend"/> if your tileset textures are loaded
    /// through the MonoGame content pipeline, which premultiplies alpha by default. Note that
    /// layer opacity will not apply correctly to the RGB channel in this mode because the
    /// renderer bakes opacity only into the vertex color alpha at load time.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if value is null.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public BlendState BlendState
    {
        get
        {
            ThrowIfDisposed();
            return _blendState;
        }
        set
        {
            ThrowIfDisposed();
            _blendState = value ?? throw new ArgumentNullException(nameof(value));
        }
    }

    /// <summary>
    /// Gets the names of all defined layer groups.
    /// </summary>
    public IReadOnlyList<string> LayerGroups => new List<string>(_layerGroups.Keys);

    /// <summary>
    /// Loads a tilemap for rendering.
    /// </summary>
    /// <param name="tilemap">The tilemap to load.</param>
    /// <exception cref="ArgumentNullException">Thrown if tilemap is null.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void LoadTilemap(Tilemap tilemap)
    {
        ThrowIfDisposed();

        if (tilemap == null)
            throw new ArgumentNullException(nameof(tilemap));

        UnloadTilemap();

        _tilemap = tilemap;
        _isWorldMode = false;

        BuildLayerModels();
    }

    /// <summary>
    /// Loads multiple tilemaps as a seamless world (for LDtk GridVania layouts).
    /// </summary>
    /// <param name="tilemaps">The collection of tilemaps with world position data.</param>
    /// <remarks>
    /// <para>
    /// This method is designed for LDtk GridVania worlds where each level has world coordinates
    /// stored in properties (LDtk_WorldX, LDtk_WorldY, LDtk_WorldDepth).
    /// </para>
    /// <para>
    /// Use <see cref="DrawWorld(OrthographicCamera, int)"/> to render specific WorldDepth layers.
    /// The game controls which depth is visible based on gameplay (e.g., WorldDepth 0 for overworld,
    /// WorldDepth 1 for building interiors).
    /// </para>
    /// <para>
    /// World coordinates are read from tilemap properties. If properties are not found, the
    /// tilemap is placed at (0,0) with depth 0.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if tilemaps is null.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void LoadWorld(IEnumerable<Tilemap> tilemaps)
    {
        ThrowIfDisposed();

        if (tilemaps == null)
            throw new ArgumentNullException(nameof(tilemaps));

        UnloadTilemap();

        _isWorldMode = true;

        foreach (Tilemap tilemap in tilemaps)
        {
            WorldTilemap worldTilemap = new WorldTilemap
            {
                Tilemap = tilemap,
                WorldPosition = GetWorldPosition(tilemap),
                WorldDepth = GetWorldDepth(tilemap)
            };

            foreach (TilemapLayer layer in tilemap.Layers)
            {
                if (layer is TilemapTileLayer tileLayer)
                {
                    LayerModel model = BuildLayerModelForWorld(tileLayer, tilemap, worldTilemap.WorldPosition);
                    if (model != null)
                    {
                        worldTilemap.LayerModels.Add(model);
                    }
                }
            }

            _worldTilemaps.Add(worldTilemap);
        }
    }

    /// <summary>
    /// Gets the world position for a tilemap from its properties.
    /// </summary>
    /// <param name="tilemap">The tilemap to get world position from.</param>
    /// <returns>The world position in pixels, or (0,0) if not found.</returns>
    private Vector2 GetWorldPosition(Tilemap tilemap)
    {
        Vector2 position = Vector2.Zero;

        if (tilemap.Properties.TryGetValue("LDtk_WorldX", out TilemapPropertyValue worldX))
        {
            position.X = worldX.AsInt();
        }

        if (tilemap.Properties.TryGetValue("LDtk_WorldY", out TilemapPropertyValue worldY))
        {
            position.Y = worldY.AsInt();
        }

        return position;
    }

    /// <summary>
    /// Gets the world depth for a tilemap from its properties.
    /// </summary>
    /// <param name="tilemap">The tilemap to get world depth from.</param>
    /// <returns>The world depth (z-order), or 0 if not found.</returns>
    private int GetWorldDepth(Tilemap tilemap)
    {
        if (tilemap.Properties.TryGetValue("LDtk_WorldDepth", out TilemapPropertyValue worldDepth))
        {
            return worldDepth.AsInt();
        }

        return 0;
    }

    /// <summary>
    /// Builds a layer model with world position offset applied.
    /// </summary>
    /// <param name="tileLayer">The tile layer to build buffers for.</param>
    /// <param name="tilemap">The parent tilemap containing this layer.</param>
    /// <param name="worldPosition">The world position offset for this tilemap.</param>
    /// <returns>A LayerModel containing the vertex/index buffers, or null if the layer is empty.</returns>
    private LayerModel BuildLayerModelForWorld(TilemapTileLayer tileLayer, Tilemap tilemap, Vector2 worldPosition)
    {

        List<VertexPositionColorTexture> vertices = new List<VertexPositionColorTexture>();
        List<int> indices = new List<int>();
        Texture2D currentTexture = null;

        foreach (TilemapTileEntry entry in tileLayer.GetTiles())
        {
            TilemapTileset tileset = tilemap.Tilesets.GetTilesetForGid(entry.Tile.GlobalId);

            if (tileset == null)
                continue;

            int localId = entry.Tile.GlobalId - tileset.FirstGlobalId;

            if (currentTexture == null)
                currentTexture = tileset.Texture;

            Rectangle sourceRect = tileset.GetTileRegion(localId);
            Point tilePos = tilemap.TileToWorldPosition(entry.X, entry.Y);
            Vector2 position = new Vector2(tilePos.X, tilePos.Y) + worldPosition + tileLayer.Offset + tileset.TileOffset;

            // Bake layer opacity into vertex color so grouped and ungrouped paths use the same mechanism.
            Color tileColor = new Color(1f, 1f, 1f, tileLayer.Opacity);
            AddTileQuad(vertices, indices, position, tileLayer.TileWidth, tileLayer.TileHeight,
                        sourceRect, entry.Tile.FlipFlags, tileset.Texture, tileColor);
        }

        if (vertices.Count == 0)
            return null;

        return CreateLayerModel(vertices.ToArray(), indices.ToArray(), currentTexture);
    }

    /// <summary>
    /// Builds vertex and index buffers for all tile layers in the tilemap.
    /// </summary>
    private void BuildLayerModels()
    {
        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (layer is TilemapTileLayer tileLayer)
            {
                LayerModel model = BuildLayerModel(tileLayer);
                if (model != null)
                {
                    _layerModels[tileLayer] = model;
                }
            }
        }

        _mergedUngroupedDirty = true;
    }

    /// <summary>
    /// Builds a vertex and index buffer for a single tile layer.
    /// </summary>
    /// <param name="tileLayer">The tile layer to build buffers for.</param>
    /// <returns>A LayerModel containing the vertex/index buffers, or null if the layer is empty.</returns>
    private LayerModel BuildLayerModel(TilemapTileLayer tileLayer)
    {
        List<VertexPositionColorTexture> vertices = new List<VertexPositionColorTexture>();
        List<int> indices = new List<int>();
        Texture2D currentTexture = null;

        foreach (TilemapTileEntry entry in tileLayer.GetTiles())
        {
            int localId = entry.Tile.GetLocalId(_tilemap.Tilesets, out TilemapTileset tileset);

            if (tileset == null)
                continue;

            if (currentTexture == null)
                currentTexture = tileset.Texture;

            Rectangle sourceRect = tileset.GetTileRegion(localId);
            Point worldPos = _tilemap.TileToWorldPosition(entry.X, entry.Y);
            Vector2 position = new Vector2(worldPos.X, worldPos.Y) + tileLayer.Offset;
            position += tileset.TileOffset;

            // Bake layer opacity into vertex color so grouped and ungrouped paths use the same mechanism.
            Color tileColor = new Color(1f, 1f, 1f, tileLayer.Opacity);
            AddTileQuad(vertices, indices, position, tileLayer.TileWidth, tileLayer.TileHeight,
                        sourceRect, entry.Tile.FlipFlags, tileset.Texture, tileColor);
        }

        if (vertices.Count == 0)
            return null;

        return CreateLayerModel(vertices.ToArray(), indices.ToArray(), currentTexture);
    }

    /// <summary>
    /// Adds a tile quad to the vertex and index lists.
    /// </summary>
    /// <param name="vertices">The vertex list to append to.</param>
    /// <param name="indices">The index list to append to.</param>
    /// <param name="position">The world position of the tile's top-left corner.</param>
    /// <param name="width">The width of the tile in pixels.</param>
    /// <param name="height">The height of the tile in pixels.</param>
    /// <param name="sourceRect">The source rectangle in the texture.</param>
    /// <param name="flipFlags">The flip transformation flags.</param>
    /// <param name="texture">The texture to sample UVs from.</param>
    private void AddTileQuad(List<VertexPositionColorTexture> vertices, List<int> indices,
                             Vector2 position, int width, int height,
                             Rectangle sourceRect, TilemapTileFlipFlags flipFlags, Texture2D texture,
                             Color color)
    {
        Vector3 topLeft = new Vector3(position.X, position.Y, 0);
        Vector3 topRight = new Vector3(position.X + width, position.Y, 0);
        Vector3 bottomLeft = new Vector3(position.X, position.Y + height, 0);
        Vector3 bottomRight = new Vector3(position.X + width, position.Y + height, 0);

        Vector2[] uvs = CalculateTextureCoordinates(sourceRect, flipFlags, texture);

        int vertexOffset = vertices.Count;
        vertices.Add(new VertexPositionColorTexture(topLeft, color, uvs[0]));
        vertices.Add(new VertexPositionColorTexture(topRight, color, uvs[1]));
        vertices.Add(new VertexPositionColorTexture(bottomLeft, color, uvs[2]));
        vertices.Add(new VertexPositionColorTexture(bottomRight, color, uvs[3]));

        // Add indices for two triangles (counter-clockwise winding)
        // Triangle 1: top-left, top-right, bottom-left
        indices.Add(vertexOffset);
        indices.Add(vertexOffset + 1);
        indices.Add(vertexOffset + 2);

        // Triangle 2: top-right, bottom-right, bottom-left
        indices.Add(vertexOffset + 1);
        indices.Add(vertexOffset + 3);
        indices.Add(vertexOffset + 2);
    }

    /// <summary>
    /// Calculates texture coordinates for a tile quad, applying flip transformations.
    /// </summary>
    /// <param name="sourceRect">The source rectangle in the texture.</param>
    /// <param name="flipFlags">The flip transformation flags.</param>
    /// <param name="texture">The texture to calculate UVs from.</param>
    /// <returns>An array of 4 UV coordinates: [top-left, top-right, bottom-left, bottom-right].</returns>
    /// <remarks>
    /// UV coordinates map directly to the tile boundary edges (no texel inset). The renderer
    /// uses PointClamp sampling, so pixel centers (at half-integer screen positions) never
    /// land exactly on a UV boundary. This guarantees correct texel selection at any scale
    /// with no risk of sampling outside the tile region.
    /// </remarks>
    private Vector2[] CalculateTextureCoordinates(Rectangle sourceRect, TilemapTileFlipFlags flipFlags, Texture2D texture)
    {
        // Normalize source rectangle to 0-1 UV range.
        // Direct edge-to-edge mapping is correct for PointClamp: pixel centers are at
        // half-integer positions and never coincide with a UV boundary, so no texel inset
        // is needed. An inset would compress n texels into an n-1 texel UV span, causing
        // some screen pixels to sample the wrong texel at non-1:1 display scales.
        float left = sourceRect.Left / (float)texture.Width;
        float right = sourceRect.Right / (float)texture.Width;
        float top = sourceRect.Top / (float)texture.Height;
        float bottom = sourceRect.Bottom / (float)texture.Height;

        if ((flipFlags & TilemapTileFlipFlags.FlipHorizontally) != 0)
        {
            (left, right) = (right, left);
        }

        if ((flipFlags & TilemapTileFlipFlags.FlipVertically) != 0)
        {
            (top, bottom) = (bottom, top);
        }

        // Diagonal flip swaps U and V axes.
        if ((flipFlags & TilemapTileFlipFlags.FlipDiagonally) != 0)
        {
            return new Vector2[]
            {
                new Vector2(left, bottom),   // top-left → bottom-left
                new Vector2(left, top),      // top-right → top-left
                new Vector2(right, bottom),  // bottom-left → bottom-right
                new Vector2(right, top)      // bottom-right → top-right
            };
        }

        return new Vector2[]
        {
            new Vector2(left, top),
            new Vector2(right, top),
            new Vector2(left, bottom),
            new Vector2(right, bottom)
        };
    }

    /// <summary>
    /// Creates GPU vertex and index buffers from vertex/index arrays.
    /// </summary>
    /// <param name="vertices">The vertex array.</param>
    /// <param name="indices">The index array.</param>
    /// <param name="texture">The texture for this layer.</param>
    /// <returns>A LayerModel containing the GPU resources.</returns>
    private LayerModel CreateLayerModel(VertexPositionColorTexture[] vertices, int[] indices, Texture2D texture)
    {
        VertexBuffer vertexBuffer = new VertexBuffer(
            _graphicsDevice,
            typeof(VertexPositionColorTexture),
            vertices.Length,
            BufferUsage.WriteOnly);
        vertexBuffer.SetData(vertices);

        // 32-bit indices support groups larger than 16,383 tiles (the 16-bit limit).
        IndexBuffer indexBuffer = new IndexBuffer(
            _graphicsDevice,
            IndexElementSize.ThirtyTwoBits,
            indices.Length,
            BufferUsage.WriteOnly);
        indexBuffer.SetData(indices);

        return new LayerModel
        {
            VertexBuffer = vertexBuffer,
            IndexBuffer = indexBuffer,
            Texture = texture,
            PrimitiveCount = indices.Length / 3
        };
    }

    /// <summary>
    /// Unloads the current tilemap and disposes all GPU resources.
    /// </summary>
    public void UnloadTilemap()
    {
        ThrowIfDisposed();

        foreach (LayerModel model in _layerModels.Values)
        {
            model.Dispose();
        }
        _layerModels.Clear();

        foreach (LayerGroup group in _layerGroups.Values)
        {
            foreach (LayerModel model in group.MergedModels)
            {
                model.Dispose();
            }
        }
        _layerGroups.Clear();
        _layerToGroup.Clear();

        foreach (LayerModel model in _mergedUngroupedModels)
        {
            model.Dispose();
        }
        _mergedUngroupedModels.Clear();
        _mergedUngroupedDirty = false;

        _tilemap = null;
    }

    /// <summary>
    /// Sets the default rendering mode for ungrouped layers.
    /// </summary>
    /// <param name="mode">The render mode.</param>
    /// <remarks>
    /// <para>
    /// This affects the behavior of <see cref="Draw(OrthographicCamera)"/> for layers that are not
    /// in any group.
    /// </para>
    /// <para>
    /// <see cref="RenderMode.Merged"/>: All ungrouped layers are merged into a single
    /// draw call (default).
    /// </para>
    /// <para>
    /// <see cref="RenderMode.Separate"/>: Each ungrouped layer is drawn individually.
    /// </para>
    /// </remarks>
    public void SetDefaultRenderMode(RenderMode mode)
    {
        ThrowIfDisposed();
        _defaultRenderMode = mode;
    }

    /// <summary>
    /// Defines a layer group for merged rendering.
    /// </summary>
    /// <param name="groupName">The name of the group.</param>
    /// <param name="layerNames">The names of the layers to include in the group.</param>
    /// <remarks>
    /// <para>
    /// Layers in a group are merged into a single draw call for optimal performance.
    /// Layers are rendered in the order specified, back to front.
    /// </para>
    /// <para>
    /// Groups can be redefined at any time. The merged vertex/index buffers are rebuilt
    /// when the group is next drawn.
    /// </para>
    /// <para>
    /// Each layer can only belong to one group. If a layer is already in another group,
    /// it will be removed from the previous group and added to the new one.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if groupName or layerNames is null.</exception>
    /// <exception cref="KeyNotFoundException">Thrown if any layer name is not found in the tilemap.</exception>
    /// <exception cref="InvalidOperationException">Thrown if no tilemap is loaded.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void DefineLayerGroup(string groupName, params string[] layerNames)
    {
        ThrowIfDisposed();
        ThrowIfNoTilemap();

        if (groupName == null)
            throw new ArgumentNullException(nameof(groupName));
        if (layerNames == null)
            throw new ArgumentNullException(nameof(layerNames));

        List<TilemapLayer> layers = new List<TilemapLayer>(layerNames.Length);
        foreach (string layerName in layerNames)
        {
            layers.Add(_tilemap.Layers[layerName]);
        }

        if (_layerGroups.ContainsKey(groupName))
        {
            RemoveLayerGroup(groupName);
        }

        foreach (TilemapLayer layer in layers)
        {
            if (_layerToGroup.TryGetValue(layer, out string existingGroupName))
            {
                LayerGroup existingGroup = _layerGroups[existingGroupName];
                existingGroup.Layers.Remove(layer);
                existingGroup.IsDirty = true;
                _layerToGroup.Remove(layer);
            }
        }

        LayerGroup group = new LayerGroup { Layers = layers };
        _layerGroups[groupName] = group;

        foreach (TilemapLayer layer in layers)
        {
            _layerToGroup[layer] = groupName;
        }

        _mergedUngroupedDirty = true;
    }

    /// <summary>
    /// Defines a layer group using layer indices.
    /// </summary>
    /// <param name="groupName">The name of the group.</param>
    /// <param name="startIndex">The index of the first layer.</param>
    /// <param name="count">The number of layers to include.</param>
    /// <remarks>
    /// Each layer can only belong to one group. If a layer is already in another group,
    /// it will be removed from the previous group and added to the new one.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if groupName is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if layer indices are out of range.</exception>
    /// <exception cref="InvalidOperationException">Thrown if no tilemap is loaded.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void DefineLayerGroup(string groupName, int startIndex, int count)
    {
        ThrowIfDisposed();
        ThrowIfNoTilemap();

        if (groupName == null)
            throw new ArgumentNullException(nameof(groupName));
        if (startIndex < 0 || startIndex >= _tilemap.Layers.Count)
            throw new ArgumentOutOfRangeException(nameof(startIndex));
        if (count <= 0 || startIndex + count > _tilemap.Layers.Count)
            throw new ArgumentOutOfRangeException(nameof(count));

        string[] layerNames = new string[count];
        for (int i = 0; i < count; i++)
        {
            layerNames[i] = _tilemap.Layers[startIndex + i].Name;
        }

        DefineLayerGroup(groupName, layerNames);
    }

    /// <summary>
    /// Removes a layer group.
    /// </summary>
    /// <param name="groupName">The name of the group to remove.</param>
    /// <remarks>
    /// Layers in the removed group become ungrouped and will be drawn individually
    /// if <see cref="Draw(OrthographicCamera)"/> is called.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void RemoveLayerGroup(string groupName)
    {
        ThrowIfDisposed();

        if (_layerGroups.ContainsKey(groupName))
        {
            LayerGroup group = _layerGroups[groupName];

            foreach (TilemapLayer layer in group.Layers)
            {
                _layerToGroup.Remove(layer);
            }

            foreach (LayerModel model in group.MergedModels)
            {
                model.Dispose();
            }

            _layerGroups.Remove(groupName);
            _mergedUngroupedDirty = true;
        }
    }

    /// <summary>
    /// Gets whether a layer group is defined.
    /// </summary>
    /// <param name="groupName">The name of the group.</param>
    /// <returns>True if the group exists; otherwise, false.</returns>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public bool HasLayerGroup(string groupName)
    {
        ThrowIfDisposed();
        return _layerGroups.ContainsKey(groupName);
    }

    /// <summary>
    /// Marks a layer group as needing rebuild.
    /// </summary>
    /// <param name="groupName">The name of the group.</param>
    /// <remarks>
    /// Call this after modifying tiles in layers that belong to a group.
    /// The group will be rebuilt on the next draw call.
    /// </remarks>
    /// <exception cref="ArgumentException">Thrown if the group does not exist.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void MarkGroupDirty(string groupName)
    {
        ThrowIfDisposed();

        if (!_layerGroups.TryGetValue(groupName, out LayerGroup group))
            throw new ArgumentException($"Layer group '{groupName}' does not exist.", nameof(groupName));

        group.IsDirty = true;
    }

    /// <summary>
    /// Rebuilds the merged vertex/index buffers for a layer group.
    /// </summary>
    /// <param name="groupName">The name of the group.</param>
    /// <remarks>
    /// This is called automatically when drawing a dirty group, but can be called
    /// manually to control when the rebuild happens (e.g., during loading).
    /// </remarks>
    /// <exception cref="ArgumentException">Thrown if the group does not exist.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void RebuildLayerGroup(string groupName)
    {
        ThrowIfDisposed();

        if (!_layerGroups.TryGetValue(groupName, out LayerGroup group))
            throw new ArgumentException($"Layer group '{groupName}' does not exist.", nameof(groupName));

        RebuildLayerGroupInternal(group);
    }

    /// <summary>
    /// Begins a manual rendering sequence.
    /// </summary>
    /// <param name="camera">The camera for view and projection matrices.</param>
    /// <remarks>
    /// Call this before <see cref="DrawLayerGroup"/> or <see cref="DrawLayer(string)"/>.
    /// Must be paired with <see cref="EndDraw"/>.
    /// Automatically saves GraphicsDevice state for restoration after SpriteBatch usage.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if camera is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if no tilemap is loaded or already drawing.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void BeginDraw(OrthographicCamera camera)
    {
        ThrowIfDisposed();
        ThrowIfNoTilemap();

        if (camera == null)
            throw new ArgumentNullException(nameof(camera));
        if (_isDrawing)
            throw new InvalidOperationException("BeginDraw already called. Call EndDraw first.");

        _isDrawing = true;

        SaveGraphicsDeviceState();

        _graphicsDevice.SamplerStates[0] = SamplerState.PointClamp;
        _graphicsDevice.BlendState = _blendState;

        _effect.View = camera.GetViewMatrix();
        _effect.Projection = Matrix.CreateOrthographicOffCenter(
            0, _graphicsDevice.Viewport.Width,
            _graphicsDevice.Viewport.Height, 0,
            0, 1);
        _effect.World = Matrix.Identity;
    }

    /// <summary>
    /// Draws a layer group.
    /// </summary>
    /// <param name="groupName">The name of the layer group.</param>
    /// <remarks>
    /// All layers in the group are rendered in a single draw call.
    /// Must be called between <see cref="BeginDraw"/> and <see cref="EndDraw"/>.
    /// If the group is marked dirty, it will be rebuilt before drawing.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown if called outside of BeginDraw/EndDraw.</exception>
    /// <exception cref="ArgumentException">Thrown if the group does not exist.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void DrawLayerGroup(string groupName)
    {
        ThrowIfDisposed();
        ThrowIfNotDrawing();

        if (!_layerGroups.TryGetValue(groupName, out LayerGroup group))
            throw new ArgumentException($"Layer group '{groupName}' does not exist.", nameof(groupName));

        if (group.IsDirty)
        {
            RebuildLayerGroupInternal(group);
        }

        foreach (LayerModel model in group.MergedModels)
        {
            DrawLayerModel(model);
        }
    }

    /// <summary>
    /// Merges all tile layers in a group into batched vertex/index buffers, one per texture.
    /// </summary>
    /// <param name="group">The group to rebuild.</param>
    /// <remarks>
    /// Tiles from all visible tile layers in the group are combined into shared vertex and
    /// index buffers. Tiles are batched by texture so each unique tileset texture produces
    /// one <see cref="LayerModel"/> and therefore one GPU draw call. Invisible layers are
    /// skipped. Non-tile layers (object, image, group) are also skipped.
    /// </remarks>
    private void RebuildLayerGroupInternal(LayerGroup group)
    {
        foreach (LayerModel oldModel in group.MergedModels)
        {
            oldModel.Dispose();
        }
        group.MergedModels.Clear();

        // Accumulate one batch per contiguous run of same-texture tiles. Opening a new batch
        // on each texture change preserves back-to-front order across layers that reference
        // different tilesets, while still merging consecutive same-texture tiles.
        List<(Texture2D Texture, List<VertexPositionColorTexture> Vertices, List<int> Indices)> orderedBatches =
            new List<(Texture2D, List<VertexPositionColorTexture>, List<int>)>();

        foreach (TilemapLayer layer in group.Layers)
        {
            if (!layer.IsVisible)
                continue;

            if (layer is not TilemapTileLayer tileLayer)
                continue;

            // Bake per-layer opacity into the vertex color so that layers with
            // different opacity values render correctly within a single merged draw call.
            Color layerColor = new Color(1f, 1f, 1f, tileLayer.Opacity);

            foreach (TilemapTileEntry entry in tileLayer.GetTiles())
            {
                int localId = entry.Tile.GetLocalId(_tilemap.Tilesets, out TilemapTileset tileset);

                if (tileset == null)
                    continue;

                Texture2D texture = tileset.Texture;
                Rectangle sourceRect = tileset.GetTileRegion(localId);
                Point worldPos = _tilemap.TileToWorldPosition(entry.X, entry.Y);
                Vector2 position = new Vector2(worldPos.X, worldPos.Y) + tileLayer.Offset + tileset.TileOffset;

                if (orderedBatches.Count == 0 || orderedBatches[orderedBatches.Count - 1].Texture != texture)
                {
                    orderedBatches.Add((texture, new List<VertexPositionColorTexture>(), new List<int>()));
                }

                (_, List<VertexPositionColorTexture> batchVertices, List<int> batchIndices) =
                    orderedBatches[orderedBatches.Count - 1];

                AddTileQuad(batchVertices, batchIndices, position,
                    tileLayer.TileWidth, tileLayer.TileHeight,
                    sourceRect, entry.Tile.FlipFlags, texture, layerColor);
            }
        }

        foreach ((Texture2D texture, List<VertexPositionColorTexture> vertices, List<int> indices) in orderedBatches)
        {
            if (vertices.Count == 0)
                continue;

            LayerModel model = CreateLayerModel(vertices.ToArray(), indices.ToArray(), texture);
            group.MergedModels.Add(model);
        }

        group.IsDirty = false;
    }

    /// <summary>
    /// Builds merged vertex/index buffers for all ungrouped tile layers.
    /// </summary>
    /// <remarks>
    /// Called lazily from <see cref="Draw(OrthographicCamera)"/> when the renderer is in
    /// <see cref="RenderMode.Merged"/> and the merged ungrouped buffer is marked dirty.
    /// Tiles are batched by texture, producing one <see cref="LayerModel"/> per unique tileset
    /// texture. Invisible layers and non-tile layers are skipped.
    /// </remarks>
    private void BuildMergedUngroupedModels()
    {
        foreach (LayerModel oldModel in _mergedUngroupedModels)
        {
            oldModel.Dispose();
        }
        _mergedUngroupedModels.Clear();

        List<(Texture2D Texture, List<VertexPositionColorTexture> Vertices, List<int> Indices)> batches =
            new List<(Texture2D, List<VertexPositionColorTexture>, List<int>)>();

        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (_layerToGroup.ContainsKey(layer) || !layer.IsVisible)
                continue;

            if (layer is not TilemapTileLayer tileLayer)
                continue;

            Color layerColor = new Color(1f, 1f, 1f, tileLayer.Opacity);

            foreach (TilemapTileEntry entry in tileLayer.GetTiles())
            {
                int localId = entry.Tile.GetLocalId(_tilemap.Tilesets, out TilemapTileset tileset);

                if (tileset == null)
                    continue;

                Texture2D texture = tileset.Texture;
                Rectangle sourceRect = tileset.GetTileRegion(localId);
                Point worldPos = _tilemap.TileToWorldPosition(entry.X, entry.Y);
                Vector2 position = new Vector2(worldPos.X, worldPos.Y) + tileLayer.Offset + tileset.TileOffset;

                if (batches.Count == 0 || batches[batches.Count - 1].Texture != texture)
                {
                    batches.Add((texture, new List<VertexPositionColorTexture>(), new List<int>()));
                }

                (_, List<VertexPositionColorTexture> batchVertices, List<int> batchIndices) =
                    batches[batches.Count - 1];

                AddTileQuad(batchVertices, batchIndices, position,
                    tileLayer.TileWidth, tileLayer.TileHeight,
                    sourceRect, entry.Tile.FlipFlags, texture, layerColor);
            }
        }

        foreach ((Texture2D texture, List<VertexPositionColorTexture> vertices, List<int> indices) in batches)
        {
            if (vertices.Count == 0)
                continue;

            _mergedUngroupedModels.Add(CreateLayerModel(vertices.ToArray(), indices.ToArray(), texture));
        }

        _mergedUngroupedDirty = false;
    }

    /// <summary>
    /// Draws a layer model to the screen.
    /// </summary>
    /// <param name="model">The layer model to draw.</param>
    private void DrawLayerModel(LayerModel model)
    {
        if (model == null)
            return;

        _effect.Texture = model.Texture;

        _graphicsDevice.SetVertexBuffer(model.VertexBuffer);
        _graphicsDevice.Indices = model.IndexBuffer;

        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawIndexedPrimitives(
                PrimitiveType.TriangleList,
                baseVertex: 0,
                startIndex: 0,
                primitiveCount: model.PrimitiveCount);
        }
    }

    /// <summary>
    /// Draws a single layer by name.
    /// </summary>
    /// <param name="layerName">The name of the layer.</param>
    /// <remarks>
    /// If the layer is part of a group, only this layer is drawn (not the entire group).
    /// Must be called between <see cref="BeginDraw"/> and <see cref="EndDraw"/>.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown if called outside of BeginDraw/EndDraw.</exception>
    /// <exception cref="ArgumentException">Thrown if the layer does not exist.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void DrawLayer(string layerName)
    {
        ThrowIfDisposed();
        ThrowIfNotDrawing();

        DrawLayerInternal(_tilemap.Layers[layerName]);
    }

    /// <summary>
    /// Draws a single layer by index.
    /// </summary>
    /// <param name="layerIndex">The index of the layer.</param>
    /// <remarks>
    /// If the layer is part of a group, only this layer is drawn (not the entire group).
    /// Must be called between <see cref="BeginDraw"/> and <see cref="EndDraw"/>.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown if called outside of BeginDraw/EndDraw.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if the layer index is out of range.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void DrawLayer(int layerIndex)
    {
        ThrowIfDisposed();
        ThrowIfNotDrawing();

        if (layerIndex < 0 || layerIndex >= _tilemap.Layers.Count)
            throw new ArgumentOutOfRangeException(nameof(layerIndex));

        DrawLayerInternal(_tilemap.Layers[layerIndex]);
    }

    /// <summary>
    /// Internal method to draw a single layer.
    /// </summary>
    /// <param name="layer">The layer to draw.</param>
    private void DrawLayerInternal(TilemapLayer layer)
    {
        if (!layer.IsVisible)
            return;

        if (layer is not TilemapTileLayer tileLayer)
            return;

        // Find the corresponding layer model by layer identity, not by index.
        // Index-based lookup breaks when non-tile layers (e.g., IntGrid, Entity) are
        // interleaved with tile layers because _layerModels only contains entries for
        // layers that produced at least one visible tile.
        if (!_layerModels.TryGetValue(tileLayer, out LayerModel model))
            return;

        DrawLayerModel(model);
    }

    /// <summary>
    /// Ends a manual rendering sequence.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if BeginDraw was not called.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void EndDraw()
    {
        ThrowIfDisposed();
        ThrowIfNotDrawing();

        _isDrawing = false;

        RestoreGraphicsDeviceState();
    }

    /// <summary>
    /// Draws all layers automatically.
    /// </summary>
    /// <param name="camera">The camera for view and projection matrices.</param>
    /// <remarks>
    /// <para>
    /// Draws all visible layers. Grouped layers are drawn as a group (single draw call).
    /// Ungrouped layers are drawn according to <see cref="DefaultRenderMode"/>.
    /// </para>
    /// <para>
    /// For fine-grained control over layer rendering order (e.g., to inject sprites
    /// between layers), use manual rendering with <see cref="BeginDraw(OrthographicCamera)"/>,
    /// <see cref="DrawLayerGroup"/>, and <see cref="EndDraw"/>.
    /// </para>
    /// <para>
    /// <strong>Note:</strong> This method is for single tilemap mode only.
    /// For world mode (LDtk GridVania), use <see cref="DrawWorld(OrthographicCamera, int)"/>
    /// to specify which WorldDepth to render.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if camera is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if no tilemap is loaded or if in world mode.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void Draw(OrthographicCamera camera)
    {
        ThrowIfDisposed();
        ThrowIfNoTilemap();

        if (camera == null)
            throw new ArgumentNullException(nameof(camera));

        if (_isWorldMode)
            throw new InvalidOperationException("Cannot use Draw() in world mode. Use DrawWorld(camera, worldDepth) instead.");

        BeginDraw(camera);

        _drawnGroupsBuffer.Clear();

        if (_defaultRenderMode == RenderMode.Merged)
        {
            if (_mergedUngroupedDirty)
                BuildMergedUngroupedModels();

            foreach (TilemapLayer layer in _tilemap.Layers)
            {
                if (_layerToGroup.TryGetValue(layer, out string groupName) && _drawnGroupsBuffer.Add(groupName))
                    DrawLayerGroup(groupName);
            }

            foreach (LayerModel model in _mergedUngroupedModels)
                DrawLayerModel(model);
        }
        else
        {
            foreach (TilemapLayer layer in _tilemap.Layers)
            {
                if (_layerToGroup.TryGetValue(layer, out string groupName))
                {
                    if (_drawnGroupsBuffer.Add(groupName))
                        DrawLayerGroup(groupName);
                }
                else
                {
                    DrawLayerInternal(layer);
                }
            }
        }

        EndDraw();
    }

    /// <summary>
    /// Draws all tilemaps at the specified WorldDepth.
    /// </summary>
    /// <param name="camera">The camera for view and projection matrices.</param>
    /// <param name="worldDepth">The WorldDepth to render. Only tilemaps with this exact depth will be drawn.</param>
    /// <remarks>
    /// <para>
    /// This method is designed for LDtk GridVania worlds where levels are organized by WorldDepth.
    /// The game typically renders one depth at a time based on gameplay context:
    /// - WorldDepth 0: Main overworld
    /// - WorldDepth 1: Building interiors, second floors
    /// - WorldDepth -1: Underground, basements
    /// </para>
    /// <para>
    /// This matches how the LDtk editor displays levels - showing one depth layer at a time.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if camera is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if not in world mode.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void DrawWorld(OrthographicCamera camera, int worldDepth)
    {
        ThrowIfDisposed();

        if (camera == null)
            throw new ArgumentNullException(nameof(camera));

        if (!_isWorldMode)
            throw new InvalidOperationException("Not in world mode. Use LoadWorld() first, or use Draw() for single tilemap.");

        _graphicsDevice.SamplerStates[0] = SamplerState.PointClamp;

        _effect.View = camera.GetViewMatrix();
        _effect.Projection = Matrix.CreateOrthographicOffCenter(
            0, _graphicsDevice.Viewport.Width,
            _graphicsDevice.Viewport.Height, 0,
            0, 1);
        _effect.World = Matrix.Identity;

        foreach (WorldTilemap worldTilemap in _worldTilemaps)
        {
            if (worldTilemap.WorldDepth != worldDepth)
                continue;

            foreach (LayerModel model in worldTilemap.LayerModels)
            {
                DrawLayerModel(model);
            }
        }
    }

    /// <summary>
    /// Updates animated tiles.
    /// </summary>
    /// <param name="gameTime">The game time.</param>
    /// <remarks>
    /// Must be called each frame to update tile animations.
    /// Automatically marks groups containing animated tiles as dirty when frames change.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if gameTime is null.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void Update(GameTime gameTime)
    {
        ThrowIfDisposed();

        if (gameTime == null)
            throw new ArgumentNullException(nameof(gameTime));

        // TODO: implement ....
        // UpdateAnimations(gameTime);
    }

    /// <summary>
    /// Saves the current GraphicsDevice state.
    /// </summary>
    /// <remarks>
    /// Call this before using SpriteBatch between <see cref="BeginDraw"/> and <see cref="EndDraw"/>.
    /// Paired with <see cref="RestoreGraphicsDeviceState"/>.
    /// Note: <see cref="BeginDraw"/> automatically saves state, so this is only needed for
    /// additional state changes.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void SaveGraphicsDeviceState()
    {
        ThrowIfDisposed();

        _savedBlendState = _graphicsDevice.BlendState;
        _savedSamplerState = _graphicsDevice.SamplerStates[0];
        _savedRasterizerState = _graphicsDevice.RasterizerState;
        _savedDepthStencilState = _graphicsDevice.DepthStencilState;
    }

    /// <summary>
    /// Restores previously saved GraphicsDevice state.
    /// </summary>
    /// <remarks>
    /// Call this after using SpriteBatch between <see cref="BeginDraw"/> and <see cref="EndDraw"/>.
    /// Paired with <see cref="SaveGraphicsDeviceState"/>.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">Thrown if this renderer has been disposed.</exception>
    public void RestoreGraphicsDeviceState()
    {
        ThrowIfDisposed();

        _graphicsDevice.BlendState = _savedBlendState;
        _graphicsDevice.SamplerStates[0] = _savedSamplerState;
        _graphicsDevice.RasterizerState = _savedRasterizerState;
        _graphicsDevice.DepthStencilState = _savedDepthStencilState;
    }

    /// <summary>
    /// Disposes all GPU resources used by this renderer.
    /// </summary>
    public void Dispose()
    {
        if (_isDisposed)
            return;

        UnloadTilemap();

        _effect?.Dispose();
        _effect = null;

        _isDisposed = true;
    }

    private void ThrowIfDisposed()
    {
        if (_isDisposed)
            throw new ObjectDisposedException(nameof(TilemapRenderer));
    }

    private void ThrowIfNoTilemap()
    {
        if (_tilemap == null && !_isWorldMode)
            throw new InvalidOperationException("No tilemap loaded. Call LoadTilemap or LoadWorld first.");
    }

    private void ThrowIfNotDrawing()
    {
        if (!_isDrawing)
            throw new InvalidOperationException("Not in drawing state. Call BeginDraw first.");
    }

    private sealed class LayerGroup
    {
        public List<TilemapLayer> Layers { get; set; } = new List<TilemapLayer>();
        public List<LayerModel> MergedModels { get; set; } = new List<LayerModel>();
        public bool IsDirty { get; set; } = true;
    }

    private sealed class LayerModel : IDisposable
    {
        public VertexBuffer VertexBuffer { get; set; }
        public IndexBuffer IndexBuffer { get; set; }
        public Texture2D Texture { get; set; }
        public int PrimitiveCount { get; set; }

        public void Dispose()
        {
            VertexBuffer?.Dispose();
            IndexBuffer?.Dispose();
        }
    }

    private sealed class WorldTilemap
    {
        public Tilemap Tilemap { get; set; }
        public Vector2 WorldPosition { get; set; }
        public int WorldDepth { get; set; }
        public List<LayerModel> LayerModels { get; set; }

        public WorldTilemap()
        {
            LayerModels = new List<LayerModel>();
        }
    }
}
