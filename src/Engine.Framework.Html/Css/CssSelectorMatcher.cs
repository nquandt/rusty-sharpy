using Femur.Markup.Abstractions.Nodes;

namespace Engine.Framework.Html.Css;

/// <summary>
/// Matches CSS selectors against HTML elements.
/// </summary>
public static class CssSelectorMatcher
{
    /// <summary>
    /// Checks if a selector matches an element (backward compatibility overload).
    /// </summary>
    public static bool Matches(CssSelector selector, ElementNode element, List<ElementNode>? ancestors = null)
    {
        return Matches(selector, element, ancestors, null, null);
    }
    
    /// <summary>
    /// Recursively match selector parts against ancestors.
    /// </summary>
    private static bool MatchAncestors(List<CssSelectorPart> parts, int partIndex, List<ElementNode> ancestors, int ancestorIndex)
    {
        if (partIndex < 0)
            return true; // All parts matched
            
        if (ancestorIndex >= ancestors.Count)
            return false; // No more ancestors to match against
            
        var part = parts[partIndex];
        var combinator = part.Combinator; // Combinator connecting to next part
        
        switch (combinator)
        {
            case CssCombinator.Descendant:
                // Any ancestor can match
                for (int i = ancestorIndex; i < ancestors.Count; i++)
                {
                    if (PartMatchesElement(part, ancestors[i]))
                    {
                        if (MatchAncestors(parts, partIndex - 1, ancestors, i + 1))
                            return true;
                    }
                }
                return false;
                
            case CssCombinator.Child:
                // Only immediate parent can match
                if (ancestorIndex < ancestors.Count && PartMatchesElement(part, ancestors[ancestorIndex], null, null))
                {
                    return MatchAncestors(parts, partIndex - 1, ancestors, ancestorIndex + 1);
                }
                return false;
                
            case CssCombinator.AdjacentSibling:
                // Match immediate next sibling
                var nextSibling = ancestors[ancestorIndex].GetNextSibling() as ElementNode;
                if (nextSibling != null && PartMatchesElement(part, nextSibling, null, null))
                {
                    return MatchAncestors(parts, partIndex - 1, ancestors, ancestorIndex + 1);
                }
                return false;
                
            case CssCombinator.GeneralSibling:
                // Match any following sibling
                var current = ancestors[ancestorIndex].GetNextSibling();
                while (current != null)
                {
                    if (current is ElementNode sibling && PartMatchesElement(part, sibling, null, null))
                    {
                        if (MatchAncestors(parts, partIndex - 1, ancestors, ancestorIndex + 1))
                            return true;
                    }
                    current = current.GetNextSibling();
                }
                return false;
                
            default:
                // No combinator - shouldn't happen if partIndex > 0
                return PartMatchesElement(part, ancestors[ancestorIndex], null, null) &&
                       MatchAncestors(parts, partIndex - 1, ancestors, ancestorIndex + 1);
        }
    }
    
