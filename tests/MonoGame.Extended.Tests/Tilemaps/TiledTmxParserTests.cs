using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tests.Fixtures;
using MonoGame.Extended.Tilemaps;
using MonoGame.Extended.Tilemaps.Parsers;
using MonoGame.Extended.Tilemaps.Tiled;
using Xunit;

namespace MonoGame.Extended.Tests.Tilemaps;

public class TiledTmxParserTests : IClassFixture<GraphicsTestFixture>
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly TiledTmxParser _parser;

    public TiledTmxParserTests(GraphicsTestFixture fixture)
    {
        _graphicsDevice = fixture.GraphicsDevice;
        _parser = new TiledTmxParser();
    }

    [Fact]
    public void Parser_ImplementsITilemapParser()
    {
        Assert.IsAssignableFrom<ITilemapParser>(_parser);
    }

    [Fact]
    public void Parser_SupportedExtensions_ContainsTmx()
    {
        Assert.Contains(".tmx", _parser.SupportedExtensions);
    }

    [Fact]
    public void ParseFromFile_WithNullPath_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _parser.ParseFromFile(null, _graphicsDevice));
    }

    [Fact]
    public void ParseFromFile_WithNullGraphicsDevice_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _parser.ParseFromFile("test.tmx", null));
    }

    [Fact]
    public void ParseFromFile_WithNonExistentFile_ThrowsFileNotFoundException()
    {
        Assert.Throws<FileNotFoundException>(() =>
            _parser.ParseFromFile("nonexistent.tmx", _graphicsDevice));
    }

    [Fact]
    public void ParseFromStream_WithNullStream_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _parser.ParseFromStream(null, _graphicsDevice, null));
    }

    [Fact]
    public void ParseFromStream_WithNullGraphicsDevice_ThrowsArgumentNullException()
    {
        using var stream = new MemoryStream();
        Assert.Throws<ArgumentNullException>(() =>
            _parser.ParseFromStream(stream, null, null));
    }

    [Fact]
    public void ParseFromStream_WithInvalidXml_ThrowsTilemapParseException()
    {
        using var stream = new MemoryStream();
        using var writer = new StreamWriter(stream);
        writer.Write("invalid xml");
        writer.Flush();
        stream.Position = 0;

        Assert.Throws<TilemapParseException>(() =>
            _parser.ParseFromStream(stream, _graphicsDevice, null));
    }

    [Fact]
    public void Parse_SimpleCsvMap_CreatesValidTilemap()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-tileset-csv.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);

        // Assert
        Assert.NotNull(tilemap);
        Assert.Equal(3, tilemap.Width);
        Assert.Equal(3, tilemap.Height);
        Assert.Equal(32, tilemap.TileWidth);
        Assert.Equal(32, tilemap.TileHeight);
        Assert.Equal(TilemapOrientation.Orthogonal, tilemap.Orientation);
    }

    [Fact]
    public void Parse_SimpleCsvMap_LoadsTileset()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-tileset-csv.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);

        // Assert
        Assert.NotNull(tilemap.Tilesets);
        Assert.Single(tilemap.Tilesets);

        var tileset = tilemap.Tilesets[0];
        Assert.Equal("test-tileset", tileset.Name);
        Assert.Equal(1, tileset.FirstGlobalId);
        Assert.Equal(32, tileset.TileWidth);
        Assert.Equal(32, tileset.TileHeight);
        Assert.Equal(2, tileset.Spacing);
        Assert.Equal(2, tileset.Margin);
    }

    [Fact]
    public void Parse_SimpleCsvMap_LoadsTileLayer()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-tileset-csv.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);

        // Assert
        Assert.NotNull(tilemap.Layers);
        Assert.Single(tilemap.Layers);

        var layer = tilemap.Layers[0];
        Assert.IsType<TilemapTileLayer>(layer);
        Assert.Equal("Tile Layer 1", layer.Name);

        var tileLayer = (TilemapTileLayer)layer;
        Assert.Equal(3, tileLayer.Width);
        Assert.Equal(3, tileLayer.Height);
    }

    [Fact]
    public void Parse_SimpleCsvMap_LoadsTileData()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-tileset-csv.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);
        var tileLayer = (TilemapTileLayer)tilemap.Layers[0];

        // Assert - check first row
        var tile00 = tileLayer.GetTile(0, 0);
        Assert.NotNull(tile00);
        Assert.Equal(1, tile00.Value.GlobalId);

        var tile10 = tileLayer.GetTile(1, 0);
        Assert.NotNull(tile10);
        Assert.Equal(2, tile10.Value.GlobalId);

        var tile20 = tileLayer.GetTile(2, 0);
        Assert.NotNull(tile20);
        Assert.Equal(3, tile20.Value.GlobalId);
    }

    [Fact]
    public void Parse_ObjectLayerMap_LoadsObjects()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-object-layer.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);

        // Assert
        Assert.NotNull(tilemap.Layers);
        Assert.Single(tilemap.Layers);

        var layer = tilemap.Layers[0];
        Assert.IsType<TilemapObjectLayer>(layer);

        var objectLayer = (TilemapObjectLayer)layer;
        Assert.Equal("Object Layer 1", objectLayer.Name);
        Assert.Equal(6, objectLayer.Objects.Count);
    }

    [Fact]
    public void Parse_ObjectLayerMap_LoadsEllipseObject()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-object-layer.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);
        var objectLayer = (TilemapObjectLayer)tilemap.Layers[0];

        // Assert
        var ellipse = objectLayer.Objects[0];
        Assert.IsType<TilemapEllipseObject>(ellipse);
        Assert.Equal(1, ellipse.Id);
        Assert.Equal(new Vector2(131.345f, 65.234f), ellipse.Position);
        Assert.Equal(new Vector2(311.111f, 311.232f), ((TilemapEllipseObject)ellipse).Size);
    }

    [Fact]
    public void Parse_ObjectLayerMap_LoadsPolygonObject()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-object-layer.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);
        var objectLayer = (TilemapObjectLayer)tilemap.Layers[0];

        // Assert
        var polygon = objectLayer.Objects[3];
        Assert.IsType<TilemapPolygonObject>(polygon);
        Assert.Equal("polygon", polygon.Name);

        var polygonObj = (TilemapPolygonObject)polygon;
        Assert.Equal(5, polygonObj.Points.Length);
        Assert.Equal(new Vector2(0, 0), polygonObj.Points[0]);
        Assert.Equal(new Vector2(180, 90), polygonObj.Points[1]);
    }

    [Fact]
    public void Parse_ObjectLayerMap_LoadsPolylineObject()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-object-layer.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);
        var objectLayer = (TilemapObjectLayer)tilemap.Layers[0];

        // Assert
        var polyline = objectLayer.Objects[4];
        Assert.IsType<TilemapPolylineObject>(polyline);

        var polylineObj = (TilemapPolylineObject)polyline;
        Assert.Equal(4, polylineObj.Points.Length);
        Assert.Equal(new Vector2(0, 0), polylineObj.Points[0]);
    }

    [Fact]
    public void Parse_ObjectLayerMap_LoadsObjectProperties()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "test-object-layer.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);
        var objectLayer = (TilemapObjectLayer)tilemap.Layers[0];

        // Assert
        var ellipse = objectLayer.Objects[0];
        Assert.NotNull(ellipse.Properties);
        Assert.True(ellipse.Properties.TryGetValue("shape", out var shapeValue));
        Assert.Equal("circle", shapeValue.AsString());
    }

    [Fact]
    public void Parse_IsometricMap_SetsCorrectOrientation()
    {
        // Arrange
        string testDataPath = GetTestDataPath();
        string tmxPath = Path.Combine(testDataPath, "isometric.tmx");

        // Act
        var tilemap = _parser.ParseFromFile(tmxPath, _graphicsDevice);

        // Assert
        Assert.Equal(TilemapOrientation.Isometric, tilemap.Orientation);
    }

    private string GetTestDataPath()
    {
        // The test data is in the MonoGame.Extended.Content.Pipeline.Tests project
        // We need to navigate from the current test assembly location to find it
        var currentDir = Directory.GetCurrentDirectory();

        // Try to find the solution root by looking for the .sln file
        var searchDir = new DirectoryInfo(currentDir);
        while (searchDir != null && !File.Exists(Path.Combine(searchDir.FullName, "MonoGame.Extended.sln")))
        {
            searchDir = searchDir.Parent;
        }

        if (searchDir == null)
        {
            throw new DirectoryNotFoundException("Could not find solution root directory");
        }

        var testDataPath = Path.Combine(searchDir.FullName, "tests",
            "MonoGame.Extended.Content.Pipeline.Tests", "TestData");

        if (!Directory.Exists(testDataPath))
        {
            throw new DirectoryNotFoundException($"Test data directory not found: {testDataPath}");
        }

        return testDataPath;
    }
}
