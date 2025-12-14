namespace Engine.Framework.Html.Css;

/// <summary>
/// Metadata about a CSS property including how it should be parsed,
/// whether it inherits, and its initial value.
/// </summary>
public class CssPropertyDefinition
{
    /// <summary>
    /// The CSS property name (e.g., "color", "margin-top").
    /// </summary>
    public required string Name { get; init; }
    
    /// <summary>
    /// Whether this property inherits from parent elements.
    /// Examples: color, font-size inherit; margin, padding do not.
    /// </summary>
    public bool Inherits { get; init; } = false;
    
    /// <summary>
    /// The initial value used when property is not set and doesn't inherit.
    /// </summary>
    public string InitialValue { get; init; } = "";
    
    /// <summary>
    /// Function to apply this property's value to a ComputedStyle.
    /// </summary>
    public required Action<ComputedStyle, string, StyleContext> Apply { get; init; }
    
    /// <summary>
    /// Optional function to get this property's current value from a ComputedStyle.
    /// Useful for inheritance and debugging.
    /// </summary>
    public Func<ComputedStyle, string>? GetValue { get; init; }
    
    /// <summary>
    /// Property categories for organization (e.g., "box-model", "typography", "color").
    /// </summary>
    public string Category { get; init; } = "misc";
    
    /// <summary>
    /// Whether this is a shorthand property that expands to multiple properties.
    /// </summary>
    public bool IsShorthand { get; init; } = false;
    
    /// <summary>
    /// For shorthand properties, the list of longhand properties it expands to.
    /// </summary>
    public string[]? ExpandsTo { get; init; }
}

/// <summary>
/// Context passed to property Apply functions with useful information
/// for resolving relative values.
/// </summary>
public class StyleContext
{
    /// <summary>
    /// Parent element's computed style (for inheritance).
    /// </summary>
    public ComputedStyle? ParentStyle { get; init; }
    
    /// <summary>
    /// Font size of the parent (for em units).
    /// </summary>
    public float ParentFontSize => ParentStyle?.FontSize ?? 16f;
    
    /// <summary>
    /// Current element's font size (for em units in non-font properties).
    /// </summary>
    public float CurrentFontSize { get; set; } = 16f;
    
    /// <summary>
    /// Root font size (for rem units).
    /// </summary>
    public float RootFontSize { get; init; } = 16f;
    
    /// <summary>
    /// Viewport width (for vw units and percentage widths).
    /// </summary>
    public float ViewportWidth { get; init; } = 800f;
    
    /// <summary>
    /// Viewport height (for vh units and percentage heights).
    /// </summary>
    public float ViewportHeight { get; init; } = 600f;
    
    /// <summary>
    /// Containing block width (for percentage calculations).
    /// </summary>
    public float ContainingBlockWidth { get; init; } = 800f;
    
    /// <summary>
    /// Containing block height (for percentage calculations).
    /// </summary>
    public float ContainingBlockHeight { get; init; } = 600f;
}
