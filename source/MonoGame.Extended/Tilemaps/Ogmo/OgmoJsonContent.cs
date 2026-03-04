using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MonoGame.Extended.Tilemaps.Ogmo;

/// <summary>
/// Represents an Ogmo Editor 3 project file (.ogmo).
/// </summary>
internal sealed class OgmoProject
{
    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("ogmoVersion")]
    public string OgmoVersion { get; set; }

    [JsonPropertyName("levelPaths")]
    public List<string> LevelPaths { get; set; }

    [JsonPropertyName("backgroundColor")]
    public string BackgroundColor { get; set; }

    [JsonPropertyName("gridColor")]
    public string GridColor { get; set; }

    [JsonPropertyName("anglesRadians")]
    public bool AnglesRadians { get; set; }

    [JsonPropertyName("directoryDepth")]
    public int DirectoryDepth { get; set; }

    [JsonPropertyName("layerGridDefaultSize")]
    public OgmoVector2 LayerGridDefaultSize { get; set; }

    [JsonPropertyName("levelDefaultSize")]
    public OgmoVector2 LevelDefaultSize { get; set; }

    [JsonPropertyName("levelMinSize")]
    public OgmoVector2 LevelMinSize { get; set; }

    [JsonPropertyName("levelMaxSize")]
    public OgmoVector2 LevelMaxSize { get; set; }

    [JsonPropertyName("levelValues")]
    public List<OgmoValueTemplate> LevelValues { get; set; }

    [JsonPropertyName("defaultExportMode")]
    public string DefaultExportMode { get; set; }

    [JsonPropertyName("compactExport")]
    public bool CompactExport { get; set; }

    [JsonPropertyName("entityTags")]
    public List<string> EntityTags { get; set; }

    [JsonPropertyName("layers")]
    public List<OgmoLayerTemplate> Layers { get; set; }

    [JsonPropertyName("entities")]
    public List<OgmoEntityTemplate> Entities { get; set; }

    [JsonPropertyName("tilesets")]
    public List<OgmoTilesetTemplate> Tilesets { get; set; }
}

/// <summary>
/// Represents a 2D vector in Ogmo project/level files.
/// </summary>
internal sealed class OgmoVector2
{
    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }
}

/// <summary>
/// Represents a custom value template in an Ogmo project.
/// </summary>
internal sealed class OgmoValueTemplate
{
    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("definition")]
    public string Definition { get; set; }

    [JsonPropertyName("defaults")]
    public object Defaults { get; set; }

    [JsonPropertyName("bounded")]
    public bool Bounded { get; set; }

    [JsonPropertyName("min")]
    public float? Min { get; set; }

    [JsonPropertyName("max")]
    public float? Max { get; set; }

    [JsonPropertyName("maxLength")]
    public int? MaxLength { get; set; }

    [JsonPropertyName("trimWhitespace")]
    public bool TrimWhitespace { get; set; }

    [JsonPropertyName("choices")]
    public List<string> Choices { get; set; }

    [JsonPropertyName("includeAlpha")]
    public bool IncludeAlpha { get; set; }
}

/// <summary>
/// Represents a layer template in an Ogmo project.
/// </summary>
internal sealed class OgmoLayerTemplate
{
    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("definition")]
    public string Definition { get; set; }

    [JsonPropertyName("gridSize")]
    public OgmoVector2 GridSize { get; set; }

    [JsonPropertyName("exportID")]
    public string ExportID { get; set; }

    [JsonPropertyName("exportMode")]
    public int ExportMode { get; set; }

    [JsonPropertyName("arrayMode")]
    public int ArrayMode { get; set; }

    [JsonPropertyName("defaultTileset")]
    public string DefaultTileset { get; set; }

    [JsonPropertyName("legend")]
    public Dictionary<string, string> Legend { get; set; }

    [JsonPropertyName("requiredTags")]
    public List<string> RequiredTags { get; set; }

    [JsonPropertyName("excludedTags")]
    public List<string> ExcludedTags { get; set; }

    [JsonPropertyName("folder")]
    public string Folder { get; set; }

    [JsonPropertyName("includeImageSequence")]
    public bool IncludeImageSequence { get; set; }

    [JsonPropertyName("scaleable")]
    public bool Scaleable { get; set; }

    [JsonPropertyName("rotatable")]
    public bool Rotatable { get; set; }

    [JsonPropertyName("values")]
    public List<OgmoValueTemplate> Values { get; set; }
}

