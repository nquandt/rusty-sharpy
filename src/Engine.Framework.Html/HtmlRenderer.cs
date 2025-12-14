using Engine.Framework;
using Engine.Framework.Math;

namespace Engine.Framework.Html;

/// <summary>
/// Renders the computed layout to the screen using Engine.Framework.Renderer.
/// </summary>
public class HtmlRenderer
{
    private readonly Renderer _renderer;
    private int _listItemCounter;
    
    // Debug flags to enable/disable rendering features for testing
    public bool ShowTextBoxBorders { get; set; } = false;
    public bool EnableBackgrounds { get; set; } = true;
    public bool EnableBorders { get; set; } = true;
    public bool EnableText { get; set; } = true;
    public bool EnableShadows { get; set; } = true;
    public bool EnableGradients { get; set; } = true;
    
    public HtmlRenderer(Renderer renderer)
    {
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    }
    
    /// <summary>
    /// Renders a layout tree to the screen.
    /// </summary>
    /// <param name="root">The root layout box</param>
    /// <param name="scrollX">Horizontal scroll offset (positive = content moves left)</param>
    /// <param name="scrollY">Vertical scroll offset (positive = content moves up)</param>
    public void Render(LayoutBox root, float scrollX = 0, float scrollY = 0)
    {
        _listItemCounter = 0;
        RenderBox(root, -scrollX, -scrollY);
    }
    
    private void RenderBox(LayoutBox box, float offsetX, float offsetY)
    {
        float x = box.X + offsetX;
        float y = box.Y + offsetY;
        
        // Skip rendering if visibility is hidden
        if (box.Style.Visibility == VisibilityType.Hidden)
            return;
        
        // Skip rendering root box itself (only render its children)
        if (box.TagName == "root")
        {
            RenderChildren(box, offsetX, offsetY);
            return;
        }
        
        // Draw background image (gradient) if set
        if (EnableGradients && box.Style.BackgroundImage != null)
        {
            DrawBackgroundImage(box, offsetX, offsetY);
        }
        
        // Draw background color if set (gradients may have transparent areas)
        // Note: Background is drawn first, then borders on top
        if (EnableBackgrounds && box.Style.BackgroundColor.HasValue)
        {
            var bgColor = ApplyOpacity(box.Style.BackgroundColor.Value, box.Style.Opacity);
            
            // Draw background rectangle - exclude border area so borders are visible
            // Background should be inside the border area
            float bgX = box.BackgroundX + offsetX + box.Style.BorderLeftWidth;
            float bgY = box.BackgroundY + offsetY + box.Style.BorderTopWidth;
            float bgWidth = box.BackgroundWidth - box.Style.BorderLeftWidth - box.Style.BorderRightWidth;
            float bgHeight = box.BackgroundHeight - box.Style.BorderTopWidth - box.Style.BorderBottomWidth;
            
            // Only draw if there's actual area (width/height > 0)
            if (bgWidth > 0 && bgHeight > 0)
            {
                _renderer.DrawRectangle(bgX, bgY, bgWidth, bgHeight, bgColor);
            }
        }
        
        // Draw box shadow (before borders)
        if (EnableShadows && box.Style.BoxShadow != null)
        {
            DrawBoxShadow(box, offsetX, offsetY);
        }
        
        // Draw borders (on top of background)
        if (EnableBorders)
        {
            DrawBorders(box, offsetX, offsetY);
        }
        
        // Handle specific elements
        string tagName = box.TagName;
        if (EqualsIgnoreCase(tagName, "#text"))
        {
            RenderText(box, offsetX, offsetY);
        }
        else if (EqualsIgnoreCase(tagName, "hr"))
        {
            RenderHorizontalRule(box, offsetX, offsetY);
        }
        else if (EqualsIgnoreCase(tagName, "li"))
        {
            RenderListItem(box, offsetX, offsetY);
        }
        else if (EqualsIgnoreCase(tagName, "ul"))
        {
            _listItemCounter = 0;
            RenderChildren(box, offsetX, offsetY);
        }
        else if (EqualsIgnoreCase(tagName, "ol"))
        {
            _listItemCounter = 0;
            RenderChildren(box, offsetX, offsetY);
        }
        else
        {
            // Render children first
            RenderChildren(box, offsetX, offsetY);
            
            // For block elements with text-decoration, draw decoration once spanning all text on first line
            if (box.Style.TextDecoration != TextDecorationType.None && box.Children.Count > 0)
            {
                DrawBlockTextDecoration(box, offsetX, offsetY);
            }
        }
    }
    
