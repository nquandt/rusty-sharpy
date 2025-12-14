using System.Reflection;
using Engine.Framework.Frames;
using Engine.Framework.Input;
using Engine.Framework.Math;
using Engine.Framework.Native;
using Femur.Html.Parser;
using Femur.Markup.Abstractions.Nodes;
using Femur.Parsing.Nodes;
using Engine.Framework.Html.Css;

namespace Engine.Framework.Html;

/// <summary>
/// A WindowFrame that renders HTML content with CSS styling.
/// </summary>
public class HtmlFrame : WindowFrame
{
    private DocumentNode? _document;
    private LayoutBox? _layoutRoot;
    private StyleResolver _styleResolver;
    private bool _needsRelayout = true;
    
    // Scrolling
    private float _scrollY = 0;
    private float _targetScrollY = 0;
    private float _maxScrollY = 0;
    private const float ScrollSmoothingRate = 8f; // Scroll smoothing rate
    
    // Debug visualization
    private bool _debugMode = false;
    private LayoutBox? _hoveredBox = null;
    private Vector2 _mousePosition = Vector2.Zero;
    
    public HtmlFrame() : base("html-frame")
    {
        _styleResolver = new StyleResolver();
        
        // Load default CSS from embedded resource
        LoadDefaultStyles();
    }
    
    /// <summary>
    /// Loads HTML from a string.
    /// </summary>
    public void LoadHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
            throw new ArgumentException("HTML content cannot be empty", nameof(html));
            
        // Parse HTML
        _document = HtmlParser.Parse(html);
        _styleResolver.ClearStylesheets();
        
        // Extract and parse CSS from <style> tags
        ExtractAndParseStyles(_document);
        
