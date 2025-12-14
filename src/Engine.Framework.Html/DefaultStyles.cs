using Engine.Framework;

namespace Engine.Framework.Html;

/// <summary>
/// Default styles for HTML elements.
/// These mimic basic browser defaults without CSS.
/// </summary>
public static class DefaultStyles
{
    private static readonly float BaseFontSize = 16f;
    
    /// <summary>
    /// Gets the default style for an HTML tag.
    /// </summary>
    public static ComputedStyle GetDefaultStyle(string tagName, ComputedStyle? parentStyle = null)
    {
        var style = new ComputedStyle();
        
        // Inherit from parent
        if (parentStyle != null)
        {
            style.Color = parentStyle.Color;
            style.FontSize = parentStyle.FontSize;
            style.FontFamily = parentStyle.FontFamily;
        }
        
        switch (tagName.ToLowerInvariant())
        {
            // Document structure
            case "html":
            case "body":
                style.Display = DisplayType.Block;
                style.MarginTop = 8;
                style.MarginRight = 8;
                style.MarginBottom = 8;
                style.MarginLeft = 8;
                break;
                
            // Headings
            case "h1":
                style.Display = DisplayType.Block;
                style.FontSize = BaseFontSize * 2f; // 32px
                style.Bold = true;
                style.MarginTop = 21.44f;
                style.MarginBottom = 21.44f;
                break;
                
            case "h2":
                style.Display = DisplayType.Block;
                style.FontSize = BaseFontSize * 1.5f; // 24px
                style.Bold = true;
                style.MarginTop = 19.92f;
                style.MarginBottom = 19.92f;
                break;
                
            case "h3":
                style.Display = DisplayType.Block;
                style.FontSize = BaseFontSize * 1.17f; // ~18.72px
                style.Bold = true;
                style.MarginTop = 18.72f;
                style.MarginBottom = 18.72f;
                break;
                
            case "h4":
                style.Display = DisplayType.Block;
                style.FontSize = BaseFontSize; // 16px
                style.Bold = true;
                style.MarginTop = 21.28f;
                style.MarginBottom = 21.28f;
                break;
                
            case "h5":
                style.Display = DisplayType.Block;
                style.FontSize = BaseFontSize * 0.83f; // ~13.28px
                style.Bold = true;
                style.MarginTop = 22.18f;
                style.MarginBottom = 22.18f;
                break;
                
            case "h6":
                style.Display = DisplayType.Block;
                style.FontSize = BaseFontSize * 0.67f; // ~10.72px
                style.Bold = true;
                style.MarginTop = 24.97f;
                style.MarginBottom = 24.97f;
                break;
                
            // Paragraphs and text blocks
            case "p":
                style.Display = DisplayType.Block;
                style.MarginTop = BaseFontSize;
                style.MarginBottom = BaseFontSize;
                break;
                
            case "div":
                style.Display = DisplayType.Block;
                break;
                
            case "span":
                style.Display = DisplayType.Inline;
                break;
                
            // Links
            case "a":
                style.Display = DisplayType.Inline;
                style.Color = Color.FromRgb(0, 0, 237); // Blue
                break;
                
            // Text formatting
            case "strong":
            case "b":
                style.Display = DisplayType.Inline;
                style.Bold = true;
                break;
                
            case "em":
            case "i":
                style.Display = DisplayType.Inline;
                style.Italic = true;
                break;
                
            // Lists
            case "ul":
            case "ol":
                style.Display = DisplayType.Block;
                style.MarginTop = BaseFontSize;
                style.MarginBottom = BaseFontSize;
                style.PaddingLeft = 40;
                break;
                
            case "li":
                style.Display = DisplayType.Block;
                break;
                
            // Line break
            case "br":
                style.Display = DisplayType.Block;
                break;
                
            // Horizontal rule
            case "hr":
                style.Display = DisplayType.Block;
                style.MarginTop = 8;
                style.MarginBottom = 8;
                style.Height = 1;
                style.BackgroundColor = Color.FromRgb(128, 128, 128);
                break;
                
            // Code
            case "code":
                style.Display = DisplayType.Inline;
                style.FontFamily = "Monospace";
                style.BackgroundColor = Color.FromRgb(242, 242, 242);
                break;
                
            case "pre":
                style.Display = DisplayType.Block;
                style.FontFamily = "Monospace";
                style.MarginTop = BaseFontSize;
                style.MarginBottom = BaseFontSize;
                style.BackgroundColor = Color.FromRgb(242, 242, 242);
                style.PaddingTop = 8;
                style.PaddingRight = 8;
                style.PaddingBottom = 8;
                style.PaddingLeft = 8;
                break;
                
            // Block quote
            case "blockquote":
                style.Display = DisplayType.Block;
                style.MarginTop = BaseFontSize;
                style.MarginBottom = BaseFontSize;
                style.MarginLeft = 40;
                style.MarginRight = 40;
                break;
                
            // Header/Footer/Nav/Section (HTML5 semantic elements)
            case "header":
            case "footer":
            case "nav":
            case "section":
            case "article":
            case "aside":
            case "main":
                style.Display = DisplayType.Block;
                break;
                
            // Small text
            case "small":
                style.Display = DisplayType.Inline;
                style.FontSize = (parentStyle?.FontSize ?? BaseFontSize) * 0.83f;
                break;
                
            default:
                style.Display = DisplayType.Inline;
                break;
        }
        
        return style;
    }
    
