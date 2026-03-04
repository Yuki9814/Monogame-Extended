using System;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Tilemaps;

namespace MonoGame.Extended.Tests;

public sealed class TilemapPropertyValueTests
{
    #region Factory Method Tests

    [Fact]
    public void CreateString_StoresCorrectTypeAndValue()
    {
        var value = TilemapPropertyValue.CreateString("test");

        Assert.Equal(TilemapPropertyType.String, value.Type);
        Assert.Equal("test", value.AsString());
    }

    [Fact]
    public void CreateInt_StoresCorrectTypeAndValue()
    {
        var value = TilemapPropertyValue.CreateInt(42);

        Assert.Equal(TilemapPropertyType.Int, value.Type);
        Assert.Equal(42, value.AsInt());
    }

    [Fact]
    public void CreateFloat_StoresCorrectTypeAndValue()
    {
        var value = TilemapPropertyValue.CreateFloat(3.14f);

        Assert.Equal(TilemapPropertyType.Float, value.Type);
        Assert.Equal(3.14f, value.AsFloat());
    }

    [Fact]
    public void CreateBool_StoresCorrectTypeAndValue()
    {
        var value = TilemapPropertyValue.CreateBool(true);

        Assert.Equal(TilemapPropertyType.Bool, value.Type);
        Assert.True(value.AsBool());
    }

    [Fact]
    public void CreateColor_StoresCorrectTypeAndValue()
    {
        var value = TilemapPropertyValue.CreateColor(Color.Red);

        Assert.Equal(TilemapPropertyType.Color, value.Type);
        Assert.Equal(Color.Red, value.AsColor());
    }

    [Fact]
    public void CreateFile_StoresCorrectTypeAndValue()
    {
        var value = TilemapPropertyValue.CreateFile("path/to/file.png");

        Assert.Equal(TilemapPropertyType.File, value.Type);
        Assert.Equal("path/to/file.png", value.AsFile());
    }

    [Fact]
    public void CreateObject_StoresCorrectTypeAndValue()
    {
        var value = TilemapPropertyValue.CreateObject(123);

        Assert.Equal(TilemapPropertyType.Object, value.Type);
        Assert.Equal(123, value.AsObject());
    }

    #endregion

    #region AsString Tests

    [Fact]
    public void AsString_WithStringType_ReturnsValue()
    {
        var value = TilemapPropertyValue.CreateString("test");
        var result = value.AsString();
        Assert.Equal("test", result);
    }

    [Theory]
    [InlineData(TilemapPropertyType.Int)]
    [InlineData(TilemapPropertyType.Float)]
    [InlineData(TilemapPropertyType.Bool)]
    [InlineData(TilemapPropertyType.Color)]
    [InlineData(TilemapPropertyType.File)]
    [InlineData(TilemapPropertyType.Object)]
    public void AsString_WithWrongType_ThrowsInvalidOperationException(TilemapPropertyType type)
    {
        var value = CreateValueOfType(type);
        Assert.Throws<InvalidOperationException>(() => value.AsString());
    }

    #endregion

    #region AsInt Tests

    [Fact]
    public void AsInt_WithIntType_ReturnsValue()
    {
        var value = TilemapPropertyValue.CreateInt(42);
        var result = value.AsInt();
        Assert.Equal(42, result);
    }

    [Theory]
    [InlineData(TilemapPropertyType.String)]
    [InlineData(TilemapPropertyType.Float)]
    [InlineData(TilemapPropertyType.Bool)]
    [InlineData(TilemapPropertyType.Color)]
    [InlineData(TilemapPropertyType.File)]
    [InlineData(TilemapPropertyType.Object)]
    public void AsInt_WithWrongType_ThrowsInvalidOperationException(TilemapPropertyType type)
    {
        var value = CreateValueOfType(type);
        Assert.Throws<InvalidOperationException>(() => value.AsInt());
    }

    #endregion

    #region AsFloat Tests

    [Fact]
    public void AsFloat_WithFloatType_ReturnsValue()
    {
        var value = TilemapPropertyValue.CreateFloat(3.14f);
        var result = value.AsFloat();
        Assert.Equal(3.14f, result);
    }

    [Theory]
    [InlineData(TilemapPropertyType.String)]
    [InlineData(TilemapPropertyType.Int)]
    [InlineData(TilemapPropertyType.Bool)]
    [InlineData(TilemapPropertyType.Color)]
    [InlineData(TilemapPropertyType.File)]
    [InlineData(TilemapPropertyType.Object)]
    public void AsFloat_WithWrongType_ThrowsInvalidOperationException(TilemapPropertyType type)
    {
        var value = CreateValueOfType(type);
        Assert.Throws<InvalidOperationException>(() => value.AsFloat());
    }

