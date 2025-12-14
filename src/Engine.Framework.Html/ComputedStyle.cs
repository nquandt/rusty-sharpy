using Engine.Framework;

namespace Engine.Framework.Html;

/// <summary>
/// Represents the computed style properties for an HTML element.
/// </summary>
public class ComputedStyle
{
    // Colors - using Engine.Framework.Color
    public Color Color { get; set; } = Color.Black;
    public Color? BackgroundColor { get; set; } = null;
    public BackgroundImage? BackgroundImage { get; set; } = null;
    
    // Box shadow
    public BoxShadow? BoxShadow { get; set; } = null;
    
    // Typography
    public float FontSize { get; set; } = 16f;
    public bool Bold { get; set; } = false;
    public bool Italic { get; set; } = false;
    public string FontFamily { get; set; } = "Default";
    public float? LineHeight { get; set; } = null; // null = normal (1.2 * font-size)
    public TextAlignType TextAlign { get; set; } = TextAlignType.Left;
    public TextDecorationType TextDecoration { get; set; } = TextDecorationType.None;
    public Color? TextDecorationColor { get; set; } = null;
    public TextTransformType TextTransform { get; set; } = TextTransformType.None;
    public WhiteSpaceType WhiteSpace { get; set; } = WhiteSpaceType.Normal;
    public float LetterSpacing { get; set; } = 0f;
    public float WordSpacing { get; set; } = 0f;
    
    // Spacing (in pixels)
    public float MarginTop { get; set; } = 0;
    public float MarginRight { get; set; } = 0;
    public float MarginBottom { get; set; } = 0;
    public float MarginLeft { get; set; } = 0;
    
    public float PaddingTop { get; set; } = 0;
    public float PaddingRight { get; set; } = 0;
    public float PaddingBottom { get; set; } = 0;
    public float PaddingLeft { get; set; } = 0;
    
    // Display properties
    public DisplayType Display { get; set; } = DisplayType.Block;
    
    // Size constraints
    public float? Width { get; set; } = null;
    public float? Height { get; set; } = null;
    
    // Borders
    public float BorderTopWidth { get; set; } = 0;
    public float BorderRightWidth { get; set; } = 0;
    public float BorderBottomWidth { get; set; } = 0;
    public float BorderLeftWidth { get; set; } = 0;
    
    public BorderStyle BorderTopStyle { get; set; } = BorderStyle.None;
    public BorderStyle BorderRightStyle { get; set; } = BorderStyle.None;
    public BorderStyle BorderBottomStyle { get; set; } = BorderStyle.None;
    public BorderStyle BorderLeftStyle { get; set; } = BorderStyle.None;
    
    public Color? BorderTopColor { get; set; } = null;
    public Color? BorderRightColor { get; set; } = null;
    public Color? BorderBottomColor { get; set; } = null;
    public Color? BorderLeftColor { get; set; } = null;
    
    // Border radius
    public float BorderTopLeftRadius { get; set; } = 0;
    public float BorderTopRightRadius { get; set; } = 0;
    public float BorderBottomRightRadius { get; set; } = 0;
    public float BorderBottomLeftRadius { get; set; } = 0;
    
    // Box sizing
    public BoxSizing BoxSizing { get; set; } = BoxSizing.ContentBox;
    
    // Min/Max constraints
    public float? MinWidth { get; set; } = null;
    public float? MaxWidth { get; set; } = null;
    public float? MinHeight { get; set; } = null;
    public float? MaxHeight { get; set; } = null;
    
    // Overflow
    public OverflowType OverflowX { get; set; } = OverflowType.Visible;
    public OverflowType OverflowY { get; set; } = OverflowType.Visible;
    
    // Positioning
    public PositionType Position { get; set; } = PositionType.Static;
    public float? Top { get; set; } = null;
    public float? Right { get; set; } = null;
    public float? Bottom { get; set; } = null;
    public float? Left { get; set; } = null;
    public int? ZIndex { get; set; } = null;
    
    // Visibility
    public VisibilityType Visibility { get; set; } = VisibilityType.Visible;
    public float Opacity { get; set; } = 1.0f;
    
