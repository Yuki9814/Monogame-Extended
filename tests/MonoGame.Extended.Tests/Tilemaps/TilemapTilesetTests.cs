using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tests.Fixtures;
using MonoGame.Extended.Tilemaps;

namespace MonoGame.Extended.Tests
{
    [Collection("GraphicsTest")]
    public sealed class TilemapTilesetTests
    {
        private readonly GraphicsTestFixture _graphicsFixture;

        public TilemapTilesetTests(GraphicsTestFixture graphicsTestFixture)
        {
            _graphicsFixture = graphicsTestFixture;
        }

        [Fact]
        public void Constructor_SetsProperties()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("TestTileset", texture, 32, 32, 100, 10);

                Assert.Equal("TestTileset", tileset.Name);
                Assert.Equal(texture, tileset.Texture);
                Assert.Equal(32, tileset.TileWidth);
                Assert.Equal(32, tileset.TileHeight);
                Assert.Equal(100, tileset.TileCount);
                Assert.Equal(10, tileset.Columns);
                Assert.NotNull(tileset.Properties);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void TileOffset_DefaultsToZero()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);

                var offset = tileset.TileOffset;

                Assert.Equal(Vector2.Zero, offset);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void TileOffset_CanBeSet()
        {
            var texture = _graphicsFixture.CreatePixelTexture();
            try
            {
                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);
                var offset = new Vector2(4, 4);


                tileset.TileOffset = offset;


                Assert.Equal(offset, tileset.TileOffset);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void GetSourceRectangle_ForFirstTile_ReturnsTopLeft()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {

                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);

                // Act
                var rect = tileset.GetTileRegion(0);

                // Assert
                Assert.Equal(0, rect.X);
                Assert.Equal(0, rect.Y);
                Assert.Equal(32, rect.Width);
                Assert.Equal(32, rect.Height);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Theory]
        [InlineData(0, 0, 0)]      // First tile
        [InlineData(1, 32, 0)]     // Second tile (column 1)
        [InlineData(9, 288, 0)]    // Last tile in first row (column 9)
        [InlineData(10, 0, 32)]    // First tile in second row
        [InlineData(11, 32, 32)]   // Second tile in second row
        [InlineData(25, 160, 64)]  // Tile at column 5, row 2
        public void GetSourceRectangle_CalculatesCorrectPosition(int localId, int expectedX, int expectedY)
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);

                var rect = tileset.GetTileRegion(localId);

                Assert.Equal(expectedX, rect.X);
                Assert.Equal(expectedY, rect.Y);
                Assert.Equal(32, rect.Width);
                Assert.Equal(32, rect.Height);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void GetSourceRectangle_WithDifferentTileSize_CalculatesCorrectly()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("Test", texture, 16, 24, 100, 8);

                var rect = tileset.GetTileRegion(10); // Column 2, Row 1

                Assert.Equal(32, rect.X);   // 2 * 16
                Assert.Equal(24, rect.Y);   // 1 * 24
                Assert.Equal(16, rect.Width);
                Assert.Equal(24, rect.Height);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void GetTileData_WithNoData_ReturnsNull()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);

                var data = tileset.GetTileData(5);

                Assert.Null(data);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void AddTileData_AndGetTileData_ReturnsData()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);
                var tileData = new TilemapTileData(5);
                tileData.Class = "Water";

                tileset.AddTileData(tileData);
                var retrieved = tileset.GetTileData(5);

                Assert.NotNull(retrieved);
                Assert.Equal(5, retrieved.LocalId);
                Assert.Equal("Water", retrieved.Class);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void AddTileData_WithMultipleTiles_CanRetrieveEach()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);
                var data1 = new TilemapTileData(1) { Class = "Grass" };
                var data2 = new TilemapTileData(2) { Class = "Stone" };
                var data3 = new TilemapTileData(3) { Class = "Water" };

                tileset.AddTileData(data1);
                tileset.AddTileData(data2);
                tileset.AddTileData(data3);

                Assert.Equal("Grass", tileset.GetTileData(1)?.Class);
                Assert.Equal("Stone", tileset.GetTileData(2)?.Class);
                Assert.Equal("Water", tileset.GetTileData(3)?.Class);
                Assert.Null(tileset.GetTileData(4));
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void AddTileData_WithSameLocalId_OverwritesPrevious()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);
                var data1 = new TilemapTileData(5) { Class = "Old" };
                var data2 = new TilemapTileData(5) { Class = "New" };

                tileset.AddTileData(data1);
                tileset.AddTileData(data2);
                var retrieved = tileset.GetTileData(5);

                Assert.NotNull(retrieved);
                Assert.Equal("New", retrieved.Class);
            }
            finally
            {
                texture.Dispose();
            }
        }

        [Fact]
        public void Properties_CanStoreCustomData()
        {
            var texture = _graphicsFixture.CreatePixelTexture();

            try
            {
                var tileset = new TilemapTileset("Test", texture, 32, 32, 100, 10);

                tileset.Properties["author"] = TilemapPropertyValue.CreateString("John Doe");
                tileset.Properties["version"] = TilemapPropertyValue.CreateInt(2);

                Assert.Equal("John Doe", tileset.Properties.GetString("author"));
                Assert.Equal(2, tileset.Properties.GetInt("version"));
            }
            finally
            {
                texture.Dispose();
            }
        }
    }
}