/// <summary>
/// Represents an entity template in an Ogmo project.
/// </summary>
internal sealed class OgmoEntityTemplate
{
    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("exportID")]
    public string ExportID { get; set; }

    [JsonPropertyName("limit")]
    public int Limit { get; set; }

    [JsonPropertyName("size")]
    public OgmoVector2 Size { get; set; }

    [JsonPropertyName("origin")]
    public OgmoVector2 Origin { get; set; }

    [JsonPropertyName("originAnchored")]
    public bool OriginAnchored { get; set; }

    [JsonPropertyName("shape")]
    public OgmoShape Shape { get; set; }

    [JsonPropertyName("color")]
    public string Color { get; set; }

    [JsonPropertyName("tileX")]
    public bool TileX { get; set; }

    [JsonPropertyName("tileY")]
    public bool TileY { get; set; }

    [JsonPropertyName("tileSize")]
    public OgmoVector2 TileSize { get; set; }

    [JsonPropertyName("resizeableX")]
    public bool ResizeableX { get; set; }

    [JsonPropertyName("resizeableY")]
    public bool ResizeableY { get; set; }

    [JsonPropertyName("rotatable")]
    public bool Rotatable { get; set; }

    [JsonPropertyName("rotationDegrees")]
    public float RotationDegrees { get; set; }

    [JsonPropertyName("canFlipX")]
    public bool CanFlipX { get; set; }

    [JsonPropertyName("canFlipY")]
    public bool CanFlipY { get; set; }

    [JsonPropertyName("canSetColor")]
    public bool CanSetColor { get; set; }

    [JsonPropertyName("hasNodes")]
    public bool HasNodes { get; set; }

    [JsonPropertyName("nodeLimit")]
    public int NodeLimit { get; set; }

    [JsonPropertyName("nodeDisplay")]
    public int NodeDisplay { get; set; }

    [JsonPropertyName("nodeGhost")]
    public bool NodeGhost { get; set; }

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; }

    [JsonPropertyName("values")]
    public List<OgmoValueTemplate> Values { get; set; }

    [JsonPropertyName("texture")]
    public string Texture { get; set; }

    [JsonPropertyName("textureImage")]
    public string TextureImage { get; set; }
}

/// <summary>
/// Represents an entity shape definition.
/// </summary>
internal sealed class OgmoShape
{
    [JsonPropertyName("label")]
    public string Label { get; set; }

    [JsonPropertyName("points")]
    public List<OgmoVector2> Points { get; set; }
}

/// <summary>
/// Represents a tileset template in an Ogmo project.
/// </summary>
internal sealed class OgmoTilesetTemplate
{
    [JsonPropertyName("label")]
    public string Label { get; set; }

    [JsonPropertyName("path")]
    public string Path { get; set; }

    [JsonPropertyName("image")]
    public string Image { get; set; }

    [JsonPropertyName("tileWidth")]
    public int TileWidth { get; set; }

    [JsonPropertyName("tileHeight")]
    public int TileHeight { get; set; }

    [JsonPropertyName("tileSeparationX")]
    public int TileSeparationX { get; set; }

    [JsonPropertyName("tileSeparationY")]
    public int TileSeparationY { get; set; }
}

/// <summary>
/// Represents an Ogmo Editor 3 level file (.json).
/// </summary>
internal sealed class OgmoLevel
{
    [JsonPropertyName("ogmoVersion")]
    public string OgmoVersion { get; set; }

    [JsonPropertyName("width")]
    public float Width { get; set; }

    [JsonPropertyName("height")]
    public float Height { get; set; }

    [JsonPropertyName("offsetX")]
    public float OffsetX { get; set; }

    [JsonPropertyName("offsetY")]
    public float OffsetY { get; set; }

    [JsonPropertyName("values")]
    public Dictionary<string, object> Values { get; set; }