    /// <summary>
    /// Creates a copy of this style.
    /// </summary>
    public ComputedStyle Clone()
    {
        return new ComputedStyle
        {
            Color = Color,
            BackgroundColor = BackgroundColor,
            FontSize = FontSize,
            Bold = Bold,
            Italic = Italic,
            FontFamily = FontFamily,
            LineHeight = LineHeight,
            TextAlign = TextAlign,
            TextDecoration = TextDecoration,
            TextDecorationColor = TextDecorationColor,
            TextTransform = TextTransform,
            WhiteSpace = WhiteSpace,
            LetterSpacing = LetterSpacing,
            WordSpacing = WordSpacing,
            BoxShadow = BoxShadow,
            BackgroundImage = BackgroundImage,
            MarginTop = MarginTop,
            MarginRight = MarginRight,
            MarginBottom = MarginBottom,
            MarginLeft = MarginLeft,
            PaddingTop = PaddingTop,
            PaddingRight = PaddingRight,
            PaddingBottom = PaddingBottom,
            PaddingLeft = PaddingLeft,
            Display = Display,
            Width = Width,
            Height = Height,
            BorderTopWidth = BorderTopWidth,
            BorderRightWidth = BorderRightWidth,
            BorderBottomWidth = BorderBottomWidth,
            BorderLeftWidth = BorderLeftWidth,
            BorderTopStyle = BorderTopStyle,
            BorderRightStyle = BorderRightStyle,
            BorderBottomStyle = BorderBottomStyle,
            BorderLeftStyle = BorderLeftStyle,
            BorderTopColor = BorderTopColor,
            BorderRightColor = BorderRightColor,
            BorderBottomColor = BorderBottomColor,
            BorderLeftColor = BorderLeftColor,
            BorderTopLeftRadius = BorderTopLeftRadius,
            BorderTopRightRadius = BorderTopRightRadius,
            BorderBottomRightRadius = BorderBottomRightRadius,
            BorderBottomLeftRadius = BorderBottomLeftRadius,
            BoxSizing = BoxSizing,
            MinWidth = MinWidth,
            MaxWidth = MaxWidth,
            MinHeight = MinHeight,
            MaxHeight = MaxHeight,
            OverflowX = OverflowX,
            OverflowY = OverflowY,
            Position = Position,
            Top = Top,
            Right = Right,
            Bottom = Bottom,
            Left = Left,
            ZIndex = ZIndex,
            Visibility = Visibility,
            Opacity = Opacity
        };
    }
}

/// <summary>
/// Display type for elements.
/// </summary>
public enum DisplayType
{
    Block,
    Inline,
    InlineBlock,
    None
}

/// <summary>
/// Border style for elements.
/// </summary>
public enum BorderStyle
{
    None,
    Solid,
    Dashed,
    Dotted,
    Double,
    Groove,
    Ridge,
    Inset,
    Outset
}

/// <summary>
/// Box sizing model.
/// </summary>
public enum BoxSizing
{
    ContentBox,  // width/height apply to content only
    BorderBox    // width/height include padding and border
}

/// <summary>
/// Overflow handling.
/// </summary>
public enum OverflowType
{
    Visible,
    Hidden,
    Scroll,
    Auto
}

/// <summary>
/// Position type for elements.
/// </summary>
public enum PositionType
{
    Static,
    Relative,
    Absolute,
    Fixed,
    Sticky
}

/// <summary>
/// Visibility type for elements.
/// </summary>
public enum VisibilityType
{
    Visible,
    Hidden,
    Collapse
}

/// <summary>
/// Text alignment type.
/// </summary>
public enum TextAlignType
{
    Left,
    Right,
    Center,
    Justify
}

/// <summary>
/// Text decoration type.
/// </summary>
public enum TextDecorationType
{
    None,
    Underline,
    Overline,
    LineThrough
}

/// <summary>
/// Text transform type.
/// </summary>
public enum TextTransformType
{
    None,
    Uppercase,
    Lowercase,
    Capitalize
}

/// <summary>
/// White space handling type.
/// </summary>
public enum WhiteSpaceType
{
    Normal,
    Nowrap,
    Pre,
    PreWrap,
    PreLine
}

/// <summary>
/// Box shadow definition.
/// </summary>
public class BoxShadow
{
    public float OffsetX { get; set; }
    public float OffsetY { get; set; }
    public float BlurRadius { get; set; }
    public float SpreadRadius { get; set; }
    public Color Color { get; set; }
    public bool Inset { get; set; }
}

/// <summary>
/// Background image definition (gradients or image URLs).
/// </summary>
public abstract class BackgroundImage
{
}

/// <summary>
/// Linear gradient background.
/// </summary>
public class LinearGradient : BackgroundImage
{
    public float Angle { get; set; } // In degrees, 0 = to right, 90 = to bottom
    public List<(Color Color, float Stop)> ColorStops { get; set; } = new();
}

/// <summary>
/// Radial gradient background.
/// </summary>
public class RadialGradient : BackgroundImage
{
    public float CenterX { get; set; } // Percentage or length
    public float CenterY { get; set; } // Percentage or length
    public float RadiusX { get; set; }
    public float RadiusY { get; set; }
    public List<(Color Color, float Stop)> ColorStops { get; set; } = new();
}