    /// <summary>
    /// Checks if a selector part matches a specific element.
    /// </summary>
    public static bool PartMatchesElement(CssSelectorPart part, ElementNode element, ElementNode? parentElement = null, List<ElementNode>? siblings = null)
    {
        // Check tag name
        if (!string.IsNullOrEmpty(part.TagName) && part.TagName != "*")
        {
            if (!string.Equals(part.TagName, element.TagName, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        
        // Check ID
        if (!string.IsNullOrEmpty(part.Id))
        {
            if (!element.HasAttributes ||
                !element.Attributes.TryGetValue("id", out var id) ||
                !string.Equals(id, part.Id, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        
        // Check classes
        if (part.HasClasses)
        {
            if (!element.HasAttributes ||
                !element.Attributes.TryGetValue("class", out var classAttr))
            {
                return false;
            }
            
            var elementClasses = classAttr.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var elementClassSet = new HashSet<string>(elementClasses, StringComparer.OrdinalIgnoreCase);
            
            foreach (var className in part.ClassNames)
            {
                if (!elementClassSet.Contains(className))
                    return false;
            }
        }
        
        // Check attribute selectors
        if (part.AttributeSelectors.Count > 0)
        {
            if (!element.HasAttributes)
                return false;
                
            foreach (var attrSelector in part.AttributeSelectors)
            {
                if (!MatchesAttributeSelector(attrSelector, element))
                    return false;
            }
        }
        
        // Check pseudo-classes
        if (part.PseudoClasses.Count > 0)
        {
            foreach (var pseudoClass in part.PseudoClasses)
            {
                if (!MatchesPseudoClass(pseudoClass, element, null, parentElement, siblings))
                    return false;
            }
        }
        
        return true;
    }
    
    private static bool MatchesAttributeSelector(CssAttributeSelector selector, ElementNode element)
    {
        if (!element.HasAttributes)
            return selector.MatchType == CssAttributeMatchType.HasAttribute ? false : false;
            
        if (!element.Attributes.TryGetValue(selector.AttributeName, out var attrValue))
        {
            return selector.MatchType == CssAttributeMatchType.HasAttribute ? false : false;
        }
        
        if (selector.MatchType == CssAttributeMatchType.HasAttribute)
            return true;
            
        if (string.IsNullOrEmpty(selector.Value))
            return false;
            
        var elementValue = attrValue ?? "";
        
        return selector.MatchType switch
        {
            CssAttributeMatchType.Exact => string.Equals(elementValue, selector.Value, StringComparison.OrdinalIgnoreCase),
            CssAttributeMatchType.WordInList => elementValue.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Any(w => string.Equals(w, selector.Value, StringComparison.OrdinalIgnoreCase)),
            CssAttributeMatchType.HyphenPrefix => elementValue == selector.Value || 
                elementValue.StartsWith(selector.Value + "-", StringComparison.OrdinalIgnoreCase),
            CssAttributeMatchType.StartsWith => elementValue.StartsWith(selector.Value, StringComparison.OrdinalIgnoreCase),
            CssAttributeMatchType.EndsWith => elementValue.EndsWith(selector.Value, StringComparison.OrdinalIgnoreCase),
            CssAttributeMatchType.Contains => elementValue.Contains(selector.Value, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }
    
    private static bool MatchesPseudoClass(CssPseudoClass pseudoClass, ElementNode element, List<ElementNode>? ancestors, ElementNode? parentElement, List<ElementNode>? siblings)
    {
        var name = pseudoClass.Name.ToLowerInvariant();
        
        // Structural pseudo-classes
        switch (name)
        {
            case "first-child":
                return IsFirstChild(element, siblings);
            case "last-child":
                return IsLastChild(element, siblings);
            case "only-child":
                return IsOnlyChild(element, siblings);
            case "empty":
                return IsEmpty(element);
            case "root":
                // Root element has no parent
                return element.GetParent() == null;
            case "nth-child":
                return MatchesNthChild(element, siblings, pseudoClass.Argument);
            case "nth-last-child":
                return MatchesNthLastChild(element, siblings, pseudoClass.Argument);
            case "first-of-type":
                return IsFirstOfType(element, siblings);
            case "last-of-type":
                return IsLastOfType(element, siblings);
            case "only-of-type":
                return IsOnlyOfType(element, siblings);
            case "nth-of-type":
                return MatchesNthOfType(element, siblings, pseudoClass.Argument);
            case "nth-last-of-type":
                return MatchesNthLastOfType(element, siblings, pseudoClass.Argument);
            case "not":
                return MatchesNot(element, ancestors, pseudoClass.Argument);
        }
        
        // Interactive pseudo-classes (not yet supported - would need event system)
        if (name == "hover" || name == "focus" || name == "active" || 
            name == "visited" || name == "link" || name == "checked" || 
            name == "disabled" || name == "enabled")
        {
            return false; // Not yet implemented
        }
        
        return false;
    }
    
    private static bool IsFirstChild(ElementNode element, List<ElementNode>? siblings)
    {
        if (siblings == null || siblings.Count == 0)
            return false;
        return siblings[0] == element;
    }
    
    private static bool IsLastChild(ElementNode element, List<ElementNode>? siblings)
    {
        if (siblings == null || siblings.Count == 0)
            return false;
        return siblings[siblings.Count - 1] == element;
    }
    
    private static bool IsOnlyChild(ElementNode element, List<ElementNode>? siblings)
    {
        return siblings != null && siblings.Count == 1 && siblings[0] == element;
    }
    
    private static bool IsEmpty(ElementNode element)
    {
        if (!element.HasChildren)
            return true;
            
        // Check if all children are whitespace-only text nodes
        foreach (var child in element.Children)
        {
            if (child is Femur.Markup.Abstractions.Nodes.TextNode textNode)
            {
                if (!string.IsNullOrWhiteSpace(textNode.Content))
                    return false;
            }
            else
            {
                return false; // Has non-text child
            }
        }
        return true;
    }
    
    private static bool IsFirstOfType(ElementNode element, List<ElementNode>? siblings)
    {
        var tagName = element.TagName;
        
        // Walk backwards through previous siblings
        var current = element.GetPreviousSibling();
        while (current != null)
        {
            if (current is ElementNode prevElement && 
                string.Equals(prevElement.TagName, tagName, StringComparison.OrdinalIgnoreCase))
                return false; // Found another element of same type before this one
            current = current.GetPreviousSibling();
        }
        
        return true; // No previous sibling of same type
    }
    
    private static bool IsLastOfType(ElementNode element, List<ElementNode>? siblings)
    {
        var tagName = element.TagName;
        
        // Walk forwards through next siblings
        var current = element.GetNextSibling();
        while (current != null)
        {
            if (current is ElementNode nextElement && 
                string.Equals(nextElement.TagName, tagName, StringComparison.OrdinalIgnoreCase))
                return false; // Found another element of same type after this one
            current = current.GetNextSibling();
        }
        
        return true; // No next sibling of same type
    }
    
    private static bool IsOnlyOfType(ElementNode element, List<ElementNode>? siblings)
    {
        var tagName = element.TagName;
        
        // Check if any sibling (before or after) has the same tag name
        var prev = element.GetPreviousSibling();
        while (prev != null)
        {
            if (prev is ElementNode prevElement && 
                string.Equals(prevElement.TagName, tagName, StringComparison.OrdinalIgnoreCase))
                return false;
            prev = prev.GetPreviousSibling();
        }
        
        var next = element.GetNextSibling();
        while (next != null)
        {
            if (next is ElementNode nextElement && 
                string.Equals(nextElement.TagName, tagName, StringComparison.OrdinalIgnoreCase))
                return false;
            next = next.GetNextSibling();
        }
        
        return true; // No sibling of same type
    }
    
    private static bool MatchesNthChild(ElementNode element, List<ElementNode>? siblings, string? argument)
    {
        if (string.IsNullOrEmpty(argument))
            return false;
            
        // Get 1-based position (GetSiblingIndex() is 0-based)
        int position = element.GetSiblingIndex() + 1;
        
        // Parse nth expression (e.g., "2n+1", "odd", "even", "5")
        return MatchesNthExpression(position, argument);
    }
    
    private static bool MatchesNthLastChild(ElementNode element, List<ElementNode>? siblings, string? argument)
    {
        if (string.IsNullOrEmpty(argument))
            return false;
            
        // Count siblings to get total count
        int totalSiblings = CountSiblings(element);
        int position = totalSiblings - element.GetSiblingIndex();
        
        return MatchesNthExpression(position, argument);
    }
    
    private static bool MatchesNthOfType(ElementNode element, List<ElementNode>? siblings, string? argument)
    {
        if (string.IsNullOrEmpty(argument))
            return false;
            
        var tagName = element.TagName;
        
        // Count previous siblings of same type
        int typeIndex = 0;
        var current = element.GetPreviousSibling();
        while (current != null)
        {
            if (current is ElementNode prevElement && 
                string.Equals(prevElement.TagName, tagName, StringComparison.OrdinalIgnoreCase))
                typeIndex++;
            current = current.GetPreviousSibling();
        }
        
        return MatchesNthExpression(typeIndex + 1, argument);
    }
    
    private static bool MatchesNthLastOfType(ElementNode element, List<ElementNode>? siblings, string? argument)
    {
        if (string.IsNullOrEmpty(argument))
            return false;
            
        var tagName = element.TagName;
        
        // Count next siblings of same type
        int typeIndex = 0;
        var current = element.GetNextSibling();
        while (current != null)
        {
            if (current is ElementNode nextElement && 
                string.Equals(nextElement.TagName, tagName, StringComparison.OrdinalIgnoreCase))
                typeIndex++;
            current = current.GetNextSibling();
        }
        
        return MatchesNthExpression(typeIndex + 1, argument);
    }
    
    private static int CountSiblings(ElementNode element)
    {
        // Count all siblings by walking both directions
        int count = 1; // Include self
        
        var current = element.GetPreviousSibling();
        while (current != null)
        {
            count++;
            current = current.GetPreviousSibling();
        }
        
        current = element.GetNextSibling();
        while (current != null)
        {
            count++;
            current = current.GetNextSibling();
        }
        
        return count;
    }
    
    private static bool MatchesNthExpression(int position, string expression)
    {
        expression = expression.Trim().ToLowerInvariant();
        
        // Handle keywords
        if (expression == "odd")
            return position % 2 == 1;
        if (expression == "even")
            return position % 2 == 0;
            
        // Handle simple number
        if (int.TryParse(expression, out var num))
            return position == num;
            
        // Handle An+B format (e.g., "2n+1", "3n", "n+5", "-n+3")
        // Format: [A]n[+B] or [+B] or [-B]
        var match = System.Text.RegularExpressions.Regex.Match(expression, @"^(-?\d*)n([+-]\d+)?$");
        if (match.Success)
        {
            int a = 1;
            int b = 0;
            
            if (!string.IsNullOrEmpty(match.Groups[1].Value))
            {
                var aStr = match.Groups[1].Value;
                if (aStr == "-")
                    a = -1;
                else if (aStr == "+" || aStr == "")
                    a = 1;
                else
                    int.TryParse(aStr, out a);
            }
            
            if (!string.IsNullOrEmpty(match.Groups[2].Value))
            {
                int.TryParse(match.Groups[2].Value, out b);
            }
            
            // Check if position matches An+B where n >= 0
            if (a == 0)
                return position == b;
                
            int n = (position - b) / a;
            return n >= 0 && (a * n + b) == position;
        }
        
        return false;
    }
    
    private static bool MatchesNot(ElementNode element, List<ElementNode>? ancestors, string? argument)
    {
        if (string.IsNullOrEmpty(argument))
            return true;
            
        // Parse the :not() selector and check if it doesn't match
        // Simplified: would need to parse selector from argument
        // For now, just return true (don't filter)
        return true;
    }
    
    /// <summary>
    /// Gets all matching rules for an element, sorted by specificity.
    /// </summary>
    public static List<(CssRule rule, CssSelector selector, int specificity)> GetMatchingRules(
        CssStylesheet stylesheet, 
        ElementNode element, 
        List<ElementNode>? ancestors = null,
        ElementNode? parentElement = null,
        List<ElementNode>? siblings = null)
    {
        var matches = new List<(CssRule rule, CssSelector selector, int specificity)>();
        
        foreach (var rule in stylesheet.Rules)
        {
            foreach (var selector in rule.Selectors)
            {
                if (Matches(selector, element, ancestors, parentElement, siblings))
                {
                    var (ids, classes, tags) = selector.GetSpecificity();
                    // Combine into single number for sorting (assuming reasonable limits)
                    int specificity = ids * 10000 + classes * 100 + tags;
                    matches.Add((rule, selector, specificity));
                }
            }
        }
        
        // Sort by specificity (lower to higher, so later rules override earlier)
        matches.Sort((a, b) => a.specificity.CompareTo(b.specificity));
        
        return matches;
    }
    
    /// <summary>
    /// Checks if a selector matches an element.
    /// </summary>
    public static bool Matches(CssSelector selector, ElementNode element, List<ElementNode>? ancestors = null, ElementNode? parentElement = null, List<ElementNode>? siblings = null)
    {
        if (!selector.HasParts)
            return false;
            
        // Start from the last part (the element itself)
        var parts = selector.Parts;
        int partIndex = parts.Count - 1;
        
        // Check if the last part matches the element
        if (!PartMatchesElement(parts[partIndex], element, parentElement, siblings))
            return false;
            
        // If there's only one part, we're done
        if (parts.Count == 1)
            return true;
            
        // Build ancestors list if not provided
        ancestors ??= new List<ElementNode>();
        
        // Match remaining parts against ancestors
        return MatchAncestors(parts, partIndex - 1, ancestors, 0);
    }
}
