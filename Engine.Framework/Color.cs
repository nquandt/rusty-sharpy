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
    
    /// <summary>
    /// Creates a color from RGB components with full opacity (alpha = 255).
    /// </summary>
    /// <param name="r">Red component (0-255)</param>
    /// <param name="g">Green component (0-255)</param>
    /// <param name="b">Blue component (0-255)</param>
    /// <returns>A color with the specified RGB values and full opacity</returns>
    public static Color FromRgb(byte r, byte g, byte b)
    {
        return new Color(r, g, b, 255);
    }
    
    /// <summary>
    /// Creates a color from RGB components with full opacity (alpha = 255).
    /// Values are automatically clamped to 0-255 range.
    /// </summary>
    /// <param name="r">Red component (0-255)</param>
    /// <param name="g">Green component (0-255)</param>
    /// <param name="b">Blue component (0-255)</param>
    /// <returns>A color with the specified RGB values and full opacity</returns>
    public static Color FromRgb(int r, int g, int b)
    {
        return new Color(
            (byte)System.Math.Clamp(r, 0, 255),
            (byte)System.Math.Clamp(g, 0, 255),
            (byte)System.Math.Clamp(b, 0, 255),
            255
        );
    }
    
    /// <summary>
    /// Creates a color from RGBA components.
    /// </summary>
    /// <param name="r">Red component (0-255)</param>
    /// <param name="g">Green component (0-255)</param>
    /// <param name="b">Blue component (0-255)</param>
    /// <param name="a">Alpha component (0-255)</param>
    /// <returns>A color with the specified RGBA values</returns>
    public static Color FromRgba(byte r, byte g, byte b, byte a)
    {
        return new Color(r, g, b, a);
    }
    
    /// <summary>
    /// Creates a color from RGBA components.
    /// Values are automatically clamped to 0-255 range.
    /// </summary>
    /// <param name="r">Red component (0-255)</param>
    /// <param name="g">Green component (0-255)</param>
    /// <param name="b">Blue component (0-255)</param>
    /// <param name="a">Alpha component (0-255)</param>
    /// <returns>A color with the specified RGBA values</returns>
    public static Color FromRgba(int r, int g, int b, int a)
    {
        return new Color(
            (byte)System.Math.Clamp(r, 0, 255),
            (byte)System.Math.Clamp(g, 0, 255),
            (byte)System.Math.Clamp(b, 0, 255),
            (byte)System.Math.Clamp(a, 0, 255)
        );
    }
    
    /// <summary>
    /// Creates a color from a hexadecimal string.
    /// Supports formats: "#RRGGBB", "#RRGGBBAA", "RRGGBB", "RRGGBBAA"
    /// </summary>
    /// <param name="hex">Hexadecimal color string (with or without # prefix)</param>
    /// <returns>A color parsed from the hex string</returns>
    /// <exception cref="ArgumentException">Thrown if the hex string is invalid</exception>
    /// <example>
    /// <code>
    /// var color1 = Color.FromHex("#FF0000");      // Red
    /// var color2 = Color.FromHex("#FF000080");   // Red with 50% opacity
    /// var color3 = Color.FromHex("00FF00");       // Green (no # prefix)
    /// </code>
    /// </example>
    public static Color FromHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            throw new ArgumentException("Hex string cannot be null or empty", nameof(hex));
        }
        
        // Remove # prefix if present
        hex = hex.TrimStart('#');
        
        if (hex.Length != 6 && hex.Length != 8)
        {
            throw new ArgumentException(
                $"Hex string must be 6 (RRGGBB) or 8 (RRGGBBAA) characters, got {hex.Length}",
                nameof(hex));
        }
        
        try
        {
            var r = Convert.ToByte(hex.Substring(0, 2), 16);
            var g = Convert.ToByte(hex.Substring(2, 2), 16);
            var b = Convert.ToByte(hex.Substring(4, 2), 16);
            var a = hex.Length == 8 ? Convert.ToByte(hex.Substring(6, 2), 16) : (byte)255;
            
            return new Color(r, g, b, a);
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Invalid hex string: {hex}", nameof(hex), ex);
        }
    }
}

