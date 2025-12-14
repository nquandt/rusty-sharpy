namespace Engine.Framework.Html.Css;

/// <summary>
/// Central registry for CSS property definitions.
/// Properties register themselves here, enabling a modular architecture
/// where each CSS module can be in its own file.
/// 
/// Usage:
///   1. Define properties in module files (e.g., ColorProperties.cs)
///   2. Call CssPropertyRegistry.Register() for each property
///   3. StyleResolver uses the registry to apply declarations
/// </summary>
public static class CssPropertyRegistry
{
    private static readonly Dictionary<string, CssPropertyDefinition> _properties = 
        new(StringComparer.OrdinalIgnoreCase);
    
    private static readonly Dictionary<string, List<CssPropertyDefinition>> _byCategory = new();
    
    private static bool _initialized = false;
    
    // Cached inheritable properties list (computed once after initialization)
    private static List<CssPropertyDefinition>? _inheritableProperties;
    
    /// <summary>
    /// Registers a CSS property definition.
    /// </summary>
    public static void Register(CssPropertyDefinition definition)
    {
        _properties[definition.Name] = definition;
        
        // Track by category
        if (!_byCategory.TryGetValue(definition.Category, out var list))
        {
            list = new List<CssPropertyDefinition>();
            _byCategory[definition.Category] = list;
        }
        list.Add(definition);
    }
    
    /// <summary>
    /// Gets a property definition by name.
    /// </summary>
    public static CssPropertyDefinition? Get(string propertyName)
    {
        EnsureInitialized();
        return _properties.TryGetValue(propertyName, out var def) ? def : null;
    }
    
    /// <summary>
    /// Gets all registered properties.
    /// </summary>
    public static IEnumerable<CssPropertyDefinition> GetAll()
    {
        EnsureInitialized();
        return _properties.Values;
    }
    
    /// <summary>
    /// Gets all properties in a category.
    /// </summary>
    public static IEnumerable<CssPropertyDefinition> GetByCategory(string category)
    {
        EnsureInitialized();
        return _byCategory.TryGetValue(category, out var list) 
            ? list 
            : Enumerable.Empty<CssPropertyDefinition>();
    }
    
    /// <summary>
    /// Gets all inheritable properties.
    /// </summary>
    public static IEnumerable<CssPropertyDefinition> GetInheritable()
    {
        EnsureInitialized();
        
        // Cache inheritable properties to avoid LINQ filtering on every call
        if (_inheritableProperties == null)
        {
            _inheritableProperties = new List<CssPropertyDefinition>();
            foreach (var prop in _properties.Values)
            {
                if (prop.Inherits)
                {
                    _inheritableProperties.Add(prop);
                }
            }
        }
        
        return _inheritableProperties;
    }
    
    /// <summary>
    /// Checks if a property is registered.
    /// </summary>
    public static bool IsRegistered(string propertyName)
    {
        EnsureInitialized();
        return _properties.ContainsKey(propertyName);
    }
    
    /// <summary>
    /// Applies a CSS declaration to a computed style using the registered property definition.
    /// </summary>
    public static bool Apply(ComputedStyle style, CssDeclaration declaration, StyleContext context)
    {
        EnsureInitialized();
        
        var def = Get(declaration.Property);
        if (def == null)
            return false; // Unknown property
            
        // Handle shorthand expansion
        if (def.IsShorthand && def.ExpandsTo != null)
        {
            // Shorthand Apply should handle expansion internally
            def.Apply(style, declaration.Value, context);
            return true;
        }
        
        def.Apply(style, declaration.Value, context);
        return true;
    }
    
    /// <summary>
    /// Applies inheritance for all inheritable properties.
    /// </summary>
    public static void ApplyInheritance(ComputedStyle style, ComputedStyle? parentStyle)
    {
        if (parentStyle == null) return;
        
        EnsureInitialized();
        
        foreach (var prop in GetInheritable())
        {
            if (prop.GetValue != null)
            {
                var parentValue = prop.GetValue(parentStyle);
                if (!string.IsNullOrEmpty(parentValue))
                {
                    var context = new StyleContext { ParentStyle = parentStyle };
                    prop.Apply(style, parentValue, context);
                }
            }
        }
    }
    
    /// <summary>
    /// Ensures all property modules are initialized.
    /// </summary>
    private static void EnsureInitialized()
    {
        if (_initialized) return;
        
        // Initialize all property modules
        // Each module's static constructor registers its properties
        CssColorProperties.Initialize();
        CssTypographyProperties.Initialize();
        CssBoxModelProperties.Initialize();
        CssDisplayProperties.Initialize();
        
        _initialized = true;
    }
    
    /// <summary>
    /// Resets the registry (useful for testing).
    /// </summary>
    internal static void Reset()
    {
        _properties.Clear();
        _byCategory.Clear();
        _inheritableProperties = null; // Invalidate cache
        _initialized = false;
    }
}
