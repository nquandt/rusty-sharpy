namespace Engine.Framework.Html;

/// <summary>
/// Represents the computed layout for an element - its position and size.
/// </summary>
public class LayoutBox
{
    /// <summary>
    /// X position relative to parent (or viewport for root).
    /// </summary>
    public float X { get; set; }
    
    /// <summary>
    /// Y position relative to parent (or viewport for root).
    /// </summary>
    public float Y { get; set; }
    
    /// <summary>
    /// Content width (excluding padding/margin).
    /// </summary>
    public float Width { get; set; }
    
    /// <summary>
    /// Content height (excluding padding/margin).
    /// </summary>
    public float Height { get; set; }
    
    /// <summary>
    /// The computed style for this element.
    /// </summary>
    public ComputedStyle Style { get; set; } = new();
    
    /// <summary>
    /// The original HTML tag name.
    /// </summary>
    public string TagName { get; set; } = "";
    
    /// <summary>
    /// Text content for text nodes.
    /// </summary>
    public string? Text { get; set; }
    
    /// <summary>
    /// Whether this is a text node (vs element node).
    /// </summary>
    public bool IsTextNode { get; set; }
    
    /// <summary>
    /// Child layout boxes.
    /// </summary>
    public List<LayoutBox> Children { get; } = new();
    
    /// <summary>
    /// Additional data for specific elements (e.g., list item number, link href).
    /// </summary>
    public Dictionary<string, string> Attributes { get; } = new();
    
    /// <summary>
    /// Total width including padding, border, and margin.
    /// </summary>
    public float TotalWidth => 
        Style.MarginLeft + 
        Style.BorderLeftWidth + Style.PaddingLeft + 
        Width + 
        Style.PaddingRight + Style.BorderRightWidth + 
        Style.MarginRight;
    
    /// <summary>
    /// Total height including padding, border, and margin.
    /// </summary>
    public float TotalHeight => 
        Style.MarginTop + 
        Style.BorderTopWidth + Style.PaddingTop + 
        Height + 
        Style.PaddingBottom + Style.BorderBottomWidth + 
        Style.MarginBottom;
    
    /// <summary>
    /// Content X position (after margin, border, and padding).
    /// </summary>
    public float ContentX => X + Style.MarginLeft + Style.BorderLeftWidth + Style.PaddingLeft;
    
    /// <summary>
    /// Content Y position (after margin, border, and padding).
    /// </summary>
    public float ContentY => Y + Style.MarginTop + Style.BorderTopWidth + Style.PaddingTop;
    
    /// <summary>
    /// Background X position (inside margin, includes border and padding).
    /// </summary>
    public float BackgroundX => X + Style.MarginLeft;
    
    /// <summary>
    /// Background Y position (inside margin, includes border and padding).
    /// </summary>
    public float BackgroundY => Y + Style.MarginTop;
    
    /// <summary>
    /// Background width (includes border and padding).
    /// </summary>
    public float BackgroundWidth => Style.BorderLeftWidth + Style.PaddingLeft + Width + Style.PaddingRight + Style.BorderRightWidth;
    
    /// <summary>
    /// Background height (includes border and padding).
    /// </summary>
    public float BackgroundHeight => Style.BorderTopWidth + Style.PaddingTop + Height + Style.PaddingBottom + Style.BorderBottomWidth;
}
