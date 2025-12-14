using Engine.Framework;

namespace Engine.Framework.Html.Css;

/// <summary>
/// CSS Box Model properties module.
/// Spec: https://www.w3.org/TR/css-box-4/
/// 
/// Properties:
///   - margin, margin-* (do not inherit)
///   - padding, padding-* (do not inherit)
///   - width, height (do not inherit)
/// </summary>
public static class CssBoxModelProperties
{
    private static bool _initialized = false;
    
    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        
        RegisterMarginProperties();
        RegisterPaddingProperties();
        RegisterSizeProperties();
        RegisterBorderProperties();
        RegisterBorderRadiusProperties();
        RegisterBoxSizingProperties();
        RegisterMinMaxProperties();
        RegisterOverflowProperties();
        RegisterPositioningProperties();
        RegisterVisibilityProperties();
        RegisterBoxShadowProperties();
    }
    
    private static void RegisterMarginProperties()
    {
        // margin-top
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "margin-top",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto") return; // TODO: Handle auto margins
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                if (length.HasValue)
                    style.MarginTop = length.Value;
            },
            GetValue = style => $"{style.MarginTop}px"
        });
        
        // margin-right
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "margin-right",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto") return;
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                if (length.HasValue)
                    style.MarginRight = length.Value;
            },
            GetValue = style => $"{style.MarginRight}px"
        });
        
        // margin-bottom
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "margin-bottom",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto") return;
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                if (length.HasValue)
                    style.MarginBottom = length.Value;
            },
            GetValue = style => $"{style.MarginBottom}px"
        });
        
        // margin-left
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "margin-left",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto") return;
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                if (length.HasValue)
                    style.MarginLeft = length.Value;
            },
            GetValue = style => $"{style.MarginLeft}px"
        });
        
        // margin - Shorthand
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "margin",
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["margin-top", "margin-right", "margin-bottom", "margin-left"],
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                var box = CssValueParser.ParseBoxShorthand(value, ctx.CurrentFontSize);
                if (box.HasValue)
                {
                    style.MarginTop = box.Value.top;
                    style.MarginRight = box.Value.right;
                    style.MarginBottom = box.Value.bottom;
                    style.MarginLeft = box.Value.left;
                }
            }
        });
    }
    
    private static void RegisterPaddingProperties()
    {
        // padding-top
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "padding-top",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                if (length.HasValue)
                    style.PaddingTop = length.Value;
            },
            GetValue = style => $"{style.PaddingTop}px"
        });
        
        // padding-right
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "padding-right",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                if (length.HasValue)
                    style.PaddingRight = length.Value;
            },
            GetValue = style => $"{style.PaddingRight}px"
        });
        
        // padding-bottom
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "padding-bottom",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                if (length.HasValue)
                    style.PaddingBottom = length.Value;
            },
            GetValue = style => $"{style.PaddingBottom}px"
        });
        
        // padding-left
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "padding-left",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                if (length.HasValue)
                    style.PaddingLeft = length.Value;
            },
            GetValue = style => $"{style.PaddingLeft}px"
        });
        
        // padding - Shorthand
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "padding",
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["padding-top", "padding-right", "padding-bottom", "padding-left"],
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                var box = CssValueParser.ParseBoxShorthand(value, ctx.CurrentFontSize);
                if (box.HasValue)
                {
                    style.PaddingTop = box.Value.top;
                    style.PaddingRight = box.Value.right;
                    style.PaddingBottom = box.Value.bottom;
                    style.PaddingLeft = box.Value.left;
                }
            }
        });
    }
    
    private static void RegisterSizeProperties()
    {
        // width
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "width",
            Category = "box-model",
            Inherits = false,
            InitialValue = "auto",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto")
                {
                    style.Width = null;
                    return;
                }
                
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                style.Width = length;
            },
            GetValue = style => style.Width.HasValue ? $"{style.Width.Value}px" : "auto"
        });
        
        // height
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "height",
            Category = "box-model",
            Inherits = false,
            InitialValue = "auto",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto")
                {
                    style.Height = null;
                    return;
                }
                
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockHeight);
                style.Height = length;
            },
            GetValue = style => style.Height.HasValue ? $"{style.Height.Value}px" : "auto"
        });
        
        // min-width
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "min-width",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto" || value == "none")
                {
                    style.MinWidth = null;
                    return;
                }
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                style.MinWidth = length;
            },
            GetValue = style => style.MinWidth.HasValue ? $"{style.MinWidth.Value}px" : "0"
        });
        
        // max-width
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "max-width",
            Category = "box-model",
            Inherits = false,
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto" || value == "none")
                {
                    style.MaxWidth = null;
                    return;
                }
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                style.MaxWidth = length;
            },
            GetValue = style => style.MaxWidth.HasValue ? $"{style.MaxWidth.Value}px" : "none"
        });
        
        // min-height
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "min-height",
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto" || value == "none")
                {
                    style.MinHeight = null;
                    return;
                }
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockHeight);
                style.MinHeight = length;
            },
            GetValue = style => style.MinHeight.HasValue ? $"{style.MinHeight.Value}px" : "0"
        });
        
        // max-height
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "max-height",
            Category = "box-model",
            Inherits = false,
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto" || value == "none")
                {
                    style.MaxHeight = null;
                    return;
                }
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockHeight);
                style.MaxHeight = length;
            },
            GetValue = style => style.MaxHeight.HasValue ? $"{style.MaxHeight.Value}px" : "none"
        });
    }
    
    private static void RegisterBorderProperties()
    {
        // border-width properties
        RegisterBorderWidth("border-top-width", (s, v) => s.BorderTopWidth = v, s => s.BorderTopWidth);
        RegisterBorderWidth("border-right-width", (s, v) => s.BorderRightWidth = v, s => s.BorderRightWidth);
        RegisterBorderWidth("border-bottom-width", (s, v) => s.BorderBottomWidth = v, s => s.BorderBottomWidth);
        RegisterBorderWidth("border-left-width", (s, v) => s.BorderLeftWidth = v, s => s.BorderLeftWidth);
        
        // border-style properties
        RegisterBorderStyle("border-top-style", (s, v) => s.BorderTopStyle = v, s => s.BorderTopStyle);
        RegisterBorderStyle("border-right-style", (s, v) => s.BorderRightStyle = v, s => s.BorderRightStyle);
        RegisterBorderStyle("border-bottom-style", (s, v) => s.BorderBottomStyle = v, s => s.BorderBottomStyle);
        RegisterBorderStyle("border-left-style", (s, v) => s.BorderLeftStyle = v, s => s.BorderLeftStyle);
        
        // border-color properties
        RegisterBorderColor("border-top-color", (s, v) => s.BorderTopColor = v, s => s.BorderTopColor);
        RegisterBorderColor("border-right-color", (s, v) => s.BorderRightColor = v, s => s.BorderRightColor);
        RegisterBorderColor("border-bottom-color", (s, v) => s.BorderBottomColor = v, s => s.BorderBottomColor);
        RegisterBorderColor("border-left-color", (s, v) => s.BorderLeftColor = v, s => s.BorderLeftColor);
        
        // border shorthand (width style color)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "border",
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["border-width", "border-style", "border-color"],
            InitialValue = "medium none currentColor",
            Apply = (style, value, ctx) =>
            {
                // Parse border shorthand: width style color
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return;
                
                // Default values
                float width = 3f; // medium
                BorderStyle borderStyle = BorderStyle.None;
                Color? color = null;
                
                foreach (var part in parts)
                {
                    // Check for width keywords
                    if (part == "thin") width = 1f;
                    else if (part == "medium") width = 3f;
                    else if (part == "thick") width = 5f;
                    // Check for style
                    else if (Enum.TryParse<BorderStyle>(part, true, out var parsedStyle))
                        borderStyle = parsedStyle;
                    // Check for color
                    else if (CssValueParser.ParseColor(part) is { } c)
                        color = c;
                    // Otherwise try as length
                    else if (CssValueParser.ParseLength(part, ctx.CurrentFontSize) is { } w)
                        width = w;
                }
                
                // Apply to all sides
                style.BorderTopWidth = style.BorderRightWidth = style.BorderBottomWidth = style.BorderLeftWidth = width;
                style.BorderTopStyle = style.BorderRightStyle = style.BorderBottomStyle = style.BorderLeftStyle = borderStyle;
                style.BorderTopColor = style.BorderRightColor = style.BorderBottomColor = style.BorderLeftColor = color;
            }
        });
        
        // border-width shorthand
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "border-width",
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["border-top-width", "border-right-width", "border-bottom-width", "border-left-width"],
            InitialValue = "medium",
            Apply = (style, value, ctx) =>
            {
                var box = CssValueParser.ParseBoxShorthand(value, ctx.CurrentFontSize);
                if (box.HasValue)
                {
                    style.BorderTopWidth = box.Value.top;
                    style.BorderRightWidth = box.Value.right;
                    style.BorderBottomWidth = box.Value.bottom;
                    style.BorderLeftWidth = box.Value.left;
                }
            }
        });
        
        // border-style shorthand
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "border-style",
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["border-top-style", "border-right-style", "border-bottom-style", "border-left-style"],
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return;
                
                var styles = new BorderStyle[4];
                for (int i = 0; i < parts.Length && i < 4; i++)
                {
                    if (Enum.TryParse<BorderStyle>(parts[i], true, out var s))
                        styles[i] = s;
                }
                
                // Apply 1-4 value pattern
                if (parts.Length == 1)
                {
                    style.BorderTopStyle = style.BorderRightStyle = style.BorderBottomStyle = style.BorderLeftStyle = styles[0];
                }
                else if (parts.Length == 2)
                {
                    style.BorderTopStyle = style.BorderBottomStyle = styles[0];
                    style.BorderRightStyle = style.BorderLeftStyle = styles[1];
                }
                else if (parts.Length == 3)
                {
                    style.BorderTopStyle = styles[0];
                    style.BorderRightStyle = style.BorderLeftStyle = styles[1];
                    style.BorderBottomStyle = styles[2];
                }
                else if (parts.Length >= 4)
                {
                    style.BorderTopStyle = styles[0];
                    style.BorderRightStyle = styles[1];
                    style.BorderBottomStyle = styles[2];
                    style.BorderLeftStyle = styles[3];
                }
            }
        });
        
        // border-color shorthand
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "border-color",
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["border-top-color", "border-right-color", "border-bottom-color", "border-left-color"],
            InitialValue = "currentColor",
            Apply = (style, value, ctx) =>
            {
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return;
                
                var colors = new Color?[4];
                for (int i = 0; i < parts.Length && i < 4; i++)
                {
                    if (parts[i] == "currentColor")
                        colors[i] = style.Color;
                    else
                        colors[i] = CssValueParser.ParseColor(parts[i]);
                }
                
                // Apply 1-4 value pattern
                if (parts.Length == 1)
                {
                    style.BorderTopColor = style.BorderRightColor = style.BorderBottomColor = style.BorderLeftColor = colors[0];
                }
                else if (parts.Length == 2)
                {
                    style.BorderTopColor = style.BorderBottomColor = colors[0];
                    style.BorderRightColor = style.BorderLeftColor = colors[1];
                }
                else if (parts.Length == 3)
                {
                    style.BorderTopColor = colors[0];
                    style.BorderRightColor = style.BorderLeftColor = colors[1];
                    style.BorderBottomColor = colors[2];
                }
                else if (parts.Length >= 4)
                {
                    style.BorderTopColor = colors[0];
                    style.BorderRightColor = colors[1];
                    style.BorderBottomColor = colors[2];
                    style.BorderLeftColor = colors[3];
                }
            }
        });
        
        // Individual border side shorthands (border-top, border-right, etc.)
        RegisterBorderSideShorthand("border-top", 
            (s, w, st, c) => { s.BorderTopWidth = w; s.BorderTopStyle = st; s.BorderTopColor = c; });
        RegisterBorderSideShorthand("border-right", 
            (s, w, st, c) => { s.BorderRightWidth = w; s.BorderRightStyle = st; s.BorderRightColor = c; });
        RegisterBorderSideShorthand("border-bottom", 
            (s, w, st, c) => { s.BorderBottomWidth = w; s.BorderBottomStyle = st; s.BorderBottomColor = c; });
        RegisterBorderSideShorthand("border-left", 
            (s, w, st, c) => { s.BorderLeftWidth = w; s.BorderLeftStyle = st; s.BorderLeftColor = c; });
    }
    
    private static void RegisterBorderSideShorthand(string name, Action<ComputedStyle, float, BorderStyle, Color?> apply)
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = name,
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = [$"{name}-width", $"{name}-style", $"{name}-color"],
            InitialValue = "medium none currentColor",
            Apply = (style, value, ctx) =>
            {
                // Parse border side shorthand: width style color
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return;
                
                // Default values
                float width = 3f; // medium
                BorderStyle borderStyle = BorderStyle.None;
                Color? color = null;
                
                foreach (var part in parts)
                {
                    // Check for width keywords
                    if (part == "thin") width = 1f;
                    else if (part == "medium") width = 3f;
                    else if (part == "thick") width = 5f;
                    // Check for style
                    else if (Enum.TryParse<BorderStyle>(part, true, out var parsedStyle))
                        borderStyle = parsedStyle;
                    // Check for color
                    else if (CssValueParser.ParseColor(part) is { } c)
                        color = c;
                    // Otherwise try as length
                    else if (CssValueParser.ParseLength(part, ctx.CurrentFontSize) is { } w)
                        width = w;
                }
                
                // Apply to the specific side
                apply(style, width, borderStyle, color);
            }
        });
    }
    
    private static void RegisterBorderWidth(string name, Action<ComputedStyle, float> setter, Func<ComputedStyle, float> getter)
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = name,
            Category = "box-model",
            Inherits = false,
            InitialValue = "medium",
            Apply = (style, value, ctx) =>
            {
                float width = value.ToLowerInvariant() switch
                {
                    "thin" => 1f,
                    "medium" => 3f,
                    "thick" => 5f,
                    _ => CssValueParser.ParseLength(value, ctx.CurrentFontSize) ?? 0f
                };
                setter(style, width);
            },
            GetValue = style => $"{getter(style)}px"
        });
    }
    
    private static void RegisterBorderStyle(string name, Action<ComputedStyle, BorderStyle> setter, Func<ComputedStyle, BorderStyle> getter)
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = name,
            Category = "box-model",
            Inherits = false,
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                if (Enum.TryParse<BorderStyle>(value, true, out var borderStyle))
                    setter(style, borderStyle);
            },
            GetValue = style => getter(style).ToString().ToLowerInvariant()
        });
    }
    
    private static void RegisterBorderColor(string name, Action<ComputedStyle, Color?> setter, Func<ComputedStyle, Color?> getter)
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = name,
            Category = "box-model",
            Inherits = false,
            InitialValue = "currentColor",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    setter(style, getter(ctx.ParentStyle));
                    return;
                }
                
                if (value == "currentColor")
                {
                    setter(style, style.Color);
                    return;
                }
                
                var color = CssValueParser.ParseColor(value);
                setter(style, color);
            },
            GetValue = style =>
            {
                var color = getter(style);
                return color.HasValue 
                    ? $"rgb({color.Value.R}, {color.Value.G}, {color.Value.B})"
                    : "currentColor";
            }
        });
    }
    
    private static void RegisterBorderRadiusProperties()
    {
        // border-top-left-radius
        RegisterBorderRadius("border-top-left-radius", (s, v) => s.BorderTopLeftRadius = v, s => s.BorderTopLeftRadius);
        
        // border-top-right-radius
        RegisterBorderRadius("border-top-right-radius", (s, v) => s.BorderTopRightRadius = v, s => s.BorderTopRightRadius);
        
        // border-bottom-right-radius
        RegisterBorderRadius("border-bottom-right-radius", (s, v) => s.BorderBottomRightRadius = v, s => s.BorderBottomRightRadius);
        
        // border-bottom-left-radius
        RegisterBorderRadius("border-bottom-left-radius", (s, v) => s.BorderBottomLeftRadius = v, s => s.BorderBottomLeftRadius);
        
        // border-radius shorthand (1-4 values)
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "border-radius",
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["border-top-left-radius", "border-top-right-radius", "border-bottom-right-radius", "border-bottom-left-radius"],
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return;
                
                var radii = new float[4];
                for (int i = 0; i < parts.Length && i < 4; i++)
                {
                    radii[i] = CssValueParser.ParseLength(parts[i], ctx.CurrentFontSize) ?? 0f;
                }
                
                // Apply 1-4 value pattern
                if (parts.Length == 1)
                {
                    style.BorderTopLeftRadius = style.BorderTopRightRadius = 
                        style.BorderBottomRightRadius = style.BorderBottomLeftRadius = radii[0];
                }
                else if (parts.Length == 2)
                {
                    style.BorderTopLeftRadius = style.BorderBottomRightRadius = radii[0];
                    style.BorderTopRightRadius = style.BorderBottomLeftRadius = radii[1];
                }
                else if (parts.Length == 3)
                {
                    style.BorderTopLeftRadius = radii[0];
                    style.BorderTopRightRadius = style.BorderBottomLeftRadius = radii[1];
                    style.BorderBottomRightRadius = radii[2];
                }
                else if (parts.Length >= 4)
                {
                    style.BorderTopLeftRadius = radii[0];
                    style.BorderTopRightRadius = radii[1];
                    style.BorderBottomRightRadius = radii[2];
                    style.BorderBottomLeftRadius = radii[3];
                }
            }
        });
    }
    
    private static void RegisterBorderRadius(string name, Action<ComputedStyle, float> setter, Func<ComputedStyle, float> getter)
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = name,
            Category = "box-model",
            Inherits = false,
            InitialValue = "0",
            Apply = (style, value, ctx) =>
            {
                var radius = CssValueParser.ParseLength(value, ctx.CurrentFontSize);
                if (radius.HasValue)
                    setter(style, radius.Value);
            },
            GetValue = style => $"{getter(style)}px"
        });
    }
    
    private static void RegisterBoxSizingProperties()
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "box-sizing",
            Category = "box-model",
            Inherits = false,
            InitialValue = "content-box",
            Apply = (style, value, ctx) =>
            {
                if (Enum.TryParse<BoxSizing>(value.Replace("-", ""), true, out var boxSizing))
                    style.BoxSizing = boxSizing;
            },
            GetValue = style => style.BoxSizing == BoxSizing.ContentBox ? "content-box" : "border-box"
        });
    }
    
    private static void RegisterMinMaxProperties()
    {
        // Already registered in RegisterSizeProperties
    }
    
    private static void RegisterOverflowProperties()
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "overflow",
            Category = "box-model",
            Inherits = false,
            IsShorthand = true,
            ExpandsTo = ["overflow-x", "overflow-y"],
            InitialValue = "visible",
            Apply = (style, value, ctx) =>
            {
                if (Enum.TryParse<OverflowType>(value, true, out var overflow))
                {
                    style.OverflowX = overflow;
                    style.OverflowY = overflow;
                }
            }
        });
        
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "overflow-x",
            Category = "box-model",
            Inherits = false,
            InitialValue = "visible",
            Apply = (style, value, ctx) =>
            {
                if (Enum.TryParse<OverflowType>(value, true, out var overflow))
                    style.OverflowX = overflow;
            },
            GetValue = style => style.OverflowX.ToString().ToLowerInvariant()
        });
        
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "overflow-y",
            Category = "box-model",
            Inherits = false,
            InitialValue = "visible",
            Apply = (style, value, ctx) =>
            {
                if (Enum.TryParse<OverflowType>(value, true, out var overflow))
                    style.OverflowY = overflow;
            },
            GetValue = style => style.OverflowY.ToString().ToLowerInvariant()
        });
    }
    
    private static void RegisterPositioningProperties()
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "position",
            Category = "box-model",
            Inherits = false,
            InitialValue = "static",
            Apply = (style, value, ctx) =>
            {
                if (Enum.TryParse<PositionType>(value, true, out var position))
                    style.Position = position;
            },
            GetValue = style => style.Position.ToString().ToLowerInvariant()
        });
        
        RegisterPosition("top", (s, v) => s.Top = v, s => s.Top);
        RegisterPosition("right", (s, v) => s.Right = v, s => s.Right);
        RegisterPosition("bottom", (s, v) => s.Bottom = v, s => s.Bottom);
        RegisterPosition("left", (s, v) => s.Left = v, s => s.Left);
        
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "z-index",
            Category = "box-model",
            Inherits = false,
            InitialValue = "auto",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto")
                {
                    style.ZIndex = null;
                    return;
                }
                if (int.TryParse(value, out var zIndex))
                    style.ZIndex = zIndex;
            },
            GetValue = style => style.ZIndex.HasValue ? style.ZIndex.Value.ToString() : "auto"
        });
    }
    
    private static void RegisterPosition(string name, Action<ComputedStyle, float?> setter, Func<ComputedStyle, float?> getter)
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = name,
            Category = "box-model",
            Inherits = false,
            InitialValue = "auto",
            Apply = (style, value, ctx) =>
            {
                if (value == "auto")
                {
                    setter(style, null);
                    return;
                }
                var length = CssValueParser.ParseLength(value, ctx.CurrentFontSize, ctx.ContainingBlockWidth);
                setter(style, length);
            },
            GetValue = style =>
            {
                var val = getter(style);
                return val.HasValue ? $"{val.Value}px" : "auto";
            }
        });
    }
    
    private static void RegisterVisibilityProperties()
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "visibility",
            Category = "box-model",
            Inherits = true,
            InitialValue = "visible",
            Apply = (style, value, ctx) =>
            {
                if (value == "inherit" && ctx.ParentStyle != null)
                {
                    style.Visibility = ctx.ParentStyle.Visibility;
                    return;
                }
                if (Enum.TryParse<VisibilityType>(value, true, out var visibility))
                    style.Visibility = visibility;
            },
            GetValue = style => style.Visibility.ToString().ToLowerInvariant()
        });
        
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "opacity",
            Category = "box-model",
            Inherits = false,
            InitialValue = "1",
            Apply = (style, value, ctx) =>
            {
                if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var opacity))
                {
                    // Clamp to 0-1 range
                    style.Opacity = System.Math.Max(0f, System.Math.Min(1f, opacity));
                }
            },
            GetValue = style => style.Opacity.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
        });
    }
    
    private static void RegisterBoxShadowProperties()
    {
        CssPropertyRegistry.Register(new CssPropertyDefinition
        {
            Name = "box-shadow",
            Category = "box-model",
            Inherits = false,
            InitialValue = "none",
            Apply = (style, value, ctx) =>
            {
                if (value == "none" || string.IsNullOrWhiteSpace(value))
                {
                    style.BoxShadow = null;
                    return;
                }
                
                // Parse box-shadow: [inset] offset-x offset-y blur-radius [spread-radius] color
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return;
                
                bool inset = false;
                int startIndex = 0;
                
                // Check for inset keyword
                if (parts[0] == "inset")
                {
                    inset = true;
                    startIndex = 1;
                }
                
                if (parts.Length < startIndex + 3)
                    return; // Need at least offset-x, offset-y, color
                
                var shadow = new BoxShadow
                {
                    Inset = inset,
                    OffsetX = CssValueParser.ParseLength(parts[startIndex], ctx.CurrentFontSize) ?? 0f,
                    OffsetY = CssValueParser.ParseLength(parts[startIndex + 1], ctx.CurrentFontSize) ?? 0f,
                    BlurRadius = parts.Length > startIndex + 2 ? (CssValueParser.ParseLength(parts[startIndex + 2], ctx.CurrentFontSize) ?? 0f) : 0f,
                    SpreadRadius = parts.Length > startIndex + 3 ? (CssValueParser.ParseLength(parts[startIndex + 3], ctx.CurrentFontSize) ?? 0f) : 0f,
                    Color = Color.Black // Default black
                };
                
                // Find color (could be before or after blur/spread)
                for (int i = startIndex; i < parts.Length; i++)
                {
                    if (CssValueParser.ParseColor(parts[i]) is { } color)
                    {
                        shadow.Color = color;
                        break;
                    }
                }
                
                style.BoxShadow = shadow;
            },
            GetValue = style => style.BoxShadow == null ? "none" : 
                $"{(style.BoxShadow.Inset ? "inset " : "")}{style.BoxShadow.OffsetX}px {style.BoxShadow.OffsetY}px {style.BoxShadow.BlurRadius}px {style.BoxShadow.SpreadRadius}px"
        });
    }
}
