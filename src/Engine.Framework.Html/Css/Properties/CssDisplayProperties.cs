namespace Engine.Framework.Html.Css;

/// <summary>
/// CSS Display and Layout properties module.
/// Spec: https://www.w3.org/TR/css-display-3/
/// 
/// Properties:
///   - display
///   - visibility (future)
///   - position (future)
///   - float (future)
/// </summary>
public static class CssDisplayProperties
{
    private static bool _initialized = false;
    
    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        
        // display - How an element generates boxes
        // Inherits: no
        // Initial: inline (but UA stylesheet sets block for many elements)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "display",
            Category = "display",
            Inherits = false,
            InitialValue = "inline",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.Display = ctx.ParentStyle.Display;
                    return;
                }
                
                var display = CssValueParser.ParseDisplay(value);
                if (display.HasValue)
                    style.Display = display.Value;
            },
            GetValue = style => style.Display switch
            {
                DisplayType.Block => "block",
                DisplayType.Inline => "inline",
                DisplayType.InlineBlock => "inline-block",
                DisplayType.None => "none",
                _ => "inline"
            }
        });
    }
}
