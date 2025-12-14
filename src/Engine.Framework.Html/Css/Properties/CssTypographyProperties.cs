using System.Linq;

namespace Engine.Framework.Html.Css;

/// <summary>
/// CSS Typography properties module.
/// Spec: https://www.w3.org/TR/css-fonts-4/
/// 
/// Properties:
///   - font-size (inherits)
///   - font-weight (inherits)
///   - font-style (inherits)
///   - font-family (inherits)
///   - font (shorthand)
/// </summary>
public static class CssTypographyProperties
{
    private static bool _initialized = false;
    
    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        
        // font-size - Size of the font
        // Inherits: yes
        // Initial: medium (16px)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "font-size",
            Category = "typography",
            Inherits = true,
            InitialValue = "medium",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.FontSize = ctx.ParentStyle.FontSize;
                    return;
                }
                
                var size = CssValueParser.ParseFontSize(value, ctx.ParentFontSize);
                if (size.HasValue)
                {
                    style.FontSize = size.Value;
                    ctx.CurrentFontSize = size.Value; // Update context for subsequent properties
                }
            },
            GetValue = style => $"{style.FontSize}px"
        });
        
        // font-weight - Weight (boldness) of the font
        // Inherits: yes
        // Initial: normal (400)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "font-weight",
            Category = "typography",
            Inherits = true,
            InitialValue = "normal",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.Bold = ctx.ParentStyle.Bold;
                    return;
                }
                
                var bold = CssValueParser.ParseBold(value);
                if (bold.HasValue)
                    style.Bold = bold.Value;
            },
            GetValue = style => style.Bold ? "bold" : "normal"
        });
        
        // font-style - Style (italic/oblique) of the font
        // Inherits: yes
        // Initial: normal
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "font-style",
            Category = "typography",
            Inherits = true,
            InitialValue = "normal",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.Italic = ctx.ParentStyle.Italic;
                    return;
                }
                
                var italic = CssValueParser.ParseItalic(value);
                if (italic.HasValue)
                    style.Italic = italic.Value;
            },
            GetValue = style => style.Italic ? "italic" : "normal"
        });
        
        // font-family - Font family name
        // Inherits: yes
        // Initial: depends on user agent
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "font-family",
            Category = "typography",
            Inherits = true,
            InitialValue = "Default",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.FontFamily = ctx.ParentStyle.FontFamily;
                    return;
                }
                
                // Take first font family (simplified - should try each until one is available)
                var family = value.Split(',')[0].Trim().Trim('"', '\'');
                
                // Map generic families to our available fonts
                style.FontFamily = family.ToLowerInvariant() switch
                {
                    "serif" => "Default", // TODO: Use actual serif font
                    "sans-serif" => "Default",
                    "monospace" => "Monospace",
                    "cursive" => "Default",
                    "fantasy" => "Default",
                    "system-ui" => "Default",
                    _ => family
                };
            },
            GetValue = style => style.FontFamily
        });
        
        // font - Shorthand for font properties
        // Inherits: yes (through individual properties)
        // Syntax: [style] [variant] [weight] [stretch] size[/line-height] family
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "font",
            Category = "typography",
            Inherits = true,
            IsShorthand = true,
            ExpandsTo = ["font-style", "font-weight", "font-size", "font-family"],
            InitialValue = "medium Default",
            Apply = (style, value, ctx) =>
            {
                // Simplified parsing - full spec is complex
                // Format: [style] [weight] size family
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
                
                if (parts.Count == 0) return;
                
                // Look for italic/oblique
                if (parts[0] == "italic" || parts[0] == "oblique")
                {
                    style.Italic = true;
                    parts.RemoveAt(0);
                }
                else if (parts[0] == "normal")
                {
                    parts.RemoveAt(0);
                }
                
                if (parts.Count == 0) return;
                
                // Look for bold/weight
                int weight = 0;
                if (parts[0] == "bold" || parts[0] == "bolder" || 
                    (int.TryParse(parts[0], out weight) && weight >= 100 && weight <= 900))
                {
                    style.Bold = parts[0] == "bold" || parts[0] == "bolder" || weight >= 600;
                    parts.RemoveAt(0);
                }
                else if (parts[0] == "normal" || parts[0] == "lighter")
                {
                    style.Bold = false;
                    parts.RemoveAt(0);
                }
                
                if (parts.Count == 0) return;
                
                // Next should be size (possibly with /line-height)
                var sizePart = parts[0];
                if (sizePart.Contains('/'))
                {
                    sizePart = sizePart.Split('/')[0]; // Ignore line-height for now
                }
                
                var fontSize = CssValueParser.ParseFontSize(sizePart, ctx.ParentFontSize);
                if (fontSize.HasValue)
                {
                    style.FontSize = fontSize.Value;
                    parts.RemoveAt(0);
                }
                
                // Rest is font family
                if (parts.Count > 0)
                {
                    var family = string.Join(" ", parts).Split(',')[0].Trim().Trim('"', '\'');
                    style.FontFamily = family;
                }
            }
        });
        
        // line-height - Line height
        // Inherits: yes
        // Initial: normal (1.2 * font-size)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "line-height",
            Category = "typography",
            Inherits = true,
            InitialValue = "normal",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.LineHeight = ctx.ParentStyle.LineHeight;
                    return;
                }
                
                if (value == "normal")
                {
                    style.LineHeight = null; // Use default 1.2 * font-size
                    return;
                }
                
                // Parse as number (multiplier) or length
                if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var multiplier))
                {
                    // Multiplier (e.g., 1.5)
                    style.LineHeight = multiplier * style.FontSize;
                }
                else
                {
                    // Length (e.g., 24px, 1.5em)
                    var length = CssValueParser.ParseLength(value, style.FontSize);
                    if (length.HasValue)
                        style.LineHeight = length.Value;
                }
            },
            GetValue = style => style.LineHeight.HasValue ? $"{style.LineHeight.Value}px" : "normal"
        });
        
        // text-align - Text alignment
        // Inherits: yes
        // Initial: left (or start for RTL)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "text-align",
            Category = "typography",
            Inherits = true,
            InitialValue = "left",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.TextAlign = ctx.ParentStyle.TextAlign;
                    return;
                }
                
                if (Enum.TryParse<TextAlignType>(value, true, out var align))
                    style.TextAlign = align;
            },
            GetValue = style => style.TextAlign.ToString().ToLowerInvariant()
        });
        
        // text-decoration - Text decoration
        // Inherits: no (but can be inherited via text-decoration-line)
        // Initial: none
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "text-decoration",
            Category = "typography",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["text-decoration-line", "text-decoration-color", "text-decoration-style"],
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    if (part == "none")
                    {
                        style.TextDecoration = TextDecorationType.None;
                        style.TextDecorationColor = null;
                    }
                    else if (part == "underline")
                        style.TextDecoration = TextDecorationType.Underline;
                    else if (part == "overline")
                        style.TextDecoration = TextDecorationType.Overline;
                    else if (part == "line-through")
                        style.TextDecoration = TextDecorationType.LineThrough;
                    else if (CssValueParser.ParseColor(part) is { } color)
                        style.TextDecorationColor = color;
                }
            },
            GetValue = style => style.TextDecoration == TextDecorationType.None ? "none" : style.TextDecoration.ToString().ToLowerInvariant()
        });
        
        // text-decoration-line - Individual decoration line
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "text-decoration-line",
            Category = "typography",
            Inherits = false,
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                if (Enum.TryParse<TextDecorationType>(value, true, out var decoration))
                    style.TextDecoration = decoration;
            },
            GetValue = style => style.TextDecoration.ToString().ToLowerInvariant()
        });
        
        // text-decoration-color - Decoration color
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "text-decoration-color",
            Category = "typography",
            Inherits = false,
            InitialValue = "currentColor",
            Apply = (style, value, ctx) =>
            {
                if (value == "currentColor")
                {
                    style.TextDecorationColor = style.Color;
                    return;
                }
                
                var color = CssValueParser.ParseColor(value);
                style.TextDecorationColor = color;
            },
            GetValue = style => style.TextDecorationColor.HasValue 
                ? $"rgb({style.TextDecorationColor.Value.R}, {style.TextDecorationColor.Value.G}, {style.TextDecorationColor.Value.B})"
                : "currentColor"
        });
        
        // text-transform - Text transformation
        // Inherits: yes
        // Initial: none
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "text-transform",
            Category = "typography",
            Inherits = true,
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.TextTransform = ctx.ParentStyle.TextTransform;
                    return;
                }
                
                if (Enum.TryParse<TextTransformType>(value, true, out var transform))
                    style.TextTransform = transform;
            },
            GetValue = style => style.TextTransform.ToString().ToLowerInvariant()
        });
        
        // white-space - White space handling
        // Inherits: yes
        // Initial: normal
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "white-space",
            Category = "typography",
            Inherits = true,
            InitialValue = "normal",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.WhiteSpace = ctx.ParentStyle.WhiteSpace;
                    return;
                }
                
                if (Enum.TryParse<WhiteSpaceType>(value.Replace("-", ""), true, out var whiteSpace))
                    style.WhiteSpace = whiteSpace;
            },
            GetValue = style => style.WhiteSpace switch
            {
                WhiteSpaceType.PreWrap => "pre-wrap",
                WhiteSpaceType.PreLine => "pre-line",
                _ => style.WhiteSpace.ToString().ToLowerInvariant()
            }
        });
        
        // letter-spacing - Letter spacing
        // Inherits: yes
        // Initial: normal (0)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "letter-spacing",
            Category = "typography",
            Inherits = true,
            InitialValue = "normal",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.LetterSpacing = ctx.ParentStyle.LetterSpacing;
                    return;
                }
                
                if (value == "normal")
                {
                    style.LetterSpacing = 0f;
                    return;
                }
                
                var spacing = CssValueParser.ParseLength(value, style.FontSize);
                if (spacing.HasValue)
                    style.LetterSpacing = spacing.Value;
            },
            GetValue = style => style.LetterSpacing == 0 ? "normal" : $"{style.LetterSpacing}px"
        });
        
        // word-spacing - Word spacing
        // Inherits: yes
        // Initial: normal (0)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "word-spacing",
            Category = "typography",
            Inherits = true,
            InitialValue = "normal",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.WordSpacing = ctx.ParentStyle.WordSpacing;
                    return;
                }
                
                if (value == "normal")
                {
                    style.WordSpacing = 0f;
                    return;
                }
                
                var spacing = CssValueParser.ParseLength(value, style.FontSize);
                if (spacing.HasValue)
                    style.WordSpacing = spacing.Value;
            },
            GetValue = style => style.WordSpacing == 0 ? "normal" : $"{style.WordSpacing}px"
        });
    }
}
