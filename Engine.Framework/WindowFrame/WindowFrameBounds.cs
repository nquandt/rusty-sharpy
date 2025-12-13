using System;
using Engine.Framework.Math;

namespace Engine.Framework.Frames;

/// <summary>
/// Helper factory methods for common WindowFrame bounds patterns.
/// </summary>
public static class WindowFrameBounds
{
    /// <summary>
    /// Creates a bounds function that fills the entire window.
    /// </summary>
    public static Func<float, float, Rectangle> FullWindow()
        => (w, h) => new Rectangle(0, 0, w, h);
    
    /// <summary>
    /// Creates a bounds function with fixed position and size.
    /// </summary>
    public static Func<float, float, Rectangle> Fixed(float x, float y, float width, float height)
        => (w, h) => new Rectangle(x, y, width, height);
    
    /// <summary>
    /// Creates a bounds function that centers a fixed-size frame.
    /// </summary>
    public static Func<float, float, Rectangle> Centered(float width, float height)
        => (w, h) => new Rectangle((w - width) / 2, (h - height) / 2, width, height);
    
    /// <summary>
    /// Creates a bounds function that centers a frame using percentage of window size.
    /// </summary>
    public static Func<float, float, Rectangle> CenteredPercent(float widthPct, float heightPct)
        => (w, h) =>
        {
            var bw = w * widthPct;
            var bh = h * heightPct;
            return new Rectangle((w - bw) / 2, (h - bh) / 2, bw, bh);
        };
    
    /// <summary>
    /// Creates a bounds function for a right-side panel with fixed width.
    /// </summary>
    public static Func<float, float, Rectangle> RightPanel(float width)
        => (w, h) => new Rectangle(w - width, 0, width, h);
    
    /// <summary>
    /// Creates a bounds function for a bottom panel with fixed height.
    /// </summary>
    public static Func<float, float, Rectangle> BottomPanel(float height)
        => (w, h) => new Rectangle(0, h - height, w, height);
    
    /// <summary>
    /// Creates a bounds function for a left-side panel with fixed width.
    /// </summary>
    public static Func<float, float, Rectangle> LeftPanel(float width)
        => (w, h) => new Rectangle(0, 0, width, h);
    
    /// <summary>
    /// Creates a bounds function for a top panel with fixed height.
    /// </summary>
    public static Func<float, float, Rectangle> TopPanel(float height)
        => (w, h) => new Rectangle(0, 0, w, height);
}