        _needsRelayout = true;
        _scrollY = 0;
        _targetScrollY = 0;
    }
    
    /// <summary>
    /// Loads an external CSS stylesheet.
    /// </summary>
    public void LoadStylesheet(string css)
    {
        if (string.IsNullOrWhiteSpace(css))
            return;
            
        var stylesheet = CssParser.Parse(css);
        _styleResolver.AddStylesheet(stylesheet);
        _needsRelayout = true;
    }
    
    /// <summary>
    /// Forces a re-layout of the document (e.g., after resize).
    /// </summary>
    public void InvalidateLayout()
    {
        _needsRelayout = true;
    }
    
    protected override void OnAttach(FrameInputEventBus events)
    {
        base.OnAttach(events);
        // No need to initialize renderer here - it's created fresh each frame in OnRender
    }
    
    protected override void OnResize(Rectangle oldBounds, Rectangle newBounds)
    {
        base.OnResize(oldBounds, newBounds);
        InvalidateLayout();
    }
    
    protected override void OnUpdate(float deltaTime)
    {
        base.OnUpdate(deltaTime);
        
        // Update smooth scrolling
        UpdateSmoothScroll(deltaTime);
    }
    
    protected override void OnRender(Renderer renderer)
    {
        base.OnRender(renderer);
        
        if (_document == null)
            return;
            
        // Perform layout if needed
        if (_needsRelayout)
        {
            PerformLayout();
            _needsRelayout = false;
        }
        
        if (_layoutRoot == null)
            return;
        
        // Clear to white background for HTML content (or let body background show through)
        // Note: Window might clear to black, so we clear to white here
        renderer.Clear(Color.White);
        
        // Create a new HtmlRenderer each frame since Renderer is disposed after each frame
        var htmlRenderer = new HtmlRenderer(renderer);
        
        // Configure renderer debug flags from frame properties
        htmlRenderer.EnableBackgrounds = EnableBackgroundRendering;
        htmlRenderer.EnableBorders = EnableBorderRendering;
        htmlRenderer.EnableText = EnableTextRendering;
        
        // Debug output disabled
        // if (System.Math.Abs(_scrollY) > 0.01f || System.Math.Abs(_targetScrollY) > 0.01f)
        // {
        //     System.Console.WriteLine($"[HtmlFrame] Rendering with scrollY={_scrollY}, targetScrollY={_targetScrollY}, maxScrollY={_maxScrollY}");
        // }
        
        htmlRenderer.Render(_layoutRoot, 0, _scrollY);
        
        // Debug visualization
        if (_debugMode || _hoveredBox != null)
        {
            RenderDebugVisualization(renderer, _layoutRoot, _hoveredBox);
        }
    }
    
    /// <summary>
    /// Renders debug visualization showing layout boxes (margin, padding, border, content).
    /// </summary>
    private void RenderDebugVisualization(Renderer renderer, LayoutBox? root, LayoutBox? hoveredBox)
    {
        if (root == null) return;
        
        // Render the color legend in the top-right corner
        RenderDebugLegend(renderer);
        
        // Use the same offset as HtmlRenderer: negative scroll values
        // When scrollY is positive (scrolled down), content moves up (negative offset)
        RenderDebugBox(renderer, root, hoveredBox, 0, -_scrollY);
    }
    
    private void RenderDebugLegend(Renderer renderer)
    {
        // Legend position: top-right corner with padding
        float legendX = Width - 200;
        float legendY = 10;
        float lineHeight = 20;
        float boxSize = 15;
        float fontSize = 12;
        
        // Background for legend (semi-transparent dark background)
        // Draw a filled rectangle with multiple passes for semi-transparency effect
        for (int i = 0; i < 3; i++)
        {
            renderer.DrawRectangle(legendX - 5, legendY - 5, 195, 120, Color.FromRgb(20, 20, 20));
        }
        
        // Draw legend items
        float currentY = legendY;
        
        // Margin - Light Blue
        renderer.DrawRectangle(legendX, currentY, boxSize, boxSize, Color.FromRgb(173, 216, 230));
        renderer.DrawRectangle(legendX, currentY, boxSize, 1, Color.FromRgb(173, 216, 230));
        renderer.DrawRectangle(legendX, currentY + boxSize - 1, boxSize, 1, Color.FromRgb(173, 216, 230));
        renderer.DrawRectangle(legendX, currentY, 1, boxSize, Color.FromRgb(173, 216, 230));
        renderer.DrawRectangle(legendX + boxSize - 1, currentY, 1, boxSize, Color.FromRgb(173, 216, 230));
        renderer.DrawText(legendX + boxSize + 5, currentY + 2, fontSize, "Margin", Color.FromRgb(255, 255, 255));
        currentY += lineHeight;
        
        // Border - Yellow
        renderer.DrawRectangle(legendX, currentY, boxSize, boxSize, Color.FromRgb(255, 255, 0));
        renderer.DrawRectangle(legendX, currentY, boxSize, 1, Color.FromRgb(255, 255, 0));
        renderer.DrawRectangle(legendX, currentY + boxSize - 1, boxSize, 1, Color.FromRgb(255, 255, 0));
        renderer.DrawRectangle(legendX, currentY, 1, boxSize, Color.FromRgb(255, 255, 0));
        renderer.DrawRectangle(legendX + boxSize - 1, currentY, 1, boxSize, Color.FromRgb(255, 255, 0));
        renderer.DrawText(legendX + boxSize + 5, currentY + 2, fontSize, "Border", Color.FromRgb(255, 255, 255));
        currentY += lineHeight;
        
        // Padding - Green
        renderer.DrawRectangle(legendX, currentY, boxSize, boxSize, Color.FromRgb(0, 255, 0));
        renderer.DrawRectangle(legendX, currentY, boxSize, 1, Color.FromRgb(0, 255, 0));
        renderer.DrawRectangle(legendX, currentY + boxSize - 1, boxSize, 1, Color.FromRgb(0, 255, 0));
        renderer.DrawRectangle(legendX, currentY, 1, boxSize, Color.FromRgb(0, 255, 0));
        renderer.DrawRectangle(legendX + boxSize - 1, currentY, 1, boxSize, Color.FromRgb(0, 255, 0));
        renderer.DrawText(legendX + boxSize + 5, currentY + 2, fontSize, "Padding", Color.FromRgb(255, 255, 255));
        currentY += lineHeight;
        
        // Content - Red
        renderer.DrawRectangle(legendX, currentY, boxSize, boxSize, Color.FromRgb(255, 0, 0));
        renderer.DrawRectangle(legendX, currentY, boxSize, 1, Color.FromRgb(255, 0, 0));
        renderer.DrawRectangle(legendX, currentY + boxSize - 1, boxSize, 1, Color.FromRgb(255, 0, 0));
        renderer.DrawRectangle(legendX, currentY, 1, boxSize, Color.FromRgb(255, 0, 0));
        renderer.DrawRectangle(legendX + boxSize - 1, currentY, 1, boxSize, Color.FromRgb(255, 0, 0));
        renderer.DrawText(legendX + boxSize + 5, currentY + 2, fontSize, "Content", Color.FromRgb(255, 255, 255));
        currentY += lineHeight;
        
        // Hovered - White
        renderer.DrawRectangle(legendX, currentY, boxSize, boxSize, Color.FromRgb(255, 255, 255));
        renderer.DrawRectangle(legendX, currentY, boxSize, 1, Color.FromRgb(255, 255, 255));
        renderer.DrawRectangle(legendX, currentY + boxSize - 1, boxSize, 1, Color.FromRgb(255, 255, 255));
        renderer.DrawRectangle(legendX, currentY, 1, boxSize, Color.FromRgb(255, 255, 255));
        renderer.DrawRectangle(legendX + boxSize - 1, currentY, 1, boxSize, Color.FromRgb(255, 255, 255));
        renderer.DrawText(legendX + boxSize + 5, currentY + 2, fontSize, "Hovered", Color.FromRgb(255, 255, 255));
    }
    
    private void RenderDebugBox(Renderer renderer, LayoutBox box, LayoutBox? hoveredBox, float offsetX, float offsetY)
    {
        bool isHovered = (hoveredBox == box);
        bool shouldShow = _debugMode || isHovered;
        
        if (!shouldShow && box.TagName != "root")
            return;
        
        // Render children first (so parent boxes appear on top)
        foreach (var child in box.Children)
        {
            RenderDebugBox(renderer, child, hoveredBox, offsetX, offsetY);
        }
        
        if (box.TagName == "root")
            return;
        
        var style = box.Style;
        
        // Use the EXACT same coordinate calculations as HtmlRenderer
        // This ensures debug boxes align perfectly with rendered content
        
        // Margin box (outermost, light blue) - matches box.X, box.Y
        float marginX = box.X + offsetX;
        float marginY = box.Y + offsetY;
        float marginW = box.TotalWidth;
        float marginH = box.TotalHeight;
        if (marginW > 0 && marginH > 0)
        {
            renderer.DrawRectangle(marginX, marginY, marginW, 1, Color.FromRgb(173, 216, 230)); // Light blue top
            renderer.DrawRectangle(marginX, marginY + marginH - 1, marginW, 1, Color.FromRgb(173, 216, 230)); // Light blue bottom
            renderer.DrawRectangle(marginX, marginY, 1, marginH, Color.FromRgb(173, 216, 230)); // Light blue left
            renderer.DrawRectangle(marginX + marginW - 1, marginY, 1, marginH, Color.FromRgb(173, 216, 230)); // Light blue right
        }
        
        // Border box (yellow) - matches box.BackgroundX/Y but includes borders
        float borderX = box.BackgroundX + offsetX;
        float borderY = box.BackgroundY + offsetY;
        float borderW = box.BackgroundWidth;
        float borderH = box.BackgroundHeight;
        if (borderW > 0 && borderH > 0)
        {
            renderer.DrawRectangle(borderX, borderY, borderW, 1, Color.FromRgb(255, 255, 0)); // Yellow top
            renderer.DrawRectangle(borderX, borderY + borderH - 1, borderW, 1, Color.FromRgb(255, 255, 0)); // Yellow bottom
            renderer.DrawRectangle(borderX, borderY, 1, borderH, Color.FromRgb(255, 255, 0)); // Yellow left
            renderer.DrawRectangle(borderX + borderW - 1, borderY, 1, borderH, Color.FromRgb(255, 255, 0)); // Yellow right
        }
        
        // Padding box (green) - inside border, includes padding + content
        // Padding box should be: ContentY - PaddingTop to ContentY + Height + PaddingBottom
        // Which is: (ContentX - PaddingLeft, ContentY - PaddingTop) with size (Width + PaddingLeft + PaddingRight, Height + PaddingTop + PaddingBottom)
        // This matches where HtmlRenderer draws backgrounds
        float paddingX = box.ContentX - style.PaddingLeft + offsetX;
        float paddingY = box.ContentY - style.PaddingTop + offsetY;
        float paddingW = box.Width + style.PaddingLeft + style.PaddingRight;
        float paddingH = box.Height + style.PaddingTop + style.PaddingBottom;
        if (paddingW > 0 && paddingH > 0)
        {
            renderer.DrawRectangle(paddingX, paddingY, paddingW, 1, Color.FromRgb(0, 255, 0)); // Green top
            renderer.DrawRectangle(paddingX, paddingY + paddingH - 1, paddingW, 1, Color.FromRgb(0, 255, 0)); // Green bottom
            renderer.DrawRectangle(paddingX, paddingY, 1, paddingH, Color.FromRgb(0, 255, 0)); // Green left
            renderer.DrawRectangle(paddingX + paddingW - 1, paddingY, 1, paddingH, Color.FromRgb(0, 255, 0)); // Green right
        }
        
        // Content box (red) - matches exactly where HtmlRenderer draws text/content
        // For text nodes: RenderText uses box.X + offsetX, box.Y + offsetY (line 139-140)
        // For block elements: ContentX/Y is where children (text nodes) are positioned
        float contentX, contentY;
        if (box.IsTextNode)
        {
            // Text nodes: RenderText draws at box.X + offsetX, box.Y + offsetY
            // Text nodes have no margin/border/padding, so ContentX = X, ContentY = Y
            contentX = box.X + offsetX;
            contentY = box.Y + offsetY;
        }
        else
        {
            // Block elements: ContentX/Y is where children are positioned
            // This matches where text nodes will be drawn (they're positioned at parent.ContentX + currentX, parent.ContentY + currentLineTopY)
            contentX = box.ContentX + offsetX;
            contentY = box.ContentY + offsetY;
        }
        
        if (box.Width > 0 && box.Height > 0)
        {
            renderer.DrawRectangle(contentX, contentY, box.Width, 1, Color.FromRgb(255, 0, 0)); // Red top
            renderer.DrawRectangle(contentX, contentY + box.Height - 1, box.Width, 1, Color.FromRgb(255, 0, 0)); // Red bottom
            renderer.DrawRectangle(contentX, contentY, 1, box.Height, Color.FromRgb(255, 0, 0)); // Red left
            renderer.DrawRectangle(contentX + box.Width - 1, contentY, 1, box.Height, Color.FromRgb(255, 0, 0)); // Red right
        }
        
        // Highlight hovered box with a thicker outline
        if (isHovered)
        {
            renderer.DrawRectangle(marginX - 2, marginY - 2, marginW + 4, 3, Color.FromRgb(255, 255, 255)); // White highlight
            renderer.DrawRectangle(marginX - 2, marginY + marginH - 1, marginW + 4, 3, Color.FromRgb(255, 255, 255));
            renderer.DrawRectangle(marginX - 2, marginY - 2, 3, marginH + 4, Color.FromRgb(255, 255, 255));
            renderer.DrawRectangle(marginX + marginW - 1, marginY - 2, 3, marginH + 4, Color.FromRgb(255, 255, 255));
        }
    }
    
    /// <summary>
    /// Gets or sets whether to render backgrounds. Useful for debugging.
    /// </summary>
    public bool EnableBackgroundRendering { get; set; } = true;
    
    /// <summary>
    /// Gets or sets whether to render borders. Useful for debugging.
    /// </summary>
    public bool EnableBorderRendering { get; set; } = true;
    
    /// <summary>
    /// Gets or sets whether to render text. Useful for debugging.
    /// </summary>
    public bool EnableTextRendering { get; set; } = true;
    
    protected override EventResult HandleEvent(InputEvent evt)
    {
        // Handle keyboard events for debug mode
        const uint EVENT_KEY = 1;
        if (evt.EventType == EVENT_KEY)
        {
            var keyEvent = evt.Key;
            if (keyEvent.Pressed && !keyEvent.Repeat)
            {
                // Toggle debug mode with F1
                if (keyEvent.KeyCode == Key.F1)
                {
                    _debugMode = !_debugMode;
                    return EventResult.Consumed;
                }
            }
        }
        
        // Handle mouse motion for hover detection
        const uint EVENT_MOUSE_MOTION = 3;
        if (evt.EventType == EVENT_MOUSE_MOTION)
        {
            var motion = evt.MouseMotion;
            _mousePosition = new Vector2(motion.X, motion.Y);
            
            // Find the box under the mouse cursor
            _hoveredBox = FindBoxAtPosition(_layoutRoot, _mousePosition.X, _mousePosition.Y + _scrollY);
            
            return EventResult.PassThrough; // Allow other handlers to see mouse motion
        }
        
        // Handle mouse wheel scrolling
        // EVENT_MOUSE_WHEEL = 4 (from NativeMethods, but it's internal, so use constant)
        const uint EVENT_MOUSE_WHEEL = 4;
        if (evt.EventType == EVENT_MOUSE_WHEEL)
        {
            var wheel = evt.MouseWheel;
            
            // Mouse wheel events don't have position, but GameApplication routes them
            // to frames based on current mouse position. If we're receiving the event,
            // the mouse is likely over this frame. We can also check InputManager.MousePosition
            // if needed, but for now just handle all wheel events that reach us.
            
            // DeltaY: positive = scroll down (wheel forward), negative = scroll up (wheel backward)
            // When scrolling down (DeltaY > 0), we want to see content below, so scrollY should increase
            // When scrolling up (DeltaY < 0), we want to see content above, so scrollY should decrease
            // But in rendering, positive scrollY moves content UP (y = box.Y - scrollY)
            // So: scrollDelta should be NEGATIVE when DeltaY is positive (scroll down = move content up = increase scrollY)
            float scrollDelta = -wheel.DeltaY * 15f; // 15 pixels per scroll unit (reduced from 30 for slower scrolling)
            SmoothScroll(scrollDelta);
            
            // Debug output disabled
            // System.Console.WriteLine($"[HtmlFrame] Wheel event: DeltaY={wheel.DeltaY}, scrollDelta={scrollDelta}, _scrollY={_scrollY}, _targetScrollY={_targetScrollY}, _maxScrollY={_maxScrollY}");
            
            return EventResult.Consumed;
        }
        
        // TODO: Handle mouse clicks for link navigation, etc.
        // TODO: Handle keyboard for text selection, etc.
        
        return EventResult.PassThrough;
    }
    
    /// <summary>
    /// Finds the layout box at the specified position (in viewport coordinates).
    /// </summary>
    private LayoutBox? FindBoxAtPosition(LayoutBox? box, float x, float y)
    {
        if (box == null) return null;
        
        // Convert viewport coordinates to document coordinates (account for scroll)
        float docX = x;
        float docY = y + _scrollY; // Add scroll offset to get document Y
        
        // Check if point is within this box's bounds (including margin)
        float boxLeft = box.X;
        float boxTop = box.Y;
        float boxRight = boxLeft + box.TotalWidth;
        float boxBottom = boxTop + box.TotalHeight;
        
        if (docX >= boxLeft && docX <= boxRight && docY >= boxTop && docY <= boxBottom)
        {
            // Check children (most specific first - check in reverse order)
            for (int i = box.Children.Count - 1; i >= 0; i--)
            {
                var child = box.Children[i];
                var found = FindBoxAtPosition(child, x, y);
                if (found != null)
                    return found;
            }
            
            // No child contains the point, so this box does
            return box;
        }
        
        return null;
    }
    
    private void LoadDefaultStyles()
    {
        // Load default.css from embedded resource
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = "Engine.Framework.Html.default.css";
        
        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream != null)
        {
            using var reader = new System.IO.StreamReader(stream);
            var css = reader.ReadToEnd();
            var stylesheet = CssParser.Parse(css);
            _styleResolver.SetUserAgentStylesheet(stylesheet);
        }
    }
    
    private void ExtractAndParseStyles(DocumentNode document)
    {
        ExtractStylesFromElement(document);
    }
    
    private void ExtractStylesFromElement(Node node)
    {
        if (node is ElementNode element)
        {
            if (element.TagName.Equals("style", StringComparison.OrdinalIgnoreCase))
            {
                var cssContent = GetTextContent(element);
                if (!string.IsNullOrWhiteSpace(cssContent))
                {
                    var stylesheet = CssParser.Parse(cssContent);
                    _styleResolver.AddStylesheet(stylesheet);
                }
            }
            
            if (element.HasChildren)
            {
                foreach (var child in element.Children)
                {
                    ExtractStylesFromElement(child);
                }
            }
        }
        else if (node is ContainerNode container && container.HasChildren)
        {
            foreach (var child in container.Children)
            {
                ExtractStylesFromElement(child);
            }
        }
    }
    
    private string GetTextContent(ElementNode element)
    {
        var text = new System.Text.StringBuilder();
        
        if (element.HasChildren)
        {
            foreach (var child in element.Children)
            {
                if (child is TextNode textNode)
                {
                    text.Append(textNode.Content);
                }
            }
        }
        
        return text.ToString();
    }
    
    private void PerformLayout()
    {
        if (_document == null)
            return;
            
        // Preserve scroll position
        float oldMaxScrollY = _maxScrollY;
        float oldScrollY = _scrollY;
        float oldTargetScrollY = _targetScrollY;
            
        // Update style resolver viewport
        _styleResolver.ViewportWidth = Width;
        _styleResolver.ViewportHeight = Height;
        
        // Perform layout (pass Window for text measurement)
        var engine = new LayoutEngine(Width, Height, _styleResolver, Window);
        _layoutRoot = engine.ComputeLayout(_document);
        
        // Calculate new max scroll
        float contentHeight = CalculateContentHeight(_layoutRoot);
        float newMaxScrollY = System.Math.Max(0, contentHeight - Height);
        
        // Debug output disabled
        // System.Console.WriteLine($"[HtmlFrame] Layout: contentHeight={contentHeight}, frameHeight={Height}, maxScrollY={newMaxScrollY}");
        
        _maxScrollY = newMaxScrollY;
        
        // Preserve scroll positions
        if (newMaxScrollY <= 0)
        {
            _scrollY = 0f;
            _targetScrollY = 0f;
        }
        else if (newMaxScrollY < oldMaxScrollY && oldMaxScrollY > 0)
        {
            _scrollY = System.Math.Min(oldScrollY, newMaxScrollY);
            _targetScrollY = System.Math.Min(oldTargetScrollY, newMaxScrollY);
        }
        else
        {
            if (_scrollY > newMaxScrollY)
                _scrollY = newMaxScrollY;
            if (_targetScrollY > newMaxScrollY)
                _targetScrollY = newMaxScrollY;
        }
    }
    
    private float CalculateContentHeight(LayoutBox box)
    {
        float maxY = box.Y + box.TotalHeight;
        
        foreach (var child in box.Children)
        {
            maxY = System.Math.Max(maxY, CalculateContentHeight(child));
        }
        
        return maxY;
    }
    
    private void UpdateSmoothScroll(float deltaTime)
    {
        if (_maxScrollY < 0) _maxScrollY = 0;
        
        if (_maxScrollY <= 0)
        {
            _scrollY = 0f;
            _targetScrollY = 0f;
            return;
        }
        
        if (_targetScrollY < 0)
            _targetScrollY = 0;
        else if (_targetScrollY > _maxScrollY)
            _targetScrollY = _maxScrollY;
        
        float distance = _targetScrollY - _scrollY;
        
        if (System.Math.Abs(distance) > 0.01f)
        {
            float smoothingFactor = 1f - MathF.Exp(-ScrollSmoothingRate * deltaTime);
            _scrollY += distance * smoothingFactor;
        }
        else
        {
            _scrollY = _targetScrollY;
        }
        
        if (_scrollY < 0)
        {
            _scrollY = 0;
            _targetScrollY = 0;
        }
        else if (_scrollY > _maxScrollY)
        {
            _scrollY = _maxScrollY;
            _targetScrollY = _maxScrollY;
        }
    }
    
    /// <summary>
    /// Smoothly scroll the view by a delta amount.
    /// </summary>
    public void SmoothScroll(float deltaY)
    {
        if (_maxScrollY <= 0)
            return;
            
        float newTarget = _targetScrollY + deltaY;
        
        if (newTarget < 0)
            newTarget = 0;
        else if (newTarget > _maxScrollY)
            newTarget = _maxScrollY;
        
        _targetScrollY = newTarget;
    }
}
