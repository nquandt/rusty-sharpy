using Engine.Framework.Math;
using Femur.Html.Parser;
using Femur.Markup.Abstractions.Nodes;
using Engine.Framework.Html.Css;

namespace Engine.Framework.Html;

/// <summary>
/// Computes layout (position and size) for HTML elements.
/// Implements a simplified block/inline layout model.
/// </summary>
public class LayoutEngine
{
    private readonly float _viewportWidth;
    private readonly float _viewportHeight;
    private readonly StyleResolver? _styleResolver;
    private readonly IWindow? _window; // For text measurement
    
    public LayoutEngine(float viewportWidth, float viewportHeight, StyleResolver? styleResolver = null, IWindow? window = null)
    {
        _viewportWidth = viewportWidth;
        _viewportHeight = viewportHeight;
        _styleResolver = styleResolver;
        _window = window;
    }
    
    /// <summary>
    /// Computes layout for an HTML document.
    /// </summary>
    public LayoutBox ComputeLayout(DocumentNode document)
    {
        var rootBox = new LayoutBox
        {
            X = 0,
            Y = 0,
            Width = _viewportWidth,
            Height = _viewportHeight,
            TagName = "root",
            Style = new ComputedStyle { Display = DisplayType.Block }
        };
        
        // Find the body element or first element
        var body = FindBody(document) ?? FindFirstElement(document);
        
        if (body != null)
        {
            float currentY = 0;
            // Pass rootBox.Style as parentStyle so body can inherit from root
            LayoutElement(body, rootBox, ref currentY, rootBox.Style, null);
        }
        
        return rootBox;
    }
    
    private ElementNode? FindBody(DocumentNode document)
    {
        if (!document.HasChildren) return null;
        
        foreach (var child in document.Children)
        {
            if (child is ElementNode element)
            {
                var found = FindBodyInElement(element);
                if (found != null) return found;
            }
        }
        
        return null;
    }
    
    private ElementNode? FindBodyInElement(ElementNode element)
    {
        if (element.TagName.Equals("body", StringComparison.OrdinalIgnoreCase))
            return element;
            
        if (!element.HasChildren) return null;
        
        foreach (var child in element.Children)
        {
            if (child is ElementNode childElement)
            {
                var found = FindBodyInElement(childElement);
                if (found != null) return found;
            }
        }
        
        return null;
    }
    
    private ElementNode? FindFirstElement(DocumentNode document)
    {
        if (!document.HasChildren) return null;
        
        foreach (var child in document.Children)
        {
            if (child is ElementNode element)
                return element;
        }
        
        return null;
    }
    
    private void LayoutElement(object node, LayoutBox parent, ref float currentY, ComputedStyle? parentStyle, List<ElementNode>? ancestors)
    {
        if (node is TextNode textNode)
        {
            LayoutTextNode(textNode, parent, ref currentY, parentStyle);
            return;
        }
        
        if (node is not ElementNode element)
            return;
        
        // Get parent element using new GetParent() API
        ElementNode? parentElement = element.GetParent() as ElementNode;
        
        // Build ancestors list using GetParent() chain
        List<ElementNode>? ancestorsList = null;
        if (parentElement != null)
        {
            ancestorsList = new List<ElementNode>();
            var current = parentElement;
            int maxDepth = 1000; // Safety limit to prevent infinite loops
            int depth = 0;
            while (current != null && depth < maxDepth)
            {
                ancestorsList.Insert(0, current); // Insert at beginning to maintain order
                current = current.GetParent() as ElementNode;
                depth++;
            }
        }
        
        // Use StyleResolver if available, otherwise fall back to defaults
        ComputedStyle style;
        if (_styleResolver != null)
        {
            style = _styleResolver.ResolveStyle(element, parentStyle, ancestorsList, parentElement, null);
        }
        else
        {
            style = DefaultStyles.GetDefaultStyle(element.TagName, parentStyle);
            ApplyInlineStyles(element, style);
        }
        
        // Skip elements with display: none
        if (style.Display == DisplayType.None)
            return;
        
        var box = new LayoutBox
        {
            TagName = element.TagName,
            Style = style
        };
        
        // Copy relevant attributes
        if (element.HasAttributes)
        {
            foreach (var attr in element.Attributes)
            {
                box.Attributes[attr.Key] = attr.Value;
            }
        }
        
        parent.Children.Add(box);
        
        // Build new ancestors list for children (using GetParent() chain)
        var childAncestors = ancestorsList != null ? new List<ElementNode>(ancestorsList) { element } : new List<ElementNode> { element };
        
        if (style.Display == DisplayType.Block || style.Display == DisplayType.InlineBlock)
        {
            LayoutBlockElement(element, box, parent, ref currentY, childAncestors);
        }
        else
        {
            LayoutInlineElement(element, box, parent, ref currentY, childAncestors);
        }
    }
    
