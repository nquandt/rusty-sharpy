using System.Text;

namespace Engine.Framework.Html.Css;

/// <summary>
/// Streaming CSS parser that reads CSS text and builds a stylesheet AST.
/// 
/// PARSING STRATEGY:
/// - Character-by-character parsing with state machine
/// - Handles selectors, declarations, comments, strings
/// - Supports basic CSS3 syntax
/// </summary>
public class CssParser
{
    private enum ParserState
    {
        Default,
        InSelector,
        InDeclarationBlock,
        InPropertyName,
        InPropertyValue,
        InComment,
        InString
    }
    
    private readonly string _css;
    private int _position;
    private ParserState _state;
    private char _stringDelimiter;
    
    private readonly StringBuilder _buffer = new();
    private CssStylesheet? _stylesheet;
    private CssRule? _currentRule;
    private CssDeclaration? _currentDeclaration;
    
    private CssParser(string css)
    {
        _css = css ?? string.Empty;
        _position = 0;
        _state = ParserState.Default;
    }
    
    /// <summary>
    /// Parses CSS text into a stylesheet.
    /// </summary>
    public static CssStylesheet Parse(string css)
    {
        var parser = new CssParser(css);
        return parser.ParseInternal();
    }
    
    private CssStylesheet ParseInternal()
    {
        _stylesheet = new CssStylesheet();
        _state = ParserState.Default;
        
        while (_position < _css.Length)
        {
            char c = _css[_position];
            
            // Handle comments first (can appear almost anywhere)
            if (c == '/' && Peek() == '*' && _state != ParserState.InString)
            {
                SkipComment();
                continue;
            }
            
            switch (_state)
            {
                case ParserState.Default:
                    ProcessDefaultState(c);
                    break;
                    
                case ParserState.InSelector:
                    ProcessSelectorState(c);
                    break;
                    
                case ParserState.InDeclarationBlock:
                    ProcessDeclarationBlockState(c);
                    break;
                    
                case ParserState.InPropertyName:
                    ProcessPropertyNameState(c);
                    break;
                    
                case ParserState.InPropertyValue:
                    ProcessPropertyValueState(c);
                    break;
                    
                case ParserState.InString:
                    ProcessStringState(c);
                    break;
            }
            
            _position++;
        }
        
        // Handle any remaining content
        FinalizeCurrentRule();
        
        return _stylesheet;
    }
    
    private void ProcessDefaultState(char c)
    {
        if (char.IsWhiteSpace(c))
            return;
            
        // Start of a selector
        _state = ParserState.InSelector;
        _currentRule = new CssRule();
        _buffer.Clear();
        _buffer.Append(c);
    }
    
    private void ProcessSelectorState(char c)
    {
        if (c == '{')
        {
            // End of selector, start declaration block
            FinalizeSelectorList();
            _state = ParserState.InDeclarationBlock;
            _buffer.Clear();
        }
        else if (c == ',')
        {
            // Multiple selectors
            _buffer.Append(c);
        }
        else
        {
            _buffer.Append(c);
        }
    }
    
    private void ProcessDeclarationBlockState(char c)
    {
        if (char.IsWhiteSpace(c))
            return;
            
        if (c == '}')
        {
            // End of declaration block
            FinalizeCurrentRule();
            _state = ParserState.Default;
        }
        else
        {
            // Start of property name
            _state = ParserState.InPropertyName;
            _currentDeclaration = new CssDeclaration();
            _buffer.Clear();
            _buffer.Append(c);
        }
    }
    
    private void ProcessPropertyNameState(char c)
    {
        if (c == ':')
        {
            // End of property name, start value
            if (_currentDeclaration != null)
            {
                _currentDeclaration.Property = _buffer.ToString().Trim().ToLowerInvariant();
            }
            _buffer.Clear();
            _state = ParserState.InPropertyValue;
        }
        else if (c == '}')
        {
            // Malformed CSS, end block
            _state = ParserState.Default;
            FinalizeCurrentRule();
        }
        else
        {
            _buffer.Append(c);
        }
    }
    
