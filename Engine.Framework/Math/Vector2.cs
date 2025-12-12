using System;

namespace Engine.Framework.Math;

/// <summary>
/// Represents a 2D vector with X and Y components.
/// </summary>
public struct Vector2 : IEquatable<Vector2>
{
    /// <summary>
    /// X component of the vector.
    /// </summary>
    public float X { get; set; }
    
    /// <summary>
    /// Y component of the vector.
    /// </summary>
    public float Y { get; set; }
    
    /// <summary>
    /// Creates a new vector with the specified X and Y components.
    /// </summary>
    public Vector2(float x, float y)
    {
        X = x;
        Y = y;
    }
    
    /// <summary>
    /// Gets a vector with both components set to zero.
    /// </summary>
    public static Vector2 Zero => new Vector2(0, 0);
    
    /// <summary>
    /// Gets a vector with both components set to one.
    /// </summary>
    public static Vector2 One => new Vector2(1, 1);
    
    /// <summary>
    /// Gets a vector pointing up (0, -1).
    /// </summary>
    public static Vector2 Up => new Vector2(0, -1);
    
    /// <summary>
    /// Gets a vector pointing down (0, 1).
    /// </summary>
    public static Vector2 Down => new Vector2(0, 1);
    
    /// <summary>
    /// Gets a vector pointing left (-1, 0).
    /// </summary>
    public static Vector2 Left => new Vector2(-1, 0);
    
    /// <summary>
    /// Gets a vector pointing right (1, 0).
    /// </summary>
    public static Vector2 Right => new Vector2(1, 0);
    
    /// <summary>
    /// Gets the length (magnitude) of the vector.
    /// </summary>
    public float Length => MathF.Sqrt(X * X + Y * Y);
    
    /// <summary>
    /// Gets the squared length of the vector (faster than Length).
    /// </summary>
    public float LengthSquared => X * X + Y * Y;
    
    /// <summary>
    /// Normalizes the vector to unit length.
    /// </summary>
    public Vector2 Normalized()
    {
        var length = Length;
        if (length > 0.0001f)
        {
            return new Vector2(X / length, Y / length);
        }
        return Zero;
    }
    
    /// <summary>
    /// Adds two vectors.
    /// </summary>
    public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.X + b.X, a.Y + b.Y);
    
    /// <summary>
    /// Subtracts two vectors.
    /// </summary>
    public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.X - b.X, a.Y - b.Y);
    
    /// <summary>
    /// Multiplies a vector by a scalar.
    /// </summary>
    public static Vector2 operator *(Vector2 v, float scalar) => new Vector2(v.X * scalar, v.Y * scalar);
    
    /// <summary>
    /// Multiplies a scalar by a vector.
    /// </summary>
    public static Vector2 operator *(float scalar, Vector2 v) => new Vector2(v.X * scalar, v.Y * scalar);
    
    /// <summary>
    /// Divides a vector by a scalar.
    /// </summary>
    public static Vector2 operator /(Vector2 v, float scalar) => new Vector2(v.X / scalar, v.Y / scalar);
    
    /// <summary>
    /// Negates a vector.
    /// </summary>
    public static Vector2 operator -(Vector2 v) => new Vector2(-v.X, -v.Y);
    
    /// <summary>
    /// Calculates the dot product of two vectors.
    /// </summary>
    public static float Dot(Vector2 a, Vector2 b) => a.X * b.X + a.Y * b.Y;
    
    /// <summary>
    /// Calculates the distance between two vectors.
    /// </summary>
    public static float Distance(Vector2 a, Vector2 b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
    
    /// <summary>
    /// Calculates the squared distance between two vectors (faster than Distance).
    /// </summary>
    public static float DistanceSquared(Vector2 a, Vector2 b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }
    
    /// <summary>
    /// Linearly interpolates between two vectors.
    /// </summary>
    public static Vector2 Lerp(Vector2 a, Vector2 b, float t)
    {
        t = System.Math.Clamp(t, 0f, 1f);
        return new Vector2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    }
    
    public bool Equals(Vector2 other) => X == other.X && Y == other.Y;
    
    public override bool Equals(object? obj) => obj is Vector2 other && Equals(other);
    
    public override int GetHashCode() => HashCode.Combine(X, Y);
    
    public static bool operator ==(Vector2 left, Vector2 right) => left.Equals(right);
    
    public static bool operator !=(Vector2 left, Vector2 right) => !left.Equals(right);
    
    public override string ToString() => $"({X}, {Y})";
}

