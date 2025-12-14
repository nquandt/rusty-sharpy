using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Engine.Framework;

namespace Engine.Framework.Html.Css;

/// <summary>
/// Parses CSS values into typed representations.
/// </summary>
public static class CssValueParser
{
    /// <summary>
    /// Parses a CSS color value.
    /// Supports: named colors, #rgb, #rrggbb, rgb(), rgba()
    /// Returns Engine.Framework.Color (0-255 range).
    /// </summary>
    public static Color? ParseColor(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        Color? color = null;
        
        // Named colors
        if (NamedColors.TryGetValue(value, out var namedColor))
            color = namedColor;
        // Hex colors
        else if (value.StartsWith('#'))
            color = ParseHexColor(value);
        // rgb() / rgba()
        else if (value.StartsWith("rgb"))
            color = ParseRgbFunction(value);
        // hsl() / hsla()
        else if (value.StartsWith("hsl"))
            color = ParseHslColor(value);
        
        return color;
    }
    
    /// <summary>
    /// Parses a CSS length value (px, em, %, etc.).
    /// Returns the value in pixels.
    /// </summary>
    public static float? ParseLength(string value, float parentFontSize = 16f, float viewportWidth = 800f)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        // Keywords
        if (value == "auto" || value == "none")
            return null;
            
        if (value == "0")
            return 0f;
        