    private void ProcessPropertyValueState(char c)
    {
        if (c == '\'' || c == '"')
        {
            // Start of string
            _stringDelimiter = c;
            _buffer.Append(c);
            _state = ParserState.InString;
        }
        else if (c == ';')
        {
            // End of declaration
            FinalizeDeclaration();
            _state = ParserState.InDeclarationBlock;
        }
        else if (c == '}')
        {
            // End of declaration block (last declaration without semicolon)
            FinalizeDeclaration();
            FinalizeCurrentRule();
            _state = ParserState.Default;
        }
        else
        {
            _buffer.Append(c);
        }
    }
    
    private void ProcessStringState(char c)
    {
        _buffer.Append(c);
        
        if (c == _stringDelimiter && !IsEscaped())
        {
            // End of string
            _state = ParserState.InPropertyValue;
        }
    }
    
    private void SkipComment()
    {
        _position += 2; // Skip /*
        while (_position < _css.Length - 1)
        {
            if (_css[_position] == '*' && _css[_position + 1] == '/')
            {
                _position += 1; // Will be incremented again in main loop
                return;
            }
            _position++;
        }
    }
    
    private char Peek(int offset = 1)
    {
        int index = _position + offset;
        return index < _css.Length ? _css[index] : '\0';
    }
    
    private bool IsEscaped()
    {
        if (_position == 0) return false;
        int backslashes = 0;
        int pos = _position - 1;
        while (pos >= 0 && _css[pos] == '\\')
        {
            backslashes++;
            pos--;
        }
        return backslashes % 2 == 1;
    }
    
    private void FinalizeSelectorList()
    {
        if (_currentRule == null) return;
        
        var selectorText = _buffer.ToString().Trim();
        var selectorStrings = selectorText.Split(',', StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var sel in selectorStrings)
        {
            var selector = ParseSelector(sel.Trim());
            if (selector != null)
            {
                _currentRule.Selectors.Add(selector);
            }
        }
    }
    
    private CssSelector? ParseSelector(string selectorText)
    {
        if (string.IsNullOrWhiteSpace(selectorText))
            return null;
            
        var selector = new CssSelector();
        var parts = new List<(string text, CssCombinator combinator)>();
        
        // Split by combinators while preserving them
        var currentPart = new StringBuilder();
        CssCombinator pendingCombinator = CssCombinator.None;
        
        for (int i = 0; i < selectorText.Length; i++)
        {
            char c = selectorText[i];
            
            if (c == '>')
            {
                if (currentPart.Length > 0)
                {
                    parts.Add((currentPart.ToString().Trim(), pendingCombinator));
                    currentPart.Clear();
                }
                pendingCombinator = CssCombinator.Child;
            }
            else if (c == '+')
            {
                if (currentPart.Length > 0)
                {
                    parts.Add((currentPart.ToString().Trim(), pendingCombinator));
                    currentPart.Clear();
                }
                pendingCombinator = CssCombinator.AdjacentSibling;
            }
            else if (c == '~')
            {
                if (currentPart.Length > 0)
                {
                    parts.Add((currentPart.ToString().Trim(), pendingCombinator));
                    currentPart.Clear();
                }
                pendingCombinator = CssCombinator.GeneralSibling;
            }
            else if (char.IsWhiteSpace(c))
            {
                // Could be descendant combinator or just whitespace around other combinators
                if (currentPart.Length > 0)
                {
                    // Check if next non-whitespace is a combinator
                    int j = i + 1;
                    while (j < selectorText.Length && char.IsWhiteSpace(selectorText[j])) j++;
                    
                    if (j < selectorText.Length && (selectorText[j] == '>' || selectorText[j] == '+' || selectorText[j] == '~'))
                    {
                        // The combinator will be handled next iteration
                        parts.Add((currentPart.ToString().Trim(), pendingCombinator));
                        currentPart.Clear();
                        pendingCombinator = CssCombinator.None;
                    }
                    else if (j < selectorText.Length && !char.IsWhiteSpace(selectorText[j]))
                    {
                        // Descendant combinator (space)
                        parts.Add((currentPart.ToString().Trim(), pendingCombinator));
                        currentPart.Clear();
                        pendingCombinator = CssCombinator.Descendant;
                    }
                }
            }
            else
            {
                currentPart.Append(c);
            }
        }
        
        // Add last part
        if (currentPart.Length > 0)
        {
            parts.Add((currentPart.ToString().Trim(), pendingCombinator));
        }
        
        // Parse each part into CssSelectorPart
        for (int i = 0; i < parts.Count; i++)
        {
            var (text, combinator) = parts[i];
            var part = ParseSelectorPart(text);
            if (part != null)
            {
                // Set combinator to next part (except for last)
                if (i < parts.Count - 1)
                {
                    part.Combinator = parts[i + 1].combinator;
                }
                selector.Parts.Add(part);
            }
        }
        
        return selector.HasParts ? selector : null;
    }
    