    [JsonPropertyName("layers")]
    public List<OgmoLayerData> Layers { get; set; }
}

/// <summary>
/// Base class for layer data in an Ogmo level file.
/// </summary>
[JsonConverter(typeof(OgmoLayerDataConverter))]
internal class OgmoLayerData
{
    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("_eid")]
    public string ExportID { get; set; }

    [JsonPropertyName("offsetX")]
    public float OffsetX { get; set; }

    [JsonPropertyName("offsetY")]
    public float OffsetY { get; set; }

    [JsonPropertyName("gridCellWidth")]
    public int GridCellWidth { get; set; }

    [JsonPropertyName("gridCellHeight")]
    public int GridCellHeight { get; set; }

    [JsonPropertyName("gridCellsX")]
    public int GridCellsX { get; set; }

    [JsonPropertyName("gridCellsY")]
    public int GridCellsY { get; set; }
}

/// <summary>
/// Represents a tile layer in an Ogmo level file.
/// </summary>
internal sealed class OgmoTileLayerData : OgmoLayerData
{
    [JsonPropertyName("tileset")]
    public string Tileset { get; set; }

    [JsonPropertyName("data")]
    public List<int> Data { get; set; }

    [JsonPropertyName("data2D")]
    public List<List<int>> Data2D { get; set; }

    [JsonPropertyName("dataCoords")]
    public List<List<int>> DataCoords { get; set; }

    [JsonPropertyName("dataCoords2D")]
    public List<List<List<int>>> DataCoords2D { get; set; }

    [JsonPropertyName("exportMode")]
    public int ExportMode { get; set; }

    [JsonPropertyName("arrayMode")]
    public int ArrayMode { get; set; }
}

/// <summary>
/// Represents a grid layer in an Ogmo level file.
/// </summary>
internal sealed class OgmoGridLayerData : OgmoLayerData
{
    [JsonPropertyName("grid")]
    public List<string> Grid { get; set; }

    [JsonPropertyName("grid2D")]
    public List<List<string>> Grid2D { get; set; }

    [JsonPropertyName("arrayMode")]
    public int ArrayMode { get; set; }
}

/// <summary>
/// Represents an entity layer in an Ogmo level file.
/// </summary>
internal sealed class OgmoEntityLayerData : OgmoLayerData
{
    [JsonPropertyName("entities")]
    public List<OgmoEntity> Entities { get; set; }
}

/// <summary>
/// Represents an entity instance in an Ogmo level file.
/// </summary>
internal sealed class OgmoEntity
{
    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("_eid")]
    public string ExportID { get; set; }

    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("width")]
    public float Width { get; set; }

    [JsonPropertyName("height")]
    public float Height { get; set; }

    [JsonPropertyName("originX")]
    public float OriginX { get; set; }

    [JsonPropertyName("originY")]
    public float OriginY { get; set; }

    [JsonPropertyName("rotation")]
    public float Rotation { get; set; }

    [JsonPropertyName("flippedX")]
    public bool FlippedX { get; set; }

    [JsonPropertyName("flippedY")]
    public bool FlippedY { get; set; }

    [JsonPropertyName("nodes")]
    public List<OgmoVector2> Nodes { get; set; }

    [JsonPropertyName("values")]
    public Dictionary<string, object> Values { get; set; }
}

/// <summary>
/// Represents a decal layer in an Ogmo level file.
/// </summary>
internal sealed class OgmoDecalLayerData : OgmoLayerData
{
    [JsonPropertyName("decals")]
    public List<OgmoDecal> Decals { get; set; }

    [JsonPropertyName("folder")]
    public string Folder { get; set; }
}

/// <summary>
/// Represents a decal instance in an Ogmo level file.
/// </summary>
internal sealed class OgmoDecal
{
    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("texture")]
    public string Texture { get; set; }

    [JsonPropertyName("rotation")]
    public float Rotation { get; set; }

    [JsonPropertyName("scaleX")]
    public float ScaleX { get; set; }

    [JsonPropertyName("scaleY")]
    public float ScaleY { get; set; }

    [JsonPropertyName("values")]
    public Dictionary<string, object> Values { get; set; }
}