        // Parse number and unit
        int unitStart = 0;
        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]) && value[i] != '.' && value[i] != '-')
            {
                unitStart = i;
                break;
            }
            unitStart = i + 1;
        }
        
        var numberPart = value[..unitStart];
        var unitPart = value[unitStart..].Trim();
        
        if (!float.TryParse(numberPart, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            return null;
            
        return unitPart switch
        {
            "" or "px" => number,
            "em" => number * parentFontSize,
            "rem" => number * 16f, // Root em (assuming 16px root)
            "%" => number / 100f * viewportWidth, // Percentage (context dependent)
            "pt" => number * 1.333f, // Points to pixels (1pt ≈ 1.333px)
            "vw" => number / 100f * viewportWidth,
            "vh" => number / 100f * viewportWidth, // Simplified, should use viewport height
            _ => number // Unknown unit, treat as pixels
        };
    }
    
    /// <summary>
    /// Parses a font-size value.
    /// </summary>
    public static float? ParseFontSize(string value, float parentFontSize = 16f)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        // Keyword sizes
        return value switch
        {
            "xx-small" => 9f,
            "x-small" => 10f,
            "small" => 13f,
            "medium" => 16f,
            "large" => 18f,
            "x-large" => 24f,
            "xx-large" => 32f,
            "smaller" => parentFontSize * 0.833f,
            "larger" => parentFontSize * 1.2f,
            _ => ParseLength(value, parentFontSize)
        };
    }
    
    /// <summary>
    /// Parses a font-weight value.
    /// </summary>
    public static bool? ParseBold(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        return value switch
        {
            "bold" or "bolder" => true,
            "normal" or "lighter" => false,
            _ when int.TryParse(value, out var weight) => weight >= 600,
            _ => null
        };
    }
    
    /// <summary>
    /// Parses a font-style value.
    /// </summary>
    public static bool? ParseItalic(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        return value switch
        {
            "italic" or "oblique" => true,
            "normal" => false,
            _ => null
        };
    }
    
    /// <summary>
    /// Parses a display value.
    /// </summary>
    public static DisplayType? ParseDisplay(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        return value switch
        {
            "block" => DisplayType.Block,
            "inline" => DisplayType.Inline,
            "inline-block" => DisplayType.InlineBlock,
            "none" => DisplayType.None,
            _ => null
        };
    }
    
    /// <summary>
    /// Parses a border-style value.
    /// </summary>
    public static BorderStyle? ParseBorderStyle(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        return value switch
        {
            "none" => BorderStyle.None,
            "solid" => BorderStyle.Solid,
            "dashed" => BorderStyle.Dashed,
            "dotted" => BorderStyle.Dotted,
            "double" => BorderStyle.Double,
            "groove" => BorderStyle.Groove,
            "ridge" => BorderStyle.Ridge,
            "inset" => BorderStyle.Inset,
            "outset" => BorderStyle.Outset,
            _ => null
        };
    }
    
    /// <summary>
    /// Parses an overflow value.
    /// </summary>
    public static OverflowType? ParseOverflow(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        return value switch
        {
            "visible" => OverflowType.Visible,
            "hidden" => OverflowType.Hidden,
            "scroll" => OverflowType.Scroll,
            "auto" => OverflowType.Auto,
            _ => null
        };
    }
    
    /// <summary>
    /// Parses margin/padding shorthand (1-4 values).
    /// Returns (top, right, bottom, left).
    /// </summary>
    public static (float top, float right, float bottom, float left)? ParseBoxShorthand(string value, float parentFontSize = 16f)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        float[] values = new float[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            var parsed = ParseLength(parts[i], parentFontSize);
            if (parsed == null) return null;
            values[i] = parsed.Value;
        }
        
        return parts.Length switch
        {
            1 => (values[0], values[0], values[0], values[0]),
            2 => (values[0], values[1], values[0], values[1]),
            3 => (values[0], values[1], values[2], values[1]),
            4 => (values[0], values[1], values[2], values[3]),
            _ => null
        };
    }
    
    private static Color? ParseHexColor(string hex)
    {
        hex = hex.TrimStart('#');
        
        try
        {
            if (hex.Length == 3)
            {
                // #rgb → #rrggbb
                int r = Convert.ToInt32(new string(hex[0], 2), 16);
                int g = Convert.ToInt32(new string(hex[1], 2), 16);
                int b = Convert.ToInt32(new string(hex[2], 2), 16);
                return Color.FromRgb((byte)r, (byte)g, (byte)b);
            }
            else if (hex.Length == 6)
            {
                int r = Convert.ToInt32(hex[..2], 16);
                int g = Convert.ToInt32(hex[2..4], 16);
                int b = Convert.ToInt32(hex[4..6], 16);
                return Color.FromRgb((byte)r, (byte)g, (byte)b);
            }
        }
        catch
        {
            // Invalid hex
        }
        
        return null;
    }
    
    private static Color? ParseRgbFunction(string value)
    {
        // rgb(r, g, b) or rgba(r, g, b, a)
        var start = value.IndexOf('(');
        var end = value.LastIndexOf(')');
        
        if (start < 0 || end < 0 || end <= start)
            return null;
            
        var inner = value[(start + 1)..end];
        var parts = inner.Split(',', StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length < 3)
            return null;
            
        try
        {
            byte r = ParseColorComponent(parts[0].Trim());
            byte g = ParseColorComponent(parts[1].Trim());
            byte b = ParseColorComponent(parts[2].Trim());
            byte a = 255;
            
            // Parse alpha if present
            if (parts.Length >= 4)
            {
                var alphaStr = parts[3].Trim();
                if (alphaStr.EndsWith('%'))
                {
                    if (float.TryParse(alphaStr.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out var alphaPct))
                        a = (byte)(alphaPct / 100f * 255);
                }
                else if (float.TryParse(alphaStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var alpha))
                {
                    a = (byte)(alpha * 255);
                }
            }
            
            return Color.FromRgba(r, g, b, a);
        }
        catch
        {
            return null;
        }
    }
    
    /// <summary>
    /// Parses hsl() or hsla() color function.
    /// </summary>
    public static Color? ParseHslColor(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim().ToLowerInvariant();
        
        if (!value.StartsWith("hsl"))
            return null;
            
        var start = value.IndexOf('(');
        var end = value.LastIndexOf(')');
        
        if (start < 0 || end < 0 || end <= start)
            return null;
            
        var inner = value[(start + 1)..end];
        var parts = inner.Split(',', StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length < 3)
            return null;
            
        try
        {
            // Parse HSL values
            float h = ParseAngle(parts[0].Trim()); // Hue in degrees
            float s = ParsePercentage(parts[1].Trim()); // Saturation 0-1
            float l = ParsePercentage(parts[2].Trim()); // Lightness 0-1
            
            // Convert HSL to RGB
            var rgb = HslToRgb(h, s, l);
            return Color.FromRgb((byte)(rgb.X * 255), (byte)(rgb.Y * 255), (byte)(rgb.Z * 255));
        }
        catch
        {
            return null;
        }
    }
    
    private static float ParseAngle(string value)
    {
        value = value.Trim();
        if (value.EndsWith("deg"))
            value = value[..^3];
        else if (value.EndsWith("rad"))
        {
            // Convert radians to degrees
            if (float.TryParse(value[..^3], NumberStyles.Float, CultureInfo.InvariantCulture, out var rad))
                return rad * 180f / MathF.PI;
        }
        else if (value.EndsWith("grad"))
        {
            // Convert gradians to degrees
            if (float.TryParse(value[..^4], NumberStyles.Float, CultureInfo.InvariantCulture, out var grad))
                return grad * 0.9f;
        }
        
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var deg))
            return deg;
            
        return 0f;
    }
    
    private static float ParsePercentage(string value)
    {
        value = value.Trim();
        if (value.EndsWith('%'))
        {
            value = value[..^1];
            if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pct))
                return pct / 100f;
        }
        return 0f;
    }
    
    private static Vector3 HslToRgb(float h, float s, float l)
    {
        // Normalize hue to 0-360
        h = h % 360f;
        if (h < 0) h += 360f;
        
        float c = (1 - System.Math.Abs(2 * l - 1)) * s;
        float x = c * (1 - System.Math.Abs((h / 60f) % 2 - 1));
        float m = l - c / 2;
        
        float r = 0, g = 0, b = 0;
        
        if (h < 60)
        {
            r = c; g = x; b = 0;
        }
        else if (h < 120)
        {
            r = x; g = c; b = 0;
        }
        else if (h < 180)
        {
            r = 0; g = c; b = x;
        }
        else if (h < 240)
        {
            r = 0; g = x; b = c;
        }
        else if (h < 300)
        {
            r = x; g = 0; b = c;
        }
        else
        {
            r = c; g = 0; b = x;
        }
        
        return new Vector3(r + m, g + m, b + m);
    }
    
    private static byte ParseColorComponent(string value)
    {
        if (value.EndsWith('%'))
        {
            return (byte)(float.Parse(value.TrimEnd('%'), CultureInfo.InvariantCulture) / 100f * 255);
        }
        return (byte)float.Parse(value, CultureInfo.InvariantCulture);
    }
    
    /// <summary>
    /// Standard CSS named colors.
    /// </summary>
    private static readonly Dictionary<string, Color> NamedColors = new(StringComparer.OrdinalIgnoreCase)
    {
        // Basic colors
        ["black"] = Color.Black,
        ["white"] = Color.White,
        ["red"] = Color.Red,
        ["green"] = Color.Green,
        ["blue"] = Color.Blue,
        ["yellow"] = Color.Yellow,
        ["cyan"] = Color.Cyan,
        ["magenta"] = Color.Magenta,
        
        // Gray shades
        ["gray"] = Color.FromRgb(128, 128, 128),
        ["grey"] = Color.FromRgb(128, 128, 128),
        ["silver"] = Color.FromRgb(192, 192, 192),
        ["darkgray"] = Color.FromRgb(169, 169, 169),
        ["darkgrey"] = Color.FromRgb(169, 169, 169),
        ["lightgray"] = Color.FromRgb(211, 211, 211),
        ["lightgrey"] = Color.FromRgb(211, 211, 211),
        
        // Extended colors
        ["maroon"] = Color.FromRgb(128, 0, 0),
        ["olive"] = Color.FromRgb(128, 128, 0),
        ["navy"] = Color.FromRgb(0, 0, 128),
        ["purple"] = Color.FromRgb(128, 0, 128),
        ["teal"] = Color.FromRgb(0, 128, 128),
        ["aqua"] = Color.Cyan,
        ["fuchsia"] = Color.Magenta,
        ["lime"] = Color.FromRgb(0, 255, 0),
        ["orange"] = Color.FromRgb(255, 165, 0),
        ["pink"] = Color.FromRgb(255, 192, 203),
        ["brown"] = Color.FromRgb(165, 42, 42),
        
        // Transparent (returns black with alpha 0)
        ["transparent"] = Color.Transparent
    };
    
    /// <summary>
    /// Parses a linear-gradient() function.
    /// </summary>
    public static LinearGradient? ParseLinearGradient(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim();
        
        // Match linear-gradient(...)
        var match = Regex.Match(value, @"linear-gradient\s*\(\s*(.+?)\s*\)", RegexOptions.IgnoreCase);
        if (!match.Success)
            return null;
            
        var inner = match.Groups[1].Value;
        var parts = inner.Split(',', StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length < 2)
            return null;
            
        var gradient = new LinearGradient();
        int colorStartIndex = 0;
        
        // Parse direction/angle (first part)
        var direction = parts[0].Trim().ToLowerInvariant();
        
        // Handle keywords
        if (direction == "to top")
            gradient.Angle = 270f;
        else if (direction == "to right")
            gradient.Angle = 0f;
        else if (direction == "to bottom")
            gradient.Angle = 90f;
        else if (direction == "to left")
            gradient.Angle = 180f;
        else if (direction.StartsWith("to "))
        {
            // Handle "to top right", etc.
            if (direction.Contains("top") && direction.Contains("right"))
                gradient.Angle = 315f;
            else if (direction.Contains("top") && direction.Contains("left"))
                gradient.Angle = 225f;
            else if (direction.Contains("bottom") && direction.Contains("right"))
                gradient.Angle = 45f;
            else if (direction.Contains("bottom") && direction.Contains("left"))
                gradient.Angle = 135f;
            else
                gradient.Angle = 90f; // Default to bottom
        }
        else if (direction.EndsWith("deg"))
        {
            // Parse angle in degrees
            if (float.TryParse(direction[..^3], NumberStyles.Float, CultureInfo.InvariantCulture, out var angle))
                gradient.Angle = angle;
            else
                gradient.Angle = 90f;
        }
        else
        {
            // No direction specified, default to top-to-bottom
            gradient.Angle = 90f;
            colorStartIndex = 0; // First part is a color
        }
        
        // Parse color stops
        for (int i = colorStartIndex; i < parts.Length; i++)
        {
            var part = parts[i].Trim();
            var colorStop = ParseColorStop(part);
            if (colorStop.HasValue)
                gradient.ColorStops.Add(colorStop.Value);
        }
        
        // If no stops parsed, return null
        if (gradient.ColorStops.Count == 0)
            return null;
            
        // Normalize stops to 0-1 range if they're percentages
        NormalizeColorStops(gradient.ColorStops);
        
        return gradient;
    }
    
    /// <summary>
    /// Parses a radial-gradient() function.
    /// </summary>
    public static RadialGradient? ParseRadialGradient(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
            
        value = value.Trim();
        
        // Match radial-gradient(...)
        var match = Regex.Match(value, @"radial-gradient\s*\(\s*(.+?)\s*\)", RegexOptions.IgnoreCase);
        if (!match.Success)
            return null;
            
        var inner = match.Groups[1].Value;
        var parts = inner.Split(',', StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length < 2)
            return null;
            
        var gradient = new RadialGradient();
        int colorStartIndex = 0;
        
        // Parse shape/position (first part) - simplified for now
        var firstPart = parts[0].Trim().ToLowerInvariant();
        
        // Default to circle at center
        gradient.CenterX = 50f; // 50%
        gradient.CenterY = 50f; // 50%
        gradient.RadiusX = 50f; // 50% of width
        gradient.RadiusY = 50f; // 50% of height
        
        // Check if first part is a shape/position or a color
        if (firstPart.Contains("circle") || firstPart.Contains("ellipse") || firstPart.Contains("at"))
        {
            colorStartIndex = 1;
            // Simplified parsing - full spec is more complex
        }
        else
        {
            colorStartIndex = 0; // First part is a color
        }
        
        // Parse color stops
        for (int i = colorStartIndex; i < parts.Length; i++)
        {
            var part = parts[i].Trim();
            var colorStop = ParseColorStop(part);
            if (colorStop.HasValue)
                gradient.ColorStops.Add(colorStop.Value);
        }
        
        // If no stops parsed, return null
        if (gradient.ColorStops.Count == 0)
            return null;
            
        // Normalize stops to 0-1 range
        NormalizeColorStops(gradient.ColorStops);
        
        return gradient;
    }
    
    private static (Color Color, float Stop)? ParseColorStop(string part)
    {
        part = part.Trim();
        
        // Try to find a color and optional stop position
        // Format: "color" or "color stop" or "color stop%"
        Color? color = null;
        float stop = float.NaN;
        
        // Try to find a percentage or length at the end
        var stopMatch = Regex.Match(part, @"([\d.]+)(%|px|em|rem)?\s*$");
        if (stopMatch.Success)
        {
            var stopValue = stopMatch.Groups[1].Value;
            var unit = stopMatch.Groups[2].Value;
            
            if (float.TryParse(stopValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var stopNum))
            {
                if (unit == "%")
                    stop = stopNum / 100f;
                else
                    stop = stopNum; // Will be normalized later
                    
                // Remove stop from part to get color
                part = part[..stopMatch.Index].Trim();
            }
        }
        
        // Parse color from remaining part
        color = ParseColor(part);
        if (!color.HasValue)
            return null;
            
        // If no stop specified, distribute evenly
        return (color.Value, stop);
    }
    
    private static void NormalizeColorStops(List<(Color Color, float Stop)> stops)
    {
        if (stops.Count == 0) return;
        
        // Count how many stops have explicit positions
        int explicitStops = 0;
        foreach (var (_, stop) in stops)
        {
            if (!float.IsNaN(stop))
                explicitStops++;
        }
        
        // If no explicit stops, distribute evenly
        if (explicitStops == 0)
        {
            for (int i = 0; i < stops.Count; i++)
            {
                stops[i] = (stops[i].Color, i / (float)(stops.Count - 1));
            }
            return;
        }
        
        // Normalize explicit stops to 0-1 range
        float minStop = float.MaxValue;
        float maxStop = float.MinValue;
        
        foreach (var (_, stop) in stops)
        {
            if (!float.IsNaN(stop))
            {
                minStop = System.Math.Min(minStop, stop);
                maxStop = System.Math.Max(maxStop, stop);
            }
        }
        
        // If all stops are percentages, they're already 0-1
        if (maxStop <= 1.0f && minStop >= 0.0f)
        {
            // Fill in missing stops
            for (int i = 0; i < stops.Count; i++)
            {
                if (float.IsNaN(stops[i].Stop))
                {
                    // Interpolate between surrounding stops
                    float prevStop = i > 0 ? stops[i - 1].Stop : 0f;
                    float nextStop = i < stops.Count - 1 ? stops[i + 1].Stop : 1f;
                    stops[i] = (stops[i].Color, (prevStop + nextStop) / 2f);
                }
            }
        }
        else
        {
            // Normalize from minStop to maxStop range to 0-1
            float range = maxStop - minStop;
            if (range > 0)
            {
                for (int i = 0; i < stops.Count; i++)
                {
                    if (!float.IsNaN(stops[i].Stop))
                    {
                        stops[i] = (stops[i].Color, (stops[i].Stop - minStop) / range);
                    }
                }
            }
        }
    }
}