    private CssSelectorPart? ParseSelectorPart(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
            
        var part = new CssSelectorPart();
        var buffer = new StringBuilder();
        var mode = 'T'; // T=tag, C=class, I=id, A=attribute, P=pseudo
        
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            
            if (c == '.')
            {
                FlushBuffer(part, buffer, mode);
                mode = 'C';
                i++;
            }
            else if (c == '#')
            {
                FlushBuffer(part, buffer, mode);
                mode = 'I';
                i++;
            }
            else if (c == '[')
            {
                // Attribute selector
                FlushBuffer(part, buffer, mode);
                i++; // Skip '['
                var attrEnd = text.IndexOf(']', i);
                if (attrEnd < 0) break; // Malformed
                
                var attrText = text.Substring(i, attrEnd - i);
                var attrSelector = ParseAttributeSelector(attrText);
                if (attrSelector != null)
                    part.AttributeSelectors.Add(attrSelector);
                
                i = attrEnd + 1;
                mode = 'T';
            }
            else if (c == ':')
            {
                // Pseudo-class or pseudo-element
                FlushBuffer(part, buffer, mode);
                i++; // Skip ':'
                
                // Check for second colon (pseudo-element)
                bool isPseudoElement = i < text.Length && text[i] == ':';
                if (isPseudoElement) i++;
                
                // Find end of pseudo-class (next :, [, ., #, space, or end)
                int pseudoEnd = i;
                while (pseudoEnd < text.Length)
                {
                    char pc = text[pseudoEnd];
                    if (pc == '(')
                    {
                        // Find matching closing paren
                        int parenCount = 1;
                        pseudoEnd++;
                        while (pseudoEnd < text.Length && parenCount > 0)
                        {
                            if (text[pseudoEnd] == '(') parenCount++;
                            else if (text[pseudoEnd] == ')') parenCount--;
                            pseudoEnd++;
                        }
                        break;
                    }
                    else if (pc == ':' || pc == '[' || pc == '.' || pc == '#' || char.IsWhiteSpace(pc))
                    {
                        break;
                    }
                    pseudoEnd++;
                }
                
                var pseudoText = text.Substring(i, pseudoEnd - i);
                var pseudoClass = ParsePseudoClass(pseudoText);
                if (pseudoClass != null)
                    part.PseudoClasses.Add(pseudoClass);
                
                i = pseudoEnd;
                mode = 'T';
            }
            else
            {
                buffer.Append(c);
                i++;
            }
        }
        
        FlushBuffer(part, buffer, mode);
        
