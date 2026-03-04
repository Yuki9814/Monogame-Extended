using System;
using Microsoft.Xna.Framework;

namespace MonoGame.Extended.Tilemaps.LDtk
{
    /// <summary>
    /// Provides color parsing utilities for LDtk format.
    /// </summary>
    internal static class LDtkColorParser
    {
        /// <summary>
        /// Parses a color string in LDtk format.
        /// </summary>
        /// <param name="colorString">The color string in "#RRGGBB" format.</param>
        /// <returns>The parsed color with full opacity.</returns>
        public static Color ParseColor(string colorString)
        {
            if (string.IsNullOrEmpty(colorString))
                return Color.Transparent;

            if (!colorString.StartsWith("#"))
                return Color.Transparent;

            string hex = colorString.Substring(1);

            if (hex.Length != 6)
                return Color.Transparent;

            try
            {
                int r = Convert.ToInt32(hex.Substring(0, 2), 16);
                int g = Convert.ToInt32(hex.Substring(2, 2), 16);
                int b = Convert.ToInt32(hex.Substring(4, 2), 16);

                return new Color(r, g, b, 255);
            }
            catch
            {
                return Color.Transparent;
            }
        }

        /// <summary>
        /// Attempts to parse a color string in LDtk format.
        /// </summary>
        /// <param name="colorString">The color string in "#RRGGBB" format.</param>
        /// <param name="color">When this method returns, contains the parsed color if successful.</param>
        /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
        public static bool TryParseColor(string colorString, out Color color)
        {
            color = ParseColor(colorString);
            return color != Color.Transparent || colorString == "#000000";
        }
    }
}
