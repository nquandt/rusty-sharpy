namespace Engine.Framework.Html.Css;

/// <summary>
/// Represents a complete CSS stylesheet containing multiple rules.
/// </summary>
public class CssStylesheet
{
    private List<CssRule>? _rules;
    
    /// <summary>
    /// All rules in the stylesheet.
    /// </summary>
    public List<CssRule> Rules
    {
        get
        {
            _rules ??= new List<CssRule>();
            return _rules;
        }
    }
    
    public bool HasRules => _rules != null && _rules.Count > 0;
}

/// <summary>
/// Represents a CSS rule (selector + declarations).
/// Example: "h1, .title { color: red; font-size: 24px; }"
/// </summary>
public class CssRule
{
    private List<CssSelector>? _selectors;
    private List<CssDeclaration>? _declarations;
    
    /// <summary>
    /// Selectors for this rule (can be multiple, separated by commas).
    /// </summary>
    public List<CssSelector> Selectors
    {
        get
        {
            _selectors ??= new List<CssSelector>();
            return _selectors;
        }
    }
    
    /// <summary>
    /// Declarations (property: value pairs) in this rule.
    /// </summary>
    public List<CssDeclaration> Declarations
    {
        get
        {
            _declarations ??= new List<CssDeclaration>();
            return _declarations;
        }
    }
    
    public bool HasSelectors => _selectors != null && _selectors.Count > 0;
    public bool HasDeclarations => _declarations != null && _declarations.Count > 0;
}

/// <summary>
/// Represents a CSS selector.
/// Supports: tag, .class, #id, and combinations.
/// Example: "div.container#main"
/// </summary>
public class CssSelector
{
    private List<CssSelectorPart>? _parts;
    
    /// <summary>
    /// Parts of a compound selector chain.
    /// Example: "div .content p" has 3 parts with descendant combinators.
    /// </summary>
    public List<CssSelectorPart> Parts
    {
        get
        {
            _parts ??= new List<CssSelectorPart>();
            return _parts;
        }
    }
    
    public bool HasParts => _parts != null && _parts.Count > 0;
    
    /// <summary>
    /// Calculates specificity as (id count, class count, tag count).
    /// Higher specificity wins in cascade.
    /// </summary>
    public (int ids, int classes, int tags) GetSpecificity()
    {
        if (_parts == null) return (0, 0, 0);
        
        int ids = 0, classes = 0, tags = 0;
        foreach (var part in _parts)
        {
            if (!string.IsNullOrEmpty(part.Id)) ids++;
            if (part.ClassNames != null) classes += part.ClassNames.Count;
            if (!string.IsNullOrEmpty(part.TagName) && part.TagName != "*") tags++;
        }
        return (ids, classes, tags);
    }
    
    /// <summary>
    /// Compares specificity with another selector.
    /// Returns positive if this selector is more specific.
    /// </summary>
    public int CompareSpecificity(CssSelector other)
    {
        var (a1, b1, c1) = GetSpecificity();
        var (a2, b2, c2) = other.GetSpecificity();
        
        if (a1 != a2) return a1 - a2;
        if (b1 != b2) return b1 - b2;
        return c1 - c2;
    }
}

/// <summary>
/// Represents one part of a selector chain.
/// Example: "div.container#main" is one part with tag="div", classes=["container"], id="main"
/// </summary>
public class CssSelectorPart
{
    /// <summary>
    /// Tag name (e.g., "div", "p"). Can be "*" for universal selector.
    /// </summary>
    public string? TagName { get; set; }
    
    /// <summary>
    /// ID selector (without the #).
    /// </summary>
    public string? Id { get; set; }
    
    private List<string>? _classNames;
    
    /// <summary>
    /// Class selectors (without the .).
    /// </summary>
    public List<string> ClassNames
    {
        get
        {
            _classNames ??= new List<string>();
            return _classNames;
        }
    }
    
    public bool HasClasses => _classNames != null && _classNames.Count > 0;
    
    /// <summary>
    /// Attribute selectors.
    /// </summary>
    public List<CssAttributeSelector> AttributeSelectors { get; set; } = new();
    
    /// <summary>
    /// Pseudo-classes (e.g., :first-child, :nth-child(2)).
    /// </summary>
    public List<CssPseudoClass> PseudoClasses { get; set; } = new();
    
    /// <summary>
    /// Combinator to the next part (space = descendant, > = child, + = adjacent sibling, ~ = general sibling).
    /// </summary>
    public CssCombinator Combinator { get; set; } = CssCombinator.None;
}

/// <summary>
/// Attribute selector definition.
/// </summary>
public class CssAttributeSelector
{
    public string AttributeName { get; set; } = "";
    public CssAttributeMatchType MatchType { get; set; } = CssAttributeMatchType.HasAttribute;
    public string? Value { get; set; }
}

/// <summary>
/// Attribute selector match types.
/// </summary>
public enum CssAttributeMatchType
{
    HasAttribute,      // [attr]
    Exact,             // [attr=value]
    WordInList,        // [attr~=value]
    HyphenPrefix,      // [attr|=value]
    StartsWith,        // [attr^=value]
    EndsWith,          // [attr$=value]
    Contains           // [attr*=value]
}

/// <summary>
/// Pseudo-class definition.
/// </summary>
public class CssPseudoClass
{
    public string Name { get; set; } = "";
    public string? Argument { get; set; } // For :nth-child(2n+1), etc.
}


/// <summary>
/// CSS selector combinators.
/// </summary>
public enum CssCombinator
{
    /// <summary>No combinator (end of selector or single selector)</summary>
    None,
    /// <summary>Descendant combinator (space)</summary>
    Descendant,
    /// <summary>Child combinator (>)</summary>
    Child,
    /// <summary>Adjacent sibling combinator (+)</summary>
    AdjacentSibling,
    /// <summary>General sibling combinator (~)</summary>
    GeneralSibling
}

/// <summary>
/// Represents a CSS declaration (property: value).
/// Example: "color: red" or "margin: 10px 20px"
/// </summary>
public class CssDeclaration
{
    /// <summary>
    /// Property name (e.g., "color", "margin-top").
    /// </summary>
    public string Property { get; set; } = string.Empty;
    
    /// <summary>
    /// Raw value string (e.g., "red", "10px", "#ff0000").
    /// </summary>
    public string Value { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether this declaration has !important.
    /// </summary>
    public bool IsImportant { get; set; }
}
