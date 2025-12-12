using System;

namespace Engine.Framework;

/// <summary>
/// Represents a color with RGBA components.
/// </summary>
public struct Color
{
    /// <summary>
    /// Red component (0-255)
    /// </summary>
    public byte R { get; set; }
    
    /// <summary>
    /// Green component (0-255)
    /// </summary>
    public byte G { get; set; }
    
    /// <summary>
    /// Blue component (0-255)
    /// </summary>
    public byte B { get; set; }
    
    /// <summary>
    /// Alpha component (0-255)
    /// </summary>
    public byte A { get; set; }
    
    /// <summary>
    /// Creates a new color with the specified RGBA components.
    /// </summary>
    public Color(byte r, byte g, byte b, byte a = 255)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }
    
    /// <summary>
    /// Creates a color from normalized float values (0.0-1.0).
    /// </summary>
    public Color(float r, float g, float b, float a = 1.0f)
    {
        R = (byte)(System.Math.Clamp(r, 0.0f, 1.0f) * 255);
        G = (byte)(System.Math.Clamp(g, 0.0f, 1.0f) * 255);
        B = (byte)(System.Math.Clamp(b, 0.0f, 1.0f) * 255);
        A = (byte)(System.Math.Clamp(a, 0.0f, 1.0f) * 255);
    }
    
    /// <summary>
    /// Converts the color to a packed RGBA u32 value (0xAABBGGRR format).
    /// </summary>
    internal uint ToUInt32()
    {
        return ((uint)A << 24) | ((uint)B << 16) | ((uint)G << 8) | R;
    }
    
    // Common colors
    public static Color Black => new Color(0, 0, 0);
    public static Color White => new Color(255, 255, 255);
    public static Color Red => new Color(255, 0, 0);
    public static Color Green => new Color(0, 255, 0);
    public static Color Blue => new Color(0, 0, 255);
    public static Color Yellow => new Color(255, 255, 0);
    public static Color Cyan => new Color(0, 255, 255);
    public static Color Magenta => new Color(255, 0, 255);
    public static Color LightGray => new Color(200, 200, 200);
    public static Color Transparent => new Color(0, 0, 0, 0);
}

