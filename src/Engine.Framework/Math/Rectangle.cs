using System;

namespace Engine.Framework.Math;

/// <summary>
/// Represents a rectangle with position and size.
/// </summary>
public struct Rectangle : IEquatable<Rectangle>
{
    /// <summary>
    /// X position of the top-left corner.
    /// </summary>
    public float X { get; set; }
    
    /// <summary>
    /// Y position of the top-left corner.
    /// </summary>
    public float Y { get; set; }
    
    /// <summary>
    /// Width of the rectangle.
    /// </summary>
    public float Width { get; set; }
    
    /// <summary>
    /// Height of the rectangle.
    /// </summary>
    public float Height { get; set; }
    
    /// <summary>
    /// Creates a new rectangle with the specified position and size.
    /// </summary>
    public Rectangle(float x, float y, float width, float height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }
    
    /// <summary>
    /// Creates a new rectangle from position and size vectors.
    /// </summary>
    public Rectangle(Vector2 position, Vector2 size)
    {
        X = position.X;
        Y = position.Y;
        Width = size.X;
        Height = size.Y;
    }
    
    /// <summary>
    /// Gets the X position of the left edge.
    /// </summary>
    public float Left => X;
    
    /// <summary>
    /// Gets the X position of the right edge.
    /// </summary>
    public float Right => X + Width;
    
    /// <summary>
    /// Gets the Y position of the top edge.
    /// </summary>
    public float Top => Y;
    
    /// <summary>
    /// Gets the Y position of the bottom edge.
    /// </summary>
    public float Bottom => Y + Height;
    
    /// <summary>
    /// Gets the position of the top-left corner.
    /// </summary>
    public Vector2 Position => new Vector2(X, Y);
    
    /// <summary>
    /// Gets the size of the rectangle.
    /// </summary>
    public Vector2 Size => new Vector2(Width, Height);
    
    /// <summary>
    /// Gets the center point of the rectangle.
    /// </summary>
    public Vector2 Center => new Vector2(X + Width * 0.5f, Y + Height * 0.5f);
    
    /// <summary>
    /// Checks if the rectangle contains the specified point.
    /// </summary>
    public bool Contains(float x, float y)
    {
        return x >= Left && x <= Right && y >= Top && y <= Bottom;
    }
    
    /// <summary>
    /// Checks if the rectangle contains the specified point.
    /// </summary>
    public bool Contains(Vector2 point) => Contains(point.X, point.Y);
    
    /// <summary>
    /// Checks if the rectangle intersects with another rectangle.
    /// </summary>
    public bool Intersects(Rectangle other)
    {
        return Left < other.Right && Right > other.Left &&
               Top < other.Bottom && Bottom > other.Top;
    }
    
    /// <summary>
    /// Creates a rectangle that represents the intersection of two rectangles.
    /// </summary>
    public static Rectangle Intersect(Rectangle a, Rectangle b)
    {
        var left = MathF.Max(a.Left, b.Left);
        var top = MathF.Max(a.Top, b.Top);
        var right = MathF.Min(a.Right, b.Right);
        var bottom = MathF.Min(a.Bottom, b.Bottom);
        
        if (right > left && bottom > top)
        {
            return new Rectangle(left, top, right - left, bottom - top);
        }
        
        return new Rectangle(0, 0, 0, 0);
    }
    
    public bool Equals(Rectangle other) =>
        X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;
    
    public override bool Equals(object? obj) => obj is Rectangle other && Equals(other);
    
    public override int GetHashCode() => HashCode.Combine(X, Y, Width, Height);
    
    public static bool operator ==(Rectangle left, Rectangle right) => left.Equals(right);
    
    public static bool operator !=(Rectangle left, Rectangle right) => !left.Equals(right);
    
    public override string ToString() => $"({X}, {Y}, {Width}, {Height})";
}