    private void RenderText(LayoutBox box, float offsetX, float offsetY)
    {
        if (!EnableText)
            return;
            
        if (string.IsNullOrEmpty(box.Text))
            return;
            
        var style = box.Style;
        float x = box.X + offsetX;
        float y = box.Y + offsetY;
        
        // Apply text transform
        string text = ApplyTextTransform(box.Text, style.TextTransform);
        
        // Apply text alignment (for block-level text containers)
        if (style.TextAlign != TextAlignType.Left)
        {
            x = ApplyTextAlign(x, box.Width, style.TextAlign);
        }
        
        try
        {
            // Apply opacity if needed
            var textColor = ApplyOpacity(style.Color, style.Opacity);
            
            // TODO: Font family selection is not yet fully supported - the renderer uses system defaults
            // Bold font support is now available - pass the bold flag from the style
            
            // Draw text at the correct position
            // IMPORTANT: The Rust renderer adds v_metrics.ascent to y to get the baseline
            // So if box.Y is the top of the text area, we pass it directly
            // The renderer will add ascent internally: start_y = y + v_metrics.ascent
            // This means box.Y should represent the top of the text bounding box (baseline - ascent)
            _renderer.DrawText(
                x,
                y, // Top of text area - renderer adds ascent to get baseline
                style.FontSize,
                text,
                textColor,
                style.Bold
            );
        }
        catch (Exception ex)
        {
            // If font rendering fails, draw a placeholder rectangle
            Console.WriteLine($"Text render error: {ex.Message}");
            var placeholderColor = ApplyOpacity(Color.FromRgb(230, 230, 230), style.Opacity);
            _renderer.DrawRectangle(x, y, box.Width, box.Height, placeholderColor);
        }
    }
    
    private string ApplyTextTransform(string text, TextTransformType transform)
    {
        return transform switch
        {
            TextTransformType.Uppercase => text.ToUpperInvariant(),
            TextTransformType.Lowercase => text.ToLowerInvariant(),
            TextTransformType.Capitalize => CapitalizeWords(text),
            _ => text
        };
    }
    