        return part;
    }
    
    private CssAttributeSelector? ParseAttributeSelector(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
            
        text = text.Trim();
        var selector = new CssAttributeSelector();
        
        // Find operator (=, ~=, |=, ^=, $=, *=)
        int opIndex = -1;
        CssAttributeMatchType matchType = CssAttributeMatchType.HasAttribute;
        
        if (text.Contains("~="))
        {
            opIndex = text.IndexOf("~=");
            matchType = CssAttributeMatchType.WordInList;
        }
        else if (text.Contains("|="))
        {
            opIndex = text.IndexOf("|=");
            matchType = CssAttributeMatchType.HyphenPrefix;
        }
        else if (text.Contains("^="))
        {
            opIndex = text.IndexOf("^=");
            matchType = CssAttributeMatchType.StartsWith;
        }
        else if (text.Contains("$="))
        {
            opIndex = text.IndexOf("$=");
            matchType = CssAttributeMatchType.EndsWith;
        }
        else if (text.Contains("*="))
        {
            opIndex = text.IndexOf("*=");
            matchType = CssAttributeMatchType.Contains;
        }
        else if (text.Contains("="))
        {
            opIndex = text.IndexOf("=");
            matchType = CssAttributeMatchType.Exact;
        }
        
        if (opIndex >= 0)
        {
            selector.AttributeName = text.Substring(0, opIndex).Trim();
            int valueStart = opIndex + (matchType == CssAttributeMatchType.WordInList || matchType == CssAttributeMatchType.HyphenPrefix ? 2 : 1);
            var value = text.Substring(valueStart).Trim();
            // Remove quotes if present
            if ((value.StartsWith('"') && value.EndsWith('"')) || (value.StartsWith('\'') && value.EndsWith('\'')))
            {
                value = value.Substring(1, value.Length - 2);
            }
            selector.Value = value;
        }
        else
        {
            // Just [attr]
            selector.AttributeName = text.Trim();
        }
        
        selector.MatchType = matchType;
        return selector;
    }
    
    private CssPseudoClass? ParsePseudoClass(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
            
        text = text.Trim();
        var pseudo = new CssPseudoClass();
        
        // Check for argument (e.g., :nth-child(2n+1))
        int parenIndex = text.IndexOf('(');
        if (parenIndex >= 0)
        {
            pseudo.Name = text.Substring(0, parenIndex).Trim();
            int parenEnd = text.LastIndexOf(')');
            if (parenEnd > parenIndex)
            {
                pseudo.Argument = text.Substring(parenIndex + 1, parenEnd - parenIndex - 1).Trim();
            }
        }
        else
        {
            pseudo.Name = text.Trim();
        }
        
        return pseudo;
    }
    
    private void FlushBuffer(CssSelectorPart part, StringBuilder buffer, char mode)
    {
        if (buffer.Length == 0) return;
        
        var value = buffer.ToString();
        buffer.Clear();
        
        switch (mode)
        {
            case 'T':
                part.TagName = value.ToLowerInvariant();
                break;
            case 'C':
                part.ClassNames.Add(value);
                break;
            case 'I':
                part.Id = value;
                break;
        }
    }
    
    private void FinalizeDeclaration()
    {
        if (_currentDeclaration == null || _currentRule == null) return;
        
        var value = _buffer.ToString().Trim();
        
        // Check for !important
        if (value.EndsWith("!important", StringComparison.OrdinalIgnoreCase))
        {
            _currentDeclaration.IsImportant = true;
            value = value[..^10].Trim();
        }
        
        _currentDeclaration.Value = value;
        
        if (!string.IsNullOrEmpty(_currentDeclaration.Property))
        {
            _currentRule.Declarations.Add(_currentDeclaration);
        }
        
        _currentDeclaration = null;
        _buffer.Clear();
    }
    
    private void FinalizeCurrentRule()
    {
        if (_currentRule == null || _stylesheet == null) return;
        
        if (_currentRule.HasSelectors && _currentRule.HasDeclarations)
        {
            _stylesheet.Rules.Add(_currentRule);
        }
        
        _currentRule = null;
    }
}