    private void LayoutBlockElement(ElementNode element, LayoutBox box, LayoutBox parent, ref float currentY, List<ElementNode> ancestors)
    {
        var style = box.Style;
        
        // Margin collapsing: adjacent block elements' margins collapse (larger wins)
        // Since box is already added to parent.Children, find the previous sibling
        float effectiveMarginTop = style.MarginTop;
        int thisIndex = parent.Children.IndexOf(box);
        if (thisIndex > 0)
        {
            // Find the previous block sibling (not absolutely positioned)
            LayoutBox? prevSibling = null;
            for (int i = thisIndex - 1; i >= 0; i--)
            {
                var sibling = parent.Children[i];
                if (sibling.Style.Display == DisplayType.Block && 
                    sibling.Style.Position != PositionType.Absolute && 
                    sibling.Style.Position != PositionType.Fixed)
                {
                    prevSibling = sibling;
                    break;
                }
            }
            
            if (prevSibling != null)
            {
                // Collapse margins: use the larger of the previous sibling's bottom margin and this element's top margin
                float collapsedMargin = System.Math.Max(prevSibling.Style.MarginBottom, style.MarginTop);
                // Adjust currentY: remove the previous sibling's bottom margin (it was already added when we advanced past it)
                // and use the collapsed margin instead
                currentY -= prevSibling.Style.MarginBottom;
                effectiveMarginTop = collapsedMargin;
            }
        }
        
        // Position
        box.X = parent.ContentX;
        box.Y = parent.ContentY + currentY + effectiveMarginTop;
        
        // Width: fill parent content area minus margins
        float availableWidth = parent.Width;
        
        // Calculate initial width (content width, excluding padding/border)
        float computedWidth = style.Width ?? (availableWidth - style.MarginLeft - style.MarginRight);
        
        // Apply min/max constraints (these apply to content width)
        if (style.MinWidth.HasValue && computedWidth < style.MinWidth.Value)
            computedWidth = style.MinWidth.Value;
        if (style.MaxWidth.HasValue && computedWidth > style.MaxWidth.Value)
            computedWidth = style.MaxWidth.Value;
        
        // CRITICAL: Ensure the TOTAL box width (content + padding + border) doesn't exceed available space
        float totalBoxWidth = computedWidth + style.PaddingLeft + style.PaddingRight + 
                              style.BorderLeftWidth + style.BorderRightWidth;
        float maxAvailableTotalWidth = availableWidth - style.MarginLeft - style.MarginRight;
        
        if (totalBoxWidth > maxAvailableTotalWidth)
        {
            // Reduce content width so total box fits within available space
            float excessWidth = totalBoxWidth - maxAvailableTotalWidth;
            computedWidth = System.Math.Max(0, computedWidth - excessWidth);
        }
        
        box.Width = computedWidth;
        
        // Special case for hr
        if (element.TagName.Equals("hr", StringComparison.OrdinalIgnoreCase))
        {
            box.Height = style.Height ?? 1;
            // Use effectiveMarginTop for consistency with margin collapsing
            currentY += effectiveMarginTop + box.Height + style.MarginBottom;
            return;
        }
        
        // Special case for br
        if (element.TagName.Equals("br", StringComparison.OrdinalIgnoreCase))
        {
            box.Height = style.FontSize;
            currentY += box.Height;
            return;
        }
        
        // Layout children with proper inline flow
        float childY = 0;
        
        if (element.HasChildren)
        {
            // Collect inline runs and block elements
            var children = element.Children.ToList();
            int i = 0;
            
            while (i < children.Count)
            {
                var child = children[i];
                
                if (child is ElementNode childElement)
                {
                    var childStyle = _styleResolver != null 
                        ? _styleResolver.ResolveStyle(childElement, box.Style, null, element, null)
                        : DefaultStyles.GetDefaultStyle(childElement.TagName, box.Style);
                    
                    if (childStyle.Display == DisplayType.Block)
                    {
                        // Block element: layout on its own
                        // Margin collapsing is handled inside LayoutBlockElement
                        var childAncestorsForBlock = ancestors != null ? new List<ElementNode>(ancestors) { element } : new List<ElementNode> { element };
                        LayoutElement(childElement, box, ref childY, box.Style, childAncestorsForBlock);
                        i++;
                        continue;
                    }
                }
                
                // Inline content: collect consecutive inline items
                var inlineRun = new List<object>();
                while (i < children.Count)
                {
                    var item = children[i];
                    if (item is ElementNode elem)
                    {
                        var elemStyle = _styleResolver != null
                            ? _styleResolver.ResolveStyle(elem, box.Style, null, element, null)
                            : DefaultStyles.GetDefaultStyle(elem.TagName, box.Style);
                        
                        if (elemStyle.Display == DisplayType.Block)
                        {
                            break;
                        }
                        else if (elemStyle.Display == DisplayType.InlineBlock)
                        {
                            // Inline-block: process it separately, then break
                            var childAncestorsForInlineBlock = ancestors != null ? new List<ElementNode>(ancestors) { element } : new List<ElementNode> { element };
                            LayoutElement(elem, box, ref childY, box.Style, childAncestorsForInlineBlock);
                            i++; // Increment to move past this element
                            break;
                        }
                    }
                    inlineRun.Add(item);
                    i++;
                }
                
                // Layout the inline run
                if (inlineRun.Count > 0)
                {
                    var childAncestorsForInline = ancestors != null ? new List<ElementNode>(ancestors) { element } : new List<ElementNode> { element };
                    LayoutInlineRun(inlineRun, box, ref childY, box.Style, childAncestorsForInline);
                }
            }
        }
        
        // Height: use explicit height, or calculate from children
        // CSS spec: block element height is the distance from top border edge to bottom border edge
        // This includes padding and border, but NOT margin
        float computedHeight;
        if (style.Height.HasValue)
        {
            computedHeight = style.Height.Value;
        }
        else if (box.Children.Count > 0)
        {
            // Calculate height from children: find the bottommost child
            // IMPORTANT: Block element height is content + padding + border, NOT including margins
            // CSS spec: height = distance from top border edge to bottom border edge
            // Children's bottom margins are NOT included in parent height (they collapse with next element)
            float maxBottom = 0;
            foreach (var child in box.Children)
            {
                // Child's Y position is: parent.ContentY + (position in parent) + child's effective margin-top
                // We need to find the bottom of the child's border box relative to parent's content area
                // Border box = margin-top + border-top + padding-top + height + padding-bottom + border-bottom
                // But NOT margin-bottom (that's outside the border box and will collapse)
                
                // child.Y already includes the child's effective margin-top (after collapsing)
                // So relative to parent's content area: child.Y - box.ContentY gives us margin-top + (position offset)
                // We need to add: border-top + padding-top + height + padding-bottom + border-bottom
                float childTopRelativeToContent = child.Y - box.ContentY;
                
                // For text nodes, we need to find the actual bottom of the text content
                // The text node's Y is at the top of the line, and Height is the line height
                // The text baseline is positioned within the line, and the text extends down from there
                // For CSS box model, the content height should be the distance from content top to text bottom
                float childContentHeight = child.Height;
                if (child.IsTextNode)
                {
                    // The line height includes space above and below the text for proper line spacing
                    // For calculating parent content height, we should use the actual text content extent
                    // The text content is approximately fontSize tall, positioned within the line
                    // The simplest and most correct approach: use the line height as-is, but this includes extra spacing
                    // 
                    // The real issue: line height includes spacing that shouldn't count toward content height
                    // For padding-bottom to work correctly, we need the bottom of the actual text, not the line
                    // 
                    // Solution: The text baseline is typically at about 80% down from the line top
                    // The text extends from baseline down by approximately fontSize
                    // So: text bottom ≈ lineTop + (lineHeight * 0.8) + fontSize
                    // But this exceeds lineHeight, which suggests the text extends beyond the line
                    // 
                    // Actually, the line height already includes the text content. The issue is that
                    // we're using the full line height when we should use just the text content height
                    // 
                    // Correct approach: The text content height is approximately fontSize
                    // But we need to account for where it's positioned in the line
                    // Since Y is the line top and text baseline is at Y + ascent, text bottom is at Y + ascent + fontSize
                    // For parent height calculation: use the line height but subtract the extra spacing
                    // 
                    // The text node's Y is at the line top, and Height is the full line height
                    // The line height includes extra spacing above and below the text for proper line spacing
                    // For CSS box model, the content height should be the distance from content top to text bottom
                    // 
                    // The issue: using the full line height includes spacing that shouldn't count toward content height
                    // This causes padding-bottom to be measured from the line bottom, not the text bottom
                    // 
                    // Solution: Use the font size as the text content height
                    // The actual text content is approximately fontSize tall, positioned within the line
                    // This ensures padding-bottom is measured from the actual text content, not the line spacing
                    childContentHeight = child.Style.FontSize;
                }
                
                float childBorderBoxBottom = childTopRelativeToContent + 
                                             child.Style.BorderTopWidth + 
                                             child.Style.PaddingTop + 
                                             childContentHeight + 
                                             child.Style.PaddingBottom + 
                                             child.Style.BorderBottomWidth;
                // Do NOT include child.Style.MarginBottom - margins are outside the border box
                maxBottom = System.Math.Max(maxBottom, childBorderBoxBottom);
            }
            computedHeight = maxBottom;
        }
        else
        {
            computedHeight = 0;
        }
        
        // Apply min/max constraints
        if (style.MinHeight.HasValue && computedHeight < style.MinHeight.Value)
            computedHeight = style.MinHeight.Value;
        if (style.MaxHeight.HasValue && computedHeight > style.MaxHeight.Value)
            computedHeight = style.MaxHeight.Value;
        
        box.Height = computedHeight;
        
        // Handle positioning
        if (style.Position == PositionType.Relative)
        {
            if (style.Top.HasValue)
                box.Y += style.Top.Value;
            if (style.Left.HasValue)
                box.X += style.Left.Value;
            if (style.Right.HasValue)
                box.X -= style.Right.Value;
            if (style.Bottom.HasValue)
                box.Y -= style.Bottom.Value;
        }
        else if (style.Position == PositionType.Absolute)
        {
            // Position relative to nearest positioned ancestor (or root)
            var positionedParent = FindPositionedAncestor(parent);
            if (positionedParent != null)
            {
                box.X = positionedParent.ContentX;
                box.Y = positionedParent.ContentY;
            }
            else
            {
                box.X = 0;
                box.Y = 0;
            }
            
            if (style.Left.HasValue)
                box.X += style.Left.Value;
            if (style.Top.HasValue)
                box.Y += style.Top.Value;
            if (style.Right.HasValue)
                box.X = (positionedParent?.Width ?? _viewportWidth) - box.Width - style.Right.Value;
            if (style.Bottom.HasValue)
                box.Y = (positionedParent?.Height ?? _viewportHeight) - box.Height - style.Bottom.Value;
        }
        
        // Add to parent's current Y (unless absolutely positioned)
        // Note: effectiveMarginTop was already calculated and applied in positioning above
        // We need to advance currentY past this element
        // CSS spec: advance by the element's border box height + bottom margin
        // The border box height is: padding-top + content-height + padding-bottom + border-top + border-bottom
        // But box.Height already represents content height, and we need to add padding and border
        if (style.Position != PositionType.Absolute && style.Position != PositionType.Fixed)
        {
            // Advance by: effectiveMarginTop (already used for positioning) + border-top + padding-top + height + padding-bottom + border-bottom + margin-bottom
            // This positions currentY at the bottom margin edge of this element
            // The next element's margin-top will collapse with this margin-bottom
            float borderBoxHeight = style.PaddingTop + box.Height + style.PaddingBottom + 
                                    style.BorderTopWidth + style.BorderBottomWidth;
            currentY += effectiveMarginTop + borderBoxHeight + style.MarginBottom;
        }
    }
    