    #endregion

    #region AsBool Tests

    [Fact]
    public void AsBool_WithBoolType_ReturnsValue()
    {
        var value = TilemapPropertyValue.CreateBool(true);
        var result = value.AsBool();
        Assert.True(result);
    }

    [Theory]
    [InlineData(TilemapPropertyType.String)]
    [InlineData(TilemapPropertyType.Int)]
    [InlineData(TilemapPropertyType.Float)]
    [InlineData(TilemapPropertyType.Color)]
    [InlineData(TilemapPropertyType.File)]
    [InlineData(TilemapPropertyType.Object)]
    public void AsBool_WithWrongType_ThrowsInvalidOperationException(TilemapPropertyType type)
    {
        var value = CreateValueOfType(type);
        Assert.Throws<InvalidOperationException>(() => value.AsBool());
    }

    #endregion

    #region AsColor Tests

    [Fact]
    public void AsColor_WithColorType_ReturnsValue()
    {
        var value = TilemapPropertyValue.CreateColor(Color.Red);
        var result = value.AsColor();
        Assert.Equal(Color.Red, result);
    }

    [Theory]
    [InlineData(TilemapPropertyType.String)]
    [InlineData(TilemapPropertyType.Int)]
    [InlineData(TilemapPropertyType.Float)]
    [InlineData(TilemapPropertyType.Bool)]
    [InlineData(TilemapPropertyType.File)]
    [InlineData(TilemapPropertyType.Object)]
    public void AsColor_WithWrongType_ThrowsInvalidOperationException(TilemapPropertyType type)
    {
        var value = CreateValueOfType(type);
        Assert.Throws<InvalidOperationException>(() => value.AsColor());
    }

    #endregion

    #region AsFile Tests

    [Fact]
    public void AsFile_WithFileType_ReturnsValue()
    {
        var value = TilemapPropertyValue.CreateFile("image.png");
        var result = value.AsFile();
        Assert.Equal("image.png", result);
    }

    [Theory]
    [InlineData(TilemapPropertyType.String)]
    [InlineData(TilemapPropertyType.Int)]
    [InlineData(TilemapPropertyType.Float)]
    [InlineData(TilemapPropertyType.Bool)]
    [InlineData(TilemapPropertyType.Color)]
    [InlineData(TilemapPropertyType.Object)]
    public void AsFile_WithWrongType_ThrowsInvalidOperationException(TilemapPropertyType type)
    {
        var value = CreateValueOfType(type);
        Assert.Throws<InvalidOperationException>(() => value.AsFile());
    }

    #endregion

    #region AsObject Tests

    [Fact]
    public void AsObject_WithObjectType_ReturnsValue()
    {
        var value = TilemapPropertyValue.CreateObject(123);
        var result = value.AsObject();
        Assert.Equal(123, result);
    }

    [Theory]
    [InlineData(TilemapPropertyType.String)]
    [InlineData(TilemapPropertyType.Int)]
    [InlineData(TilemapPropertyType.Float)]
    [InlineData(TilemapPropertyType.Bool)]
    [InlineData(TilemapPropertyType.Color)]
    [InlineData(TilemapPropertyType.File)]
    public void AsObject_WithWrongType_ThrowsInvalidOperationException(TilemapPropertyType type)
    {
        var value = CreateValueOfType(type);
        Assert.Throws<InvalidOperationException>(() => value.AsObject());
    }

    #endregion

    #region Helper Methods

    private static TilemapPropertyValue CreateValueOfType(TilemapPropertyType type)
    {
        return type switch
        {
            TilemapPropertyType.String => TilemapPropertyValue.CreateString("test"),
            TilemapPropertyType.Int => TilemapPropertyValue.CreateInt(42),
            TilemapPropertyType.Float => TilemapPropertyValue.CreateFloat(3.14f),
            TilemapPropertyType.Bool => TilemapPropertyValue.CreateBool(true),
            TilemapPropertyType.Color => TilemapPropertyValue.CreateColor(Color.Red),
            TilemapPropertyType.File => TilemapPropertyValue.CreateFile("image.png"),
            TilemapPropertyType.Object => TilemapPropertyValue.CreateObject(123),
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }

    #endregion
}
