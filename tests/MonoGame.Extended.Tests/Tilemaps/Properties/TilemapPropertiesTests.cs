using System.ComponentModel;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Tilemaps;

namespace MonoGame.Extended.Tests;

public class TilemapPropertiesTests
{
    #region Indexer and Basic Operations

    [Fact]
    public void Indexer_SetAndGet_WorksCorrectly()
    {
        var properties = new TilemapProperties();
        var value = TilemapPropertyValue.CreateString("test");

        properties["key"] = value;
        var result = properties["key"];

        Assert.Equal(value, result);
    }

    [Fact]
    public void OverwritingProperty_UpdtesValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateInt(10);
        properties["key"] = TilemapPropertyValue.CreateInt(20);

        var result = properties.GetInt("key");

        Assert.Equal(20, result);
    }

    [Fact]
    public void OvewrittingProperty_CanChangeType()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateInt(42);
        properties["key"] = TilemapPropertyValue.CreateString("changed");

        var result = properties.GetString("key");
        Assert.Equal("changed", result);
    }

    [Fact]
    public void Count_ReturnsCorrectNumberOfProperties()
    {
        var properties = new TilemapProperties();

        Assert.Equal(0, properties.Count);

        properties["key1"] = TilemapPropertyValue.CreateString("value1");
        Assert.Equal(1, properties.Count);

        properties["key2"] = TilemapPropertyValue.CreateInt(42);
        Assert.Equal(2, properties.Count);
    }

    [Fact]
    public void TryGetValue_WithExistingKey_ReturnsTrue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateString("value");

        var result = properties.TryGetValue("key", out var value);

        Assert.True(result);
        Assert.Equal(TilemapPropertyType.String, value.Type);
        Assert.Equal("value", value.AsString());
    }

    [Fact]
    public void TryGetValue_WithNonExstingKey_ReturnsFalse()
    {
        var properties = new TilemapProperties();
        var result = properties.TryGetValue("key", out _);
        Assert.False(result);
    }

    #endregion

    #region GetString Tests

    [Fact]
    public void GetString_WithExistingStringProperty_ReturnsValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateString("test");

        var result = properties.GetString("key");

        Assert.Equal("test", result);
    }

    [Fact]
    public void GetString_WithNonExistingKey_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        var result = properties.GetString("key");
        Assert.Empty(result);
    }

    [Fact]
    public void GetString_WithWrongType_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateInt(42);

        var result = properties.GetString("key", "default");

        Assert.Equal("default", result);
    }

    #endregion

    #region GetInt Tests

    [Fact]
    public void GetInt_WithExistingIntProperty_ReturnsValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateInt(42);

        var result = properties.GetInt("key");

        Assert.Equal(42, result);
    }

    [Fact]
    public void GetInt_WithNonExistingKey_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        var result = properties.GetInt("key");
        Assert.Equal(0, result);
    }

    [Fact]
    public void GetInt_WithCustomDefault_ReturnsCustomDefault()
    {
        var properties = new TilemapProperties();
        var result = properties.GetInt("key", 42);
        Assert.Equal(42, result);
    }

    [Fact]
    public void GetInt_WithWrongType_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateString("test");

        var result = properties.GetInt("key", 42);
        Assert.Equal(42, result);
    }

    #endregion

    #region GetFloat Tests

    [Fact]
    public void GetFloat_WithExistingFloatProperty_ReturnsValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateFloat(3.14f);

        var result = properties.GetFloat("key");

        Assert.Equal(3.14f, result);
    }

    [Fact]
    public void GetFloat_WithNonExistingKey_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        var result = properties.GetFloat("key");
        Assert.Equal(0.0f, result);
    }

    [Fact]
    public void GetFloat_WithCustomDefault_ReturnsCustomDefault()
    {
        var properties = new TilemapProperties();
        var result = properties.GetFloat("key", 3.14f);
        Assert.Equal(3.14f, result);
    }

    [Fact]
    public void GetFloat_WithWrongType_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateString("test");

        var result = properties.GetFloat("key", 3.14f);
        Assert.Equal(3.14f, result);
    }

    #endregion

    #region GetBool Tests

    [Fact]
    public void GetBool_WithExistingBoolProperty_ReturnsValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateBool(true);

        var result = properties.GetBool("key");

        Assert.True(result);
    }

    [Fact]
    public void GetBool_WithNonExistingKey_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        var result = properties.GetBool("key");
        Assert.False(result);
    }

    [Fact]
    public void GetBool_WithCustomDefault_ReturnsCustomDefault()
    {
        var properties = new TilemapProperties();
        var result = properties.GetBool("key", true);
        Assert.True(result);
    }

    [Fact]
    public void GetBool_WithWrongType_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateString("test");

        var result = properties.GetBool("key", true);
        Assert.True(result);
    }

    #endregion

    #region GetColor Tests

    [Fact]
    public void GetColor_WithExistingColorProperty_ReturnsValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateColor(Color.Red);

        var result = properties.GetColor("key");

        Assert.Equal(Color.Red, result);
    }

    [Fact]
    public void GetColor_WithNonExistingKey_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        var result = properties.GetColor("key");
        Assert.Equal(Color.White, result);
    }

    [Fact]
    public void GetColor_WithCustomDefault_ReturnsCustomDefault()
    {
        var properties = new TilemapProperties();
        var result = properties.GetColor("key", Color.Orange);
        Assert.Equal(Color.Orange, result);
    }

    [Fact]
    public void GetColor_WithWrongType_ReturnsDefaultValue()
    {
        var properties = new TilemapProperties();
        properties["key"] = TilemapPropertyValue.CreateString("test");

        var result = properties.GetColor("key", Color.Orange);
        Assert.Equal(Color.Orange, result);
    }

    #endregion

    #region Enumeration Tests

    [Fact]
    public void GetEnumerator_CanIterateProperties()
    {
        var properties = new TilemapProperties();
        properties["key1"] = TilemapPropertyValue.CreateString("test");
        properties["key2"] = TilemapPropertyValue.CreateInt(42);
        properties["key3"] = TilemapPropertyValue.CreateBool(true);

        var list = properties.ToList();

        Assert.Equal(3, list.Count);
        Assert.Contains(list, kvp => kvp.Key == "key1" && kvp.Value.Type == TilemapPropertyType.String);
        Assert.Contains(list, kvp => kvp.Key == "key2" && kvp.Value.Type == TilemapPropertyType.Int);
        Assert.Contains(list, kvp => kvp.Key == "key3" && kvp.Value.Type == TilemapPropertyType.Bool);
    }

    [Fact]
    public void GetEnumerator_WithEmptyCollection_ReturnsEmpty()
    {
        var properties = new TilemapProperties();
        var list = properties.ToList();
        Assert.Empty(list);
    }

    #endregion


}
