using Engine.Framework;
using System.Numerics;

namespace Engine.Framework.Html;

/// <summary>
/// Helper for converting between normalized Vector3 colors (0-1) and Engine.Framework.Color (0-255).
/// </summary>
internal static class ColorHelper
{
    /// <summary>
    /// Converts a normalized Vector3 (0-1) to Color (0-255).
    /// </summary>
    public static Color Vector3ToColor(Vector3 v)
    {
        return new Color(v.X, v.Y, v.Z, 1.0f);
    }
    
    /// <summary>
    /// Converts a Color (0-255) to normalized Vector3 (0-1).
    /// </summary>
    public static Vector3 ColorToVector3(Color c)
    {
        return new Vector3(c.R / 255f, c.G / 255f, c.B / 255f);
    }
    
    /// <summary>
    /// Applies opacity to a color by blending with transparent.
    /// </summary>
    public static Color ApplyOpacity(Color color, float opacity)
    {
        if (opacity >= 1.0f) return color;
        if (opacity <= 0.0f) return Color.Transparent;
        
        return new Color(
            color.R,
            color.G,
            color.B,
            (byte)(color.A * opacity)
        );
    }
}