    /// <summary>
    /// Layout a run of inline content (text nodes and inline elements) with proper horizontal flow.
    /// </summary>
    private void LayoutInlineRun(List<object> inlineItems, LayoutBox parent, ref float currentY, ComputedStyle parentStyle, List<ElementNode>? ancestors)
    {
        // Available width for text wrapping = parent content width
        float availableWidth = parent.Width;
        float currentX = 0;
        // Line height: distance between baselines (CSS spec)
        // Default is typically 1.2 * font-size, but can be overridden
        float lineHeight = parentStyle.LineHeight ?? (parentStyle.FontSize * 1.2f);
        float lineStartY = currentY;
        float currentLineTopY = currentY; // Track top Y position for current line (baseline - max ascent)
        float currentLineAscent = 0; // Track maximum ascent (above baseline) for current line
        float currentLineDescent = 0; // Track maximum descent (below baseline) for current line
        
        foreach (var item in inlineItems)
        {
            if (item is TextNode textNode)
            {
                var text = NormalizeWhitespace(textNode.Content);
                if (string.IsNullOrEmpty(text)) continue;
                
                // Split into words for wrapping
                var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var word in words)
                {
                    var wordWithSpace = currentX > 0 ? " " + word : word;
                    var wordSize = EstimateTextSize(wordWithSpace, parentStyle.FontSize, parentStyle.FontFamily, parentStyle.Bold);
                    
                    // Check if word fits on current line
                    if (currentX + wordSize.X > availableWidth && currentX > 0)
                    {
                        // Wrap to next line: advance by line height from the top of current line
                        currentLineTopY += lineHeight;
                        currentY = currentLineTopY;
                        currentX = 0;
                        currentLineAscent = 0;
                        currentLineDescent = 0;
                        wordWithSpace = word; // No leading space on new line
                        wordSize = EstimateTextSize(word, parentStyle.FontSize, parentStyle.FontFamily, parentStyle.Bold);
                    }
                    
                    // Text positioning: Use currentLineTopY directly without ascent offset adjustment
                    // This ensures correct spacing calculations for parent elements
                    // The debug boxes might be slightly misaligned, but spacing will be correct
                    
                    float oldLineHeight = currentLineAscent + currentLineDescent;
                    // Estimate ascent/descent for line height tracking
                    float estimatedMaxAscent = wordSize.Y * 0.8f;
                    float estimatedMaxDescent = wordSize.Y * 0.2f;
                    currentLineAscent = System.Math.Max(currentLineAscent, estimatedMaxAscent);
                    currentLineDescent = System.Math.Max(currentLineDescent, estimatedMaxDescent);
                    float newLineHeight = currentLineAscent + currentLineDescent;
                    
                    // If line height increased, adjust already-positioned words
                    if (newLineHeight > oldLineHeight && currentX > 0)
                    {
                        float adjustment = oldLineHeight - newLineHeight;
                        for (int j = parent.Children.Count - 1; j >= 0; j--)
                        {
                            var existingChild = parent.Children[j];
                            if (existingChild.IsTextNode && 
                                System.Math.Abs(existingChild.Y - (parent.ContentY + currentLineTopY)) < 1.0f)
                            {
                                existingChild.Y += adjustment;
                            }
                            else if (!existingChild.IsTextNode || 
                                     existingChild.Y < parent.ContentY + currentLineTopY - 1)
                            {
                                break;
                            }
                        }
                        currentLineTopY += adjustment;
                    }
                    
                    // Create text box for this word
                    // Position at currentLineTopY (no ascent offset to preserve correct spacing)
                    var wordBox = new LayoutBox
                    {
                        X = parent.ContentX + currentX,
                        Y = parent.ContentY + currentLineTopY, // Top of line
                        Width = wordSize.X,
                        Height = wordSize.Y, // Use actual measured text height
                        Text = wordWithSpace,
                        IsTextNode = true,
                        TagName = "#text",
                        Style = parentStyle.Clone()
                    };
                    
                    parent.Children.Add(wordBox);
                    currentX += wordSize.X;
                    // Update line height to accommodate tallest text on line
                    lineHeight = System.Math.Max(lineHeight, newLineHeight);
                }
            }
            else if (item is ElementNode inlineElement)
            {
                // Get the text content of the inline element
                var inlineText = GetTextContent(inlineElement);
                if (string.IsNullOrEmpty(inlineText)) continue;
                
                var inlineStyle = _styleResolver != null
                    ? _styleResolver.ResolveStyle(inlineElement, parentStyle, ancestors, null, null)
                    : DefaultStyles.GetDefaultStyle(inlineElement.TagName, parentStyle);
                
                // Use the inline element's line height if different
                float inlineLineHeight = inlineStyle.LineHeight ?? (inlineStyle.FontSize * 1.2f);
                lineHeight = System.Math.Max(lineHeight, inlineLineHeight);
                
                // Split into words for wrapping  
                var words = inlineText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var word in words)
                {
                    var wordWithSpace = currentX > 0 ? " " + word : word;
                    var wordSize = EstimateTextSize(wordWithSpace, inlineStyle.FontSize, inlineStyle.FontFamily, inlineStyle.Bold);
                    
                    // Check if word fits on current line
                    if (currentX + wordSize.X > availableWidth && currentX > 0)
                    {
                        // Wrap to next line: advance by line height
                        currentLineTopY += lineHeight;
                        currentY = currentLineTopY;
                        currentX = 0;
                        currentLineAscent = 0;
                        currentLineDescent = 0;
                        wordWithSpace = word;
                        wordSize = EstimateTextSize(word, inlineStyle.FontSize, inlineStyle.FontFamily, inlineStyle.Bold);
                    }
                    
                    // Calculate ascent/descent for inline element text
                    float inlineTextAscent = wordSize.Y * 0.8f;
                    float inlineTextDescent = wordSize.Y * 0.2f;
                    float oldLineHeight = currentLineAscent + currentLineDescent;
                    currentLineAscent = System.Math.Max(currentLineAscent, inlineTextAscent);
                    currentLineDescent = System.Math.Max(currentLineDescent, inlineTextDescent);
                    float newLineHeight = currentLineAscent + currentLineDescent;
                    
                    // If line height increased, adjust already-positioned words on this line
                    if (newLineHeight > oldLineHeight && currentX > 0)
                    {
                        float adjustment = oldLineHeight - newLineHeight;
                        for (int j = parent.Children.Count - 1; j >= 0; j--)
                        {
                            var existingChild = parent.Children[j];
                            if (existingChild.IsTextNode && 
                                System.Math.Abs(existingChild.Y - (parent.ContentY + currentLineTopY)) < 1.0f)
                            {
                                existingChild.Y += adjustment;
                            }
                            else if (!existingChild.IsTextNode || 
                                     existingChild.Y < parent.ContentY + currentLineTopY - 1)
                            {
                                break;
                            }
                        }
                        currentLineTopY += adjustment;
                    }
                    
                    // Create box for inline element's text
                    // Position at currentLineTopY (no ascent offset adjustment)
                    var inlineBox = new LayoutBox
                    {
                        X = parent.ContentX + currentX,
                        Y = parent.ContentY + currentLineTopY, // Top of line
                        Width = wordSize.X,
                        Height = wordSize.Y, // Use actual measured text height
                        Text = wordWithSpace,
                        IsTextNode = true,
                        TagName = inlineElement.TagName,
                        Style = inlineStyle.Clone()
                    };
                    
                    // Copy attributes (like href for links)
                    if (inlineElement.HasAttributes)
                    {
                        foreach (var attr in inlineElement.Attributes)
                        {
                            inlineBox.Attributes[attr.Key] = attr.Value;
                        }
                    }
                    
                    parent.Children.Add(inlineBox);
                    currentX += wordSize.X;
                    // Update line height to be the maximum of all text on this line
                    lineHeight = System.Math.Max(lineHeight, wordSize.Y);
                }
            }
        }
        
        // Advance Y past the last line
        // currentLineTopY is at the top of the last line
        // We need to advance by the line height to position for the next line
        if (currentX > 0 || lineStartY == currentLineTopY)
        {
            // Advance by line height from top of current line
            currentLineTopY += lineHeight;
            currentY = currentLineTopY;
        }
        else
        {
            // No content was laid out, keep current position
            currentY = currentLineTopY;
        }
    }
    
    /// <summary>
    /// Recursively get all text content from an element.
    /// </summary>
    private string GetTextContent(ElementNode element)
    {
        var sb = new System.Text.StringBuilder();
        
        if (element.HasChildren)
        {
            foreach (var child in element.Children)
            {
                if (child is TextNode textNode)
                {
                    sb.Append(textNode.Content);
                }
                else if (child is ElementNode childElement)
                {
                    sb.Append(GetTextContent(childElement));
                }
            }
        }
        
        return sb.ToString();
    }
    
    /// <summary>
    /// Measures text size using the window's font renderer if available,
    /// otherwise falls back to estimation.
    /// </summary>
    private Vector2 EstimateTextSize(string text, float fontSize, string fontName, bool bold = false)
    {
        if (string.IsNullOrEmpty(text))
            return new Vector2(0, fontSize * 1.2f);
        
        // Use real measurement if window is available
        if (_window != null)
        {
            try
            {
                return _window.MeasureText(text, fontSize);
            }
            catch
            {
                // Fall through to estimation if measurement fails
            }
        }
        
        // Fallback estimation (simpler than before since we prefer real measurement)
        return new Vector2(text.Length * fontSize * 0.55f, fontSize * 1.2f);
    }
    
    private void LayoutInlineElement(ElementNode element, LayoutBox box, LayoutBox parent, ref float currentY, List<ElementNode>? ancestors)
    {
        var style = box.Style;
        
        // For inline elements, position after last sibling
        box.X = parent.ContentX;
        box.Y = parent.ContentY + currentY;
        
        // Layout children
        float childY = 0;
        if (element.HasChildren)
        {
            foreach (var child in element.Children)
            {
                if (child is TextNode textNode)
                {
                    LayoutTextNode(textNode, box, ref childY, box.Style);
                }
                else if (child is ElementNode childElement)
                {
                    var childAncestorsForInline = ancestors != null ? new List<ElementNode>(ancestors) { element } : new List<ElementNode> { element };
                    LayoutElement(childElement, box, ref childY, box.Style, childAncestorsForInline);
                }
            }
        }
        
        // Compute width from children
        float maxWidth = 0;
        float totalHeight = 0;
        foreach (var child in box.Children)
        {
            maxWidth = System.Math.Max(maxWidth, child.Width);
            totalHeight += child.TotalHeight;
        }
        
        box.Width = maxWidth;
        box.Height = totalHeight > 0 ? totalHeight : style.FontSize;
    }
    
    private void LayoutTextNode(TextNode textNode, LayoutBox parent, ref float currentY, ComputedStyle? style)
    {
        var text = textNode.Content;
        if (string.IsNullOrWhiteSpace(text))
            return;
        
        // Normalize whitespace
        text = NormalizeWhitespace(text);
        if (string.IsNullOrEmpty(text))
            return;
        
        style ??= new ComputedStyle();
        
        // Estimate text size
        var fontSize = style.FontSize;
        var fontName = style.FontFamily;
        var textSize = EstimateTextSize(text, fontSize, fontName, style.Bold);
        
        // Handle word wrapping
        float availableWidth = parent.Width;
        
        if (textSize.X <= availableWidth)
        {
            // Single line
            var textBox = new LayoutBox
            {
                X = parent.ContentX,
                Y = parent.ContentY + currentY,
                Width = textSize.X,
                Height = textSize.Y,
                Text = text,
                IsTextNode = true,
                TagName = "#text",
                Style = style.Clone()
            };
            
            parent.Children.Add(textBox);
            currentY += textSize.Y;
        }
        else
        {
            // Word wrap
            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var currentLine = "";
            float lineY = currentY;
            
            foreach (var word in words)
            {
                var testLine = string.IsNullOrEmpty(currentLine) ? word : currentLine + " " + word;
                var testSize = EstimateTextSize(testLine, fontSize, fontName, style.Bold);
                
                if (testSize.X > availableWidth && !string.IsNullOrEmpty(currentLine))
                {
                    // Output current line
                    var lineSize = EstimateTextSize(currentLine, fontSize, fontName, style.Bold);
                    
                    var lineBox = new LayoutBox
                    {
                        X = parent.ContentX,
                        Y = parent.ContentY + lineY,
                        Width = lineSize.X,
                        Height = lineSize.Y,
                        Text = currentLine,
                        IsTextNode = true,
                        TagName = "#text",
                        Style = style.Clone()
                    };
                    
                    parent.Children.Add(lineBox);
                    lineY += lineSize.Y;
                    currentLine = word;
                }
                else
                {
                    currentLine = testLine;
                }
            }
            
            // Output remaining line
            if (!string.IsNullOrEmpty(currentLine))
            {
                var lineSize = EstimateTextSize(currentLine, fontSize, fontName, style.Bold);
                
                var lineBox = new LayoutBox
                {
                    X = parent.ContentX,
                    Y = parent.ContentY + lineY,
                    Width = lineSize.X,
                    Height = lineSize.Y,
                    Text = currentLine,
                    IsTextNode = true,
                    TagName = "#text",
                    Style = style.Clone()
                };
                
                parent.Children.Add(lineBox);
                lineY += lineSize.Y;
            }
            
            currentY = lineY;
        }
    }
    
    private void ApplyInlineStyles(ElementNode element, ComputedStyle style)
    {
        if (!element.HasAttributes) return;
        
        // Check for style attribute
        if (element.Attributes.TryGetValue("style", out var inlineStyle))
        {
            ParseInlineStyle(inlineStyle, style);
        }
        
        // Check for color attribute (deprecated but common)
        if (element.Attributes.TryGetValue("color", out var color))
        {
            var parsedColor = DefaultStyles.ParseColor(color);
            if (parsedColor.HasValue)
                style.Color = parsedColor.Value;
        }
        
        // Check for bgcolor attribute (deprecated but common)
        if (element.Attributes.TryGetValue("bgcolor", out var bgcolor))
        {
            var parsedColor = DefaultStyles.ParseColor(bgcolor);
            if (parsedColor.HasValue)
                style.BackgroundColor = parsedColor.Value;
        }
    }
    
    private void ParseInlineStyle(string styleStr, ComputedStyle style)
    {
        var declarations = styleStr.Split(';', StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var declaration in declarations)
        {
            var parts = declaration.Split(':', 2);
            if (parts.Length != 2) continue;
            
            var property = parts[0].Trim().ToLowerInvariant();
            var value = parts[1].Trim();
            
            switch (property)
            {
                case "color":
                    var textColor = DefaultStyles.ParseColor(value);
                    if (textColor.HasValue) style.Color = textColor.Value;
                    break;
                    
                case "background-color":
                case "background":
                    var bgColor = DefaultStyles.ParseColor(value);
                    if (bgColor.HasValue) style.BackgroundColor = bgColor.Value;
                    break;
                    
                case "font-size":
                    if (TryParsePx(value, out var fontSize))
                        style.FontSize = fontSize;
                    break;
                    
                case "font-weight":
                    style.Bold = value == "bold" || value == "700" || value == "800" || value == "900";
                    break;
                    
                case "font-style":
                    style.Italic = value == "italic" || value == "oblique";
                    break;
                    
                case "margin":
                    if (TryParsePx(value, out var margin))
                    {
                        style.MarginTop = style.MarginRight = style.MarginBottom = style.MarginLeft = margin;
                    }
                    break;
                    
                case "margin-top":
                    if (TryParsePx(value, out var mt)) style.MarginTop = mt;
                    break;
                case "margin-right":
                    if (TryParsePx(value, out var mr)) style.MarginRight = mr;
                    break;
                case "margin-bottom":
                    if (TryParsePx(value, out var mb)) style.MarginBottom = mb;
                    break;
                case "margin-left":
                    if (TryParsePx(value, out var ml)) style.MarginLeft = ml;
                    break;
                    
                case "padding":
                    if (TryParsePx(value, out var padding))
                    {
                        style.PaddingTop = style.PaddingRight = style.PaddingBottom = style.PaddingLeft = padding;
                    }
                    break;
                    
                case "padding-top":
                    if (TryParsePx(value, out var pt)) style.PaddingTop = pt;
                    break;
                case "padding-right":
                    if (TryParsePx(value, out var pr)) style.PaddingRight = pr;
                    break;
                case "padding-bottom":
                    if (TryParsePx(value, out var pb)) style.PaddingBottom = pb;
                    break;
                case "padding-left":
                    if (TryParsePx(value, out var pl)) style.PaddingLeft = pl;
                    break;
                    
                case "width":
                    if (TryParsePx(value, out var width)) style.Width = width;
                    break;
                    
                case "height":
                    if (TryParsePx(value, out var height)) style.Height = height;
                    break;
                    
                case "display":
                    style.Display = value switch
                    {
                        "none" => DisplayType.None,
                        "block" => DisplayType.Block,
                        "inline" => DisplayType.Inline,
                        "inline-block" => DisplayType.InlineBlock,
                        _ => style.Display
                    };
                    break;
            }
        }
    }
    
    private bool TryParsePx(string value, out float result)
    {
        result = 0;
        value = value.Trim().ToLowerInvariant();
        
        if (value.EndsWith("px"))
            value = value.Substring(0, value.Length - 2);
        else if (value.EndsWith("em"))
        {
            if (float.TryParse(value.Substring(0, value.Length - 2), out var emValue))
            {
                result = emValue * 16; // Base font size
                return true;
            }
            return false;
        }
        
        return float.TryParse(value, out result);
    }
    
    private static string NormalizeWhitespace(string text)
    {
        // Collapse multiple whitespace to single space
        var result = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");
        return result.Trim();
    }
    
    private LayoutBox? FindPositionedAncestor(LayoutBox box)
    {
        // Traverse up to find nearest positioned ancestor
        // For now, return null (position relative to root)
        // TODO: Implement proper ancestor traversal
        return null;
    }
}
