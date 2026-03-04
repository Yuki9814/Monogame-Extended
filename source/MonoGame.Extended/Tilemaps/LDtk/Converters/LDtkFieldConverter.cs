using System;
using System.Globalization;
using System.Text.Json;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Tilemaps.Parsers;

namespace MonoGame.Extended.Tilemaps.LDtk.Converters;

/// <summary>
/// Converts LDtk field instances to tilemap properties.
/// </summary>
internal static class LDtkFieldConverter
{
    /// <summary>
    /// Converts LDtk field instances to TilemapProperties.
    /// </summary>
    /// <param name="fieldInstances">The LDtk field instances.</param>
    /// <param name="targetProperties">The target TilemapProperties collection.</param>
    public static void Convert(LDtkFieldInstance[] fieldInstances, TilemapProperties targetProperties)
    {
        if (fieldInstances == null || fieldInstances.Length == 0)
            return;

        foreach (LDtkFieldInstance field in fieldInstances)
        {
            if (string.IsNullOrEmpty(field.Identifier))
                continue;

            ConvertField(field, targetProperties);
        }
    }

    private static void ConvertField(LDtkFieldInstance field, TilemapProperties targetProperties)
    {
        if (!field.Value.HasValue)
        {
            targetProperties.SetString(field.Identifier, string.Empty);
            return;
        }

        JsonElement jsonValue = field.Value.Value;

        try
        {
            switch (field.Type)
            {
                case "Int":
                    if (jsonValue.ValueKind == JsonValueKind.Number && jsonValue.TryGetInt32(out int intValue))
                    {
                        targetProperties.SetInt(field.Identifier, intValue);
                    }
                    else
                    {
                        throw new FormatException($"Invalid Int value");
                    }
                    break;

                case "Float":
                    if (jsonValue.ValueKind == JsonValueKind.Number && jsonValue.TryGetSingle(out float floatValue))
                    {
                        targetProperties.SetFloat(field.Identifier, floatValue);
                    }
                    else
                    {
                        throw new FormatException($"Invalid Float value");
                    }
                    break;

                case "Bool":
                    if (jsonValue.ValueKind == JsonValueKind.True || jsonValue.ValueKind == JsonValueKind.False)
                    {
                        targetProperties.SetBool(field.Identifier, jsonValue.GetBoolean());
                    }
                    else
                    {
                        throw new FormatException($"Invalid Bool value");
                    }
                    break;

                case "String":
                case "Text":
                case "Multilines":
                    if (jsonValue.ValueKind == JsonValueKind.String)
                    {
                        targetProperties.SetString(field.Identifier, jsonValue.GetString() ?? string.Empty);
                    }
                    else
                    {
                        throw new FormatException($"Invalid String value");
                    }
                    break;

                case "Color":
                    if (jsonValue.ValueKind == JsonValueKind.String)
                    {
                        string colorString = jsonValue.GetString();
                        Color color = LDtkColorParser.ParseColor(colorString);
                        targetProperties.SetColor(field.Identifier, color);
                    }
                    else
                    {
                        throw new FormatException($"Invalid Color value");
                    }
                    break;

                case "FilePath":
                    if (jsonValue.ValueKind == JsonValueKind.String)
                    {
                        targetProperties.SetString(field.Identifier, jsonValue.GetString() ?? string.Empty);
                    }
                    else
                    {
                        throw new FormatException($"Invalid FilePath value");
                    }
                    break;

                case "Point":
                    targetProperties.SetString(field.Identifier, jsonValue.GetRawText());
                    break;

                case "EntityRef":
                    if (jsonValue.ValueKind == JsonValueKind.Object)
                    {
                        if (jsonValue.TryGetProperty("entityIid", out JsonElement iidElement))
                        {
                            string iid = iidElement.GetString() ?? string.Empty;
                            targetProperties.SetString(field.Identifier, iid);
                        }
                        else
                        {
                            targetProperties.SetString(field.Identifier, string.Empty);
                        }
                    }
                    else
                    {
                        targetProperties.SetString(field.Identifier, string.Empty);
                    }
                    break;

                default:
                    if (field.Type.StartsWith("Array<") || field.Type.StartsWith("LocalEnum."))
                    {
                        targetProperties.SetString(field.Identifier, jsonValue.GetRawText());
                    }
                    else
                    {
                        targetProperties.SetString(field.Identifier, jsonValue.GetRawText());
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            throw new TilemapParseException(
                $"Failed to convert field '{field.Identifier}' of type '{field.Type}': {ex.Message}", ex);
        }
    }
}
