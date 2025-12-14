using Engine.Framework;

namespace Engine.Framework.Html.Css;

/// <summary>
/// CSS Color properties module.
/// Spec: https://www.w3.org/TR/css-color-4/
/// 
/// Properties:
///   - color (inherits)
///   - background-color
///   - background (shorthand - color only for now)
/// </summary>
public static class CssColorProperties
{
    private static bool _initialized = false;
    
    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        
        // color - The foreground color of text
        // Inherits: yes
        // Initial: depends on user agent (we use black)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "color",
            Category = "color",
            Inherits = true,
            InitialValue = "black",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.Color = ctx.ParentStyle.Color;
                    return;
                }
                
                var color = CssValueParser.ParseColor(value);
                if (color.HasValue)
                    style.Color = color.Value;
            },
            GetValue = style => $"rgb({style.Color.R}, {style.Color.G}, {style.Color.B})"
        });
        
        // background-color - The background color of an element
        // Inherits: no
        // Initial: transparent
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "background-color",
            Category = "color",
            Inherits = false,
            InitialValue = "transparent",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.BackgroundColor = ctx.ParentStyle.BackgroundColor;
                    return;
                }
                
                if (value == "transparent")
                {
                    style.BackgroundColor = null;
                    return;
                }
                
                var color = CssValueParser.ParseColor(value);
                if (color.HasValue)
                    style.BackgroundColor = color.Value;
            },
            GetValue = style => style.BackgroundColor.HasValue 
                ? $"rgb({style.BackgroundColor.Value.R}, {style.BackgroundColor.Value.G}, {style.BackgroundColor.Value.B})"
                : "transparent"
        });
        
        // background - Shorthand (we only support color for now)
        // Inherits: no
        // Full spec includes: image, position, size, repeat, attachment, origin, clip
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "background",
            Category = "color",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["background-color"], // Simplified - full spec has many more
            InitialValue = "transparent",
            Apply = (style, value, ctx) =>
            {
                // For now, just treat as background-color
                // TODO: Parse full background shorthand (image, position, etc.)
                var colorDef = CssPropertyRegistry.Get("background-color");
                colorDef?.Apply(style, value, ctx);
            }
        });
        
        // background-image - Background image or gradient
        // Inherits: no
        // Initial: none
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "background-image",
            Category = "color",
            Inherits = false,
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                if (value == "none" || string.IsNullOrWhiteSpace(value))
                {
                    style.BackgroundImage = null;
                    return;
                }
                
                // Check for linear-gradient
                if (value.Contains("linear-gradient", StringComparison.OrdinalIgnoreCase))
                {
                    var gradient = CssValueParser.ParseLinearGradient(value);
                    if (gradient != null)
                        style.BackgroundImage = gradient;
                }
                // Check for radial-gradient
                else if (value.Contains("radial-gradient", StringComparison.OrdinalIgnoreCase))
                {
                    var gradient = CssValueParser.ParseRadialGradient(value);
                    if (gradient != null)
                        style.BackgroundImage = gradient;
                }
                // TODO: Handle url() for images
            },
            GetValue = style => style.BackgroundImage == null ? "none" : "gradient"
        });
    }
}
