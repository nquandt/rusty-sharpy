using Femur.Markup.Abstractions.Nodes;

namespace Engine.Framework.Html.Css;

/// <summary>
/// Resolves styles for HTML elements by combining:
/// 1. Browser default styles
/// 2. External/embedded CSS stylesheets (by specificity)
/// 3. Inline style attributes
/// 
/// Uses CssPropertyRegistry for modular, extensible property handling.
/// </summary>
public class StyleResolver
{
    private readonly List<CssStylesheet> _stylesheets = new();
    private CssStylesheet? _userAgentStylesheet; // User agent stylesheet (lowest priority, persists across ClearStylesheets)
    
    // Viewport dimensions for percentage/viewport unit calculations
    public float ViewportWidth { get; set; } = 800f;
    public float ViewportHeight { get; set; } = 600f;
    
    /// <summary>
    /// Adds a stylesheet to the resolver.
    /// Stylesheets are applied in order (later ones override earlier for same specificity).
    /// </summary>
    public void AddStylesheet(CssStylesheet stylesheet)
    {
        _stylesheets.Add(stylesheet);
    }
    
    /// <summary>
    /// Sets the user agent stylesheet (browser default styles).
    /// This stylesheet persists across ClearStylesheets() calls and has the lowest priority.
    /// </summary>
    public void SetUserAgentStylesheet(CssStylesheet stylesheet)
    {
        _userAgentStylesheet = stylesheet;
    }
    
    /// <summary>
    /// Clears all loaded stylesheets (except user agent stylesheet).
    /// </summary>
    public void ClearStylesheets()
    {
        _stylesheets.Clear();
    }
    
    /// <summary>
    /// Resolves the computed style for an element.
    /// </summary>
    public ComputedStyle ResolveStyle(ElementNode element, ComputedStyle? parentStyle, List<ElementNode>? ancestors = null, ElementNode? parentElement = null, List<ElementNode>? siblings = null)
    {
        // 1. Start with default browser styles (includes inheritance from parent)
        var style = DefaultStyles.GetDefaultStyle(element.TagName, parentStyle);
        
        // Create style context for value resolution
        var context = new StyleContext
        {
            ParentStyle = parentStyle,
            CurrentFontSize = style.FontSize,
            RootFontSize = 16f, // TODO: Track actual root font size
            ViewportWidth = ViewportWidth,
            ViewportHeight = ViewportHeight,
            ContainingBlockWidth = ViewportWidth, // Simplified
            ContainingBlockHeight = ViewportHeight
        };
        
        // 2. Apply user agent stylesheet first (lowest priority)
        if (_userAgentStylesheet != null)
        {
            var matchingRules = CssSelectorMatcher.GetMatchingRules(_userAgentStylesheet, element, ancestors, parentElement, siblings);
            
            foreach (var (rule, _, _) in matchingRules)
            {
                ApplyDeclarations(style, rule.Declarations, context);
            }
        }
        
        // 3. Apply CSS rules from document stylesheets (sorted by specificity)
        foreach (var stylesheet in _stylesheets)
        {
            var matchingRules = CssSelectorMatcher.GetMatchingRules(stylesheet, element, ancestors, parentElement, siblings);
            
            foreach (var (rule, _, _) in matchingRules)
            {
                ApplyDeclarations(style, rule.Declarations, context);
            }
        }
        
        // 4. Apply inline style attribute (highest priority except !important)
        if (element.HasAttributes && element.Attributes.TryGetValue("style", out var inlineStyle))
        {
            var inlineDeclarations = ParseInlineStyle(inlineStyle);
            ApplyDeclarations(style, inlineDeclarations, context);
        }
        
        return style;
    }
    
    /// <summary>
    /// Parses an inline style attribute into declarations.
    /// </summary>
    private List<CssDeclaration> ParseInlineStyle(string styleAttr)
    {
        var declarations = new List<CssDeclaration>();
        
        var parts = styleAttr.Split(';', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var colonIndex = part.IndexOf(':');
            if (colonIndex <= 0) continue;
            
            var property = part[..colonIndex].Trim().ToLowerInvariant();
            var value = part[(colonIndex + 1)..].Trim();
            
            bool isImportant = false;
            if (value.EndsWith("!important", StringComparison.OrdinalIgnoreCase))
            {
                isImportant = true;
                value = value[..^10].Trim();
            }
            
            declarations.Add(new CssDeclaration
            {
                Property = property,
                Value = value,
                IsImportant = isImportant
            });
        }
        
        return declarations;
    }
    
    /// <summary>
    /// Applies CSS declarations to a computed style using the property registry.
    /// </summary>
    private void ApplyDeclarations(ComputedStyle style, List<CssDeclaration> declarations, StyleContext context)
    {
        foreach (var decl in declarations)
        {
            // Try the registry first (new modular system)
            if (!CssPropertyRegistry.Apply(style, decl, context))
            {
                // Fall back to legacy handling for any unregistered properties
                ApplyDeclarationLegacy(style, decl, context);
            }
        }
    }
    
    /// <summary>
    /// Legacy declaration application for properties not yet in the registry.
    /// This can be removed once all properties are migrated.
    /// </summary>
    private void ApplyDeclarationLegacy(ComputedStyle style, CssDeclaration decl, StyleContext context)
    {
        // This switch can shrink as we add more properties to the registry
        // Eventually this method can be removed entirely
        switch (decl.Property)
        {
            // Add any properties here that aren't yet in the registry
            default:
                // Unknown property - ignore
                break;
        }
    }
}