    private string CapitalizeWords(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;
            
        var words = text.Split(' ');
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i].Length > 0)
            {
                words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1).ToLowerInvariant();
            }
        }
        return string.Join(" ", words);
    }
    
    private float ApplyTextAlign(float x, float width, TextAlignType align)
    {
        return align switch
        {
            TextAlignType.Center => x + width / 2,
            TextAlignType.Right => x + width,
            _ => x
        };
    }
    
    /// <summary>
    /// Draws text decoration for a block element, spanning all text children on the first line.
    /// </summary>
    private void DrawBlockTextDecoration(LayoutBox box, float offsetX, float offsetY)
    {
        if (box.Style.TextDecoration == TextDecorationType.None || box.Children.Count == 0)
            return;
        
        var style = box.Style;
        var decorationColor = style.TextDecorationColor ?? style.Color;
        var color = ApplyOpacity(decorationColor, style.Opacity);
        
        // Find all text children on the first line
        float firstLineY = box.Children[0].Y;
        float firstChildX = float.MaxValue;
        float lastChildX = float.MinValue;
        
        foreach (var child in box.Children)
        {
            // Only consider text nodes on the first line (same Y position)
            if (child.IsTextNode && System.Math.Abs(child.Y - firstLineY) < 1f)
            {
                firstChildX = System.Math.Min(firstChildX, child.X);
                lastChildX = System.Math.Max(lastChildX, child.X + child.Width);
            }
            else if (System.Math.Abs(child.Y - firstLineY) >= 1f)
            {
                break;
            }
        }
        
        if (firstChildX == float.MaxValue || lastChildX == float.MinValue)
            return;
        
        float totalTextWidth = lastChildX - firstChildX;
        float decorationX = firstChildX + offsetX;
        float decorationY = box.Y + offsetY + style.FontSize; // Underline position
        
        if (totalTextWidth > box.Width * 1.1f)
        {
            totalTextWidth = box.Width;
            decorationX = box.ContentX + offsetX;
        }
        
        float lineY = 0;
        
        switch (style.TextDecoration)
        {
            case TextDecorationType.Underline:
                lineY = decorationY;
                _renderer.DrawLine(decorationX, lineY, decorationX + totalTextWidth, lineY, color, 1f);
                break;
                
            case TextDecorationType.Overline:
                lineY = box.Y + offsetY;
                _renderer.DrawLine(decorationX, lineY, decorationX + totalTextWidth, lineY, color, 1f);
                break;
                
            case TextDecorationType.LineThrough:
                lineY = box.Y + offsetY + style.FontSize * 0.5f;
                _renderer.DrawLine(decorationX, lineY, decorationX + totalTextWidth, lineY, color, 1f);
                break;
        }
    }
    
    private void RenderHorizontalRule(LayoutBox box, float offsetX, float offsetY)
    {
        var color = box.Style.BackgroundColor ?? Color.FromRgb(128, 128, 128);
        float x = box.X + offsetX + box.Style.MarginLeft;
        float y = box.Y + offsetY + box.Style.MarginTop;
        
        _renderer.DrawRectangle(x, y, box.Width, box.Height, color);
    }
    
    private void RenderListItem(LayoutBox box, float offsetX, float offsetY)
    {
        _listItemCounter++;
        
        var style = box.Style;
        float x = box.ContentX + offsetX;
        float y = box.ContentY + offsetY;
        
        // Get parent to determine list type
        bool isOrdered = box.Attributes.ContainsKey("_ordered");
        
        // Draw bullet or number
        float bulletX = x - 20; // Position bullet to the left
        float bulletY = y + style.FontSize * 0.5f;
        
        if (isOrdered)
        {
            // Draw number
            try
            {
                _renderer.DrawText(
                    bulletX,
                    y + style.FontSize,
                    style.FontSize,
                    $"{_listItemCounter}.",
                    style.Color
                );
            }
            catch
            {
                // Fallback: draw a small rectangle (circle approximation)
                _renderer.DrawRectangle(bulletX, bulletY - 3, 6, 6, style.Color);
            }
        }
        else
        {
            // Draw bullet point (approximate circle with small rectangle)
            // TODO: Use DrawCircle when Engine.Framework supports it
            _renderer.DrawRectangle(bulletX, bulletY - 3, 6, 6, style.Color);
        }
        
        // Render children
        RenderChildren(box, offsetX, offsetY);
    }
    
    private void RenderChildren(LayoutBox box, float offsetX, float offsetY)
    {
        foreach (var child in box.Children)
        {
            RenderBox(child, offsetX, offsetY);
        }
    }
    
    private void DrawBorders(LayoutBox box, float offsetX, float offsetY)
    {
        // Skip borders for text nodes
        if (box.IsTextNode)
            return;
        
        var style = box.Style;
        
        float borderAreaX = box.BackgroundX + offsetX;
        float borderAreaY = box.BackgroundY + offsetY;
        float borderAreaWidth = box.BackgroundWidth;
        float borderAreaHeight = box.BackgroundHeight;
        
        // Top border
        if (style.BorderTopWidth > 0 && style.BorderTopStyle != BorderStyle.None && style.BorderTopColor.HasValue)
        {
            DrawBorderSide(
                borderAreaX,
                borderAreaY,
                borderAreaX + borderAreaWidth,
                borderAreaY,
                style.BorderTopWidth,
                style.BorderTopStyle,
                style.BorderTopColor.Value,
                style.Opacity,
                true // horizontal
            );
        }
        
        // Right border
        if (style.BorderRightWidth > 0 && style.BorderRightStyle != BorderStyle.None && style.BorderRightColor.HasValue)
        {
            DrawBorderSide(
                borderAreaX + borderAreaWidth - style.BorderRightWidth,
                borderAreaY + style.BorderTopWidth,
                borderAreaX + borderAreaWidth - style.BorderRightWidth,
                borderAreaY + borderAreaHeight - style.BorderBottomWidth,
                style.BorderRightWidth,
                style.BorderRightStyle,
                style.BorderRightColor.Value,
                style.Opacity,
                false // vertical
            );
        }
        
        // Bottom border
        if (style.BorderBottomWidth > 0 && style.BorderBottomStyle != BorderStyle.None && style.BorderBottomColor.HasValue)
        {
            DrawBorderSide(
                borderAreaX,
                borderAreaY + borderAreaHeight - style.BorderBottomWidth,
                borderAreaX + borderAreaWidth,
                borderAreaY + borderAreaHeight - style.BorderBottomWidth,
                style.BorderBottomWidth,
                style.BorderBottomStyle,
                style.BorderBottomColor.Value,
                style.Opacity,
                true // horizontal
            );
        }
        
        // Left border
        if (style.BorderLeftWidth > 0 && style.BorderLeftStyle != BorderStyle.None && style.BorderLeftColor.HasValue)
        {
            float leftBorderY1 = borderAreaY + style.BorderTopWidth;
            float leftBorderY2 = borderAreaY + borderAreaHeight - style.BorderBottomWidth;
            // Ensure valid height for vertical border
            if (leftBorderY2 > leftBorderY1)
            {
                DrawBorderSide(
                    borderAreaX,
                    leftBorderY1,
                    borderAreaX,
                    leftBorderY2,
                    style.BorderLeftWidth,
                    style.BorderLeftStyle,
                    style.BorderLeftColor.Value,
                    style.Opacity,
                    false // vertical
                );
            }
        }
    }
    
    private void DrawBorderSide(float x1, float y1, float x2, float y2, float thickness, BorderStyle style, Color color, float opacity, bool isHorizontal)
    {
        // Skip if thickness is 0 or style is None
        if (thickness <= 0 || style == BorderStyle.None)
            return;
            
        var finalColor = ApplyOpacity(color, opacity);
        
        if (style == BorderStyle.Solid)
        {
            // Draw as filled rectangle
            if (isHorizontal)
            {
                // For horizontal borders, ensure we use the correct width
                float left = System.Math.Min(x1, x2);
                float right = System.Math.Max(x1, x2);
                float width = right - left;
                if (width > 0 && thickness > 0)
                {
                    _renderer.DrawRectangle(left, y1, width, thickness, finalColor);
                }
            }
            else
            {
                // For vertical borders, ensure we use the correct height
                float top = System.Math.Min(y1, y2);
                float bottom = System.Math.Max(y1, y2);
                float height = bottom - top;
                if (height > 0 && thickness > 0)
                {
                    _renderer.DrawRectangle(x1, top, thickness, height, finalColor);
                }
            }
        }
        else if (style == BorderStyle.Dashed)
        {
            // Draw dashed line
            float dashLength = thickness * 3f;
            float gapLength = thickness;
            float patternLength = dashLength + gapLength;
            
            if (isHorizontal)
            {
                float length = x2 - x1;
                int patternCount = (int)System.Math.Floor(length / patternLength);
                
                if (patternCount > 0 && patternCount < 10000 && dashLength > 0)
                {
                    float totalGapLength = length - (patternCount * dashLength);
                    float adjustedGapLength = patternCount > 0 && totalGapLength >= 0 ? totalGapLength / patternCount : 0;
                    
                    float currentX = x1;
                    for (int i = 0; i < patternCount && currentX < x2; i++)
                    {
                        float dashEnd = System.Math.Min(currentX + dashLength, x2);
                        _renderer.DrawRectangle(currentX, y1, dashEnd - currentX, thickness, finalColor);
                        currentX = dashEnd + adjustedGapLength;
                    }
                }
                else if (length > 0 && dashLength > 0)
                {
                    _renderer.DrawRectangle(x1, y1, System.Math.Min(dashLength, length), thickness, finalColor);
                }
            }
            else
            {
                float length = y2 - y1;
                int patternCount = (int)System.Math.Floor(length / patternLength);
                
                if (patternCount > 0 && patternCount < 10000 && dashLength > 0)
                {
                    float totalGapLength = length - (patternCount * dashLength);
                    float adjustedGapLength = patternCount > 0 && totalGapLength >= 0 ? totalGapLength / patternCount : 0;
                    
                    float currentY = y1;
                    for (int i = 0; i < patternCount && currentY < y2; i++)
                    {
                        float dashEnd = System.Math.Min(currentY + dashLength, y2);
                        _renderer.DrawRectangle(x1, currentY, thickness, dashEnd - currentY, finalColor);
                        currentY = dashEnd + adjustedGapLength;
                    }
                }
                else if (length > 0 && dashLength > 0)
                {
                    _renderer.DrawRectangle(x1, y1, thickness, System.Math.Min(dashLength, length), finalColor);
                }
            }
        }
        else if (style == BorderStyle.Dotted)
        {
            // Draw dotted line (approximate with small rectangles)
            float dotDiameter = thickness;
            float dotRadius = dotDiameter * 0.5f;
            float idealSpacing = thickness * 2f;
            
            if (isHorizontal)
            {
                float length = x2 - x1;
                float centerY = y1 + thickness * 0.5f;
                
                if (length > 0 && dotRadius > 0)
                {
                    int numDots = System.Math.Max(2, (int)System.Math.Floor(length / idealSpacing) + 1);
                    if (numDots > 1000) numDots = 1000;
                    
                    if (numDots == 1)
                    {
                        float centerX = x1 + length * 0.5f;
                        // Approximate circle with square
                        _renderer.DrawRectangle(centerX - dotRadius, centerY - dotRadius, dotDiameter, dotDiameter, finalColor);
                    }
                    else
                    {
                        float availableLength = length - dotDiameter;
                        float actualSpacing = availableLength / (numDots - 1);
                        
                        for (int i = 0; i < numDots; i++)
                        {
                            float dotX = x1 + dotRadius + (i * actualSpacing);
                            dotX = System.Math.Clamp(dotX, x1 + dotRadius, x2 - dotRadius);
                            // Approximate circle with square
                            _renderer.DrawRectangle(dotX - dotRadius, centerY - dotRadius, dotDiameter, dotDiameter, finalColor);
                        }
                    }
                }
            }
            else
            {
                float length = y2 - y1;
                float centerX = x1 + thickness * 0.5f;
                
                if (length > 0 && dotRadius > 0)
                {
                    int numDots = System.Math.Max(2, (int)System.Math.Floor(length / idealSpacing) + 1);
                    if (numDots > 1000) numDots = 1000;
                    
                    if (numDots == 1)
                    {
                        float centerY = y1 + length * 0.5f;
                        // Approximate circle with square
                        _renderer.DrawRectangle(centerX - dotRadius, centerY - dotRadius, dotDiameter, dotDiameter, finalColor);
                    }
                    else
                    {
                        float availableLength = length - dotDiameter;
                        float actualSpacing = availableLength / (numDots - 1);
                        
                        for (int i = 0; i < numDots; i++)
                        {
                            float dotY = y1 + dotRadius + (i * actualSpacing);
                            dotY = System.Math.Clamp(dotY, y1 + dotRadius, y2 - dotRadius);
                            // Approximate circle with square
                            _renderer.DrawRectangle(centerX - dotRadius, dotY - dotRadius, dotDiameter, dotDiameter, finalColor);
                        }
                    }
                }
            }
        }
    }
    
    private void DrawBoxShadow(LayoutBox box, float offsetX, float offsetY)
    {
        var shadow = box.Style.BoxShadow!;
        if (shadow == null) return;
        
        // Calculate shadow rectangle
        float shadowX = box.BackgroundX + offsetX + shadow.OffsetX - shadow.SpreadRadius;
        float shadowY = box.BackgroundY + offsetY + shadow.OffsetY - shadow.SpreadRadius;
        float shadowWidth = box.BackgroundWidth + shadow.SpreadRadius * 2;
        float shadowHeight = box.BackgroundHeight + shadow.SpreadRadius * 2;
        
        // Apply blur by darkening the shadow color (simplified blur effect)
        var shadowColor = shadow.Color;
        if (shadow.BlurRadius > 0)
        {
            // Darken color for blur effect (simplified)
            shadowColor = Color.FromRgb(
                (byte)(shadowColor.R * 0.7f),
                (byte)(shadowColor.G * 0.7f),
                (byte)(shadowColor.B * 0.7f)
            );
        }
        
        shadowColor = ApplyOpacity(shadowColor, box.Style.Opacity * 0.5f); // Shadow opacity
        
        // Draw shadow as a rectangle (simplified - real shadows need blur)
        _renderer.DrawRectangle(shadowX, shadowY, shadowWidth, shadowHeight, shadowColor);
    }
    
    private void DrawBackgroundImage(LayoutBox box, float offsetX, float offsetY)
    {
        if (box.Style.BackgroundImage == null) return;
        
        float x = box.BackgroundX + offsetX;
        float y = box.BackgroundY + offsetY;
        float width = box.BackgroundWidth;
        float height = box.BackgroundHeight;
        
        if (box.Style.BackgroundImage is LinearGradient linearGrad)
        {
            DrawLinearGradient(x, y, width, height, linearGrad, box.Style.Opacity);
        }
        else if (box.Style.BackgroundImage is RadialGradient radialGrad)
        {
            DrawRadialGradient(x, y, width, height, radialGrad, box.Style.Opacity);
        }
    }
    
    private void DrawLinearGradient(float x, float y, float width, float height, LinearGradient gradient, float opacity)
    {
        if (gradient.ColorStops.Count == 0) return;
        
        // Convert angle to radians
        float angleRad = gradient.Angle * MathF.PI / 180f;
        
        // Calculate gradient direction vector
        float dx = MathF.Cos(angleRad);
        float dy = MathF.Sin(angleRad);
        
        // Determine number of strips based on gradient complexity
        int strips = System.Math.Max(20, gradient.ColorStops.Count * 10);
        
        // Draw gradient as strips perpendicular to gradient direction
        for (int i = 0; i < strips; i++)
        {
            float t = i / (float)(strips - 1);
            
            // Find color at this position
            Color color = GetGradientColorAt(gradient.ColorStops, t);
            color = ApplyOpacity(color, opacity);
            
            // Calculate strip position and size
            float stripWidth = width / strips;
            float stripHeight = height / strips;
            
            // For linear gradients, draw perpendicular strips
            // Simplified: draw horizontal or vertical strips based on angle
            if (System.Math.Abs(dx) > System.Math.Abs(dy))
            {
                // More horizontal - draw vertical strips
                _renderer.DrawRectangle(x + i * stripWidth, y, stripWidth, height, color);
            }
            else
            {
                // More vertical - draw horizontal strips
                _renderer.DrawRectangle(x, y + i * stripHeight, width, stripHeight, color);
            }
        }
    }
    
    private void DrawRadialGradient(float x, float y, float width, float height, RadialGradient gradient, float opacity)
    {
        if (gradient.ColorStops.Count == 0) return;
        
        // Center position
        float centerX = x + width * (gradient.CenterX / 100f);
        float centerY = y + height * (gradient.CenterY / 100f);
        
        // Radius
        float maxRadius = System.Math.Max(width * (gradient.RadiusX / 100f), height * (gradient.RadiusY / 100f));
        
        // Safety check
        if (maxRadius > 10000) return;
        
        // Draw concentric circles (approximate with rectangles)
        int circles = System.Math.Max(20, gradient.ColorStops.Count * 10);
        if (circles <= 1) return;
        if (circles > 1000) circles = 1000;
        
        for (int i = circles - 1; i >= 0; i--)
        {
            float t = i / (float)(circles - 1);
            float radius = maxRadius * t;
            
            Color color = GetGradientColorAt(gradient.ColorStops, t);
            color = ApplyOpacity(color, opacity);
            
            // Approximate circle with rectangle (TODO: Use DrawCircle when available)
            _renderer.DrawRectangle(centerX - radius, centerY - radius, radius * 2, radius * 2, color);
        }
    }
    
    private Color GetGradientColorAt(List<(Color Color, float Stop)> stops, float t)
    {
        if (stops.Count == 0) return Color.Black;
        if (stops.Count == 1) return stops[0].Color;
        
        // Clamp t to valid range
        t = System.Math.Max(0f, System.Math.Min(1f, t));
        
        // Find the two stops that bracket t
        for (int i = 0; i < stops.Count - 1; i++)
        {
            float stop1 = stops[i].Stop;
            float stop2 = stops[i + 1].Stop;
            
            if (t >= stop1 && t <= stop2)
            {
                // Interpolate between the two colors
                float localT = (t - stop1) / (stop2 - stop1);
                return LerpColor(stops[i].Color, stops[i + 1].Color, localT);
            }
        }
        
        // If t is outside range, return first or last color
        if (t <= stops[0].Stop)
            return stops[0].Color;
        else
            return stops[stops.Count - 1].Color;
    }
    
    private Color LerpColor(Color a, Color b, float t)
    {
        return Color.FromRgba(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t),
            (byte)(a.A + (b.A - a.A) * t)
        );
    }
    
    private Color ApplyOpacity(Color color, float opacity)
    {
        if (opacity >= 1.0f) return color;
        if (opacity <= 0.0f) return Color.Transparent;
        
        // Blend with white background (simplified - full implementation would use alpha channel)
        return Color.FromRgb(
            (byte)(color.R * opacity + 255 * (1 - opacity)),
            (byte)(color.G * opacity + 255 * (1 - opacity)),
            (byte)(color.B * opacity + 255 * (1 - opacity))
        );
    }
    
    private static bool EqualsIgnoreCase(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