    /// <summary>
    /// Parses a color string to a Color.
    /// Supports: color names, #RGB, #RRGGBB, rgb(r,g,b)
    /// </summary>
    public static Color? ParseColor(string colorStr)
    {
        if (string.IsNullOrWhiteSpace(colorStr))
            return null;
            
        colorStr = colorStr.Trim().ToLowerInvariant();
        
        // Named colors
        return colorStr switch
        {
            "black" => Color.Black,
            "white" => Color.White,
            "red" => Color.Red,
            "green" => Color.Green,
            "lime" => Color.FromRgb(0, 255, 0),
            "blue" => Color.Blue,
            "yellow" => Color.Yellow,
            "cyan" or "aqua" => Color.Cyan,
            "magenta" or "fuchsia" => Color.Magenta,
            "gray" or "grey" => Color.FromRgb(128, 128, 128),
            "silver" => Color.FromRgb(192, 192, 192),
            "maroon" => Color.FromRgb(128, 0, 0),
            "olive" => Color.FromRgb(128, 128, 0),
            "purple" => Color.FromRgb(128, 0, 128),
            "teal" => Color.FromRgb(0, 128, 128),
            "navy" => Color.FromRgb(0, 0, 128),
            "orange" => Color.FromRgb(255, 165, 0),
            "pink" => Color.FromRgb(255, 192, 203),
            "brown" => Color.FromRgb(165, 42, 42),
            _ => ParseHexOrRgb(colorStr)
        };
    }
    
    private static Color? ParseHexOrRgb(string colorStr)
    {
        // Hex colors
        if (colorStr.StartsWith('#'))
        {
            var hex = colorStr.Substring(1);
            
            if (hex.Length == 3)
            {
                // #RGB -> #RRGGBB
                hex = $"{hex[0]}{hex[0]}{hex[1]}{hex[1]}{hex[2]}{hex[2]}";
            }
            
            if (hex.Length == 6 && int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var rgb))
            {
                var r = (byte)((rgb >> 16) & 0xFF);
                var g = (byte)((rgb >> 8) & 0xFF);
                var b = (byte)(rgb & 0xFF);
                return Color.FromRgb(r, g, b);
            }
        }
        
        // rgb(r, g, b)
        if (colorStr.StartsWith("rgb(") && colorStr.EndsWith(")"))
        {
            var inner = colorStr.Substring(4, colorStr.Length - 5);
            var parts = inner.Split(',');
            
            if (parts.Length == 3 &&
                int.TryParse(parts[0].Trim(), out var r) &&
                int.TryParse(parts[1].Trim(), out var g) &&
                int.TryParse(parts[2].Trim(), out var b))
            {
                return Color.FromRgb(r, g, b);
            }
        }
        
        return null;
    }
}
