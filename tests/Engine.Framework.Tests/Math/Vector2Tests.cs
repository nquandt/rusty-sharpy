using Engine.Framework.Math;
using Xunit;

namespace Engine.Framework.Tests.Math;

public class Vector2Tests
{
    [Fact]
    public void Vector2_Creation()
    {
        var v = new Vector2(10.0f, 20.0f);
        Assert.Equal(10.0f, v.X);
        Assert.Equal(20.0f, v.Y);
    }
    
    [Fact]
    public void Vector2_Zero()
    {
        var zero = Vector2.Zero;
        Assert.Equal(0.0f, zero.X);
        Assert.Equal(0.0f, zero.Y);
    }
    
    [Fact]
    public void Vector2_Addition()
    {
        var a = new Vector2(10.0f, 20.0f);
        var b = new Vector2(5.0f, 15.0f);
        var result = a + b;
        
        Assert.Equal(15.0f, result.X);
        Assert.Equal(35.0f, result.Y);
    }
    
    [Fact]
    public void Vector2_Subtraction()
    {
        var a = new Vector2(10.0f, 20.0f);
        var b = new Vector2(5.0f, 15.0f);
        var result = a - b;
        
        Assert.Equal(5.0f, result.X);
        Assert.Equal(5.0f, result.Y);
    }
    
    [Fact]
    public void Vector2_Multiplication()
    {
        var v = new Vector2(10.0f, 20.0f);
        var result = v * 2.0f;
        
        Assert.Equal(20.0f, result.X);
        Assert.Equal(40.0f, result.Y);
    }
    
    [Fact]
    public void Vector2_Length()
    {
        var v = new Vector2(3.0f, 4.0f);
        Assert.Equal(5.0f, v.Length, 0.0001f);
    }
    
    [Fact]
    public void Vector2_LengthSquared()
    {
        var v = new Vector2(3.0f, 4.0f);
        Assert.Equal(25.0f, v.LengthSquared);
    }
    
    [Fact]
    public void Vector2_Normalized()
    {
        var v = new Vector2(3.0f, 4.0f);
        var normalized = v.Normalized();
        
        Assert.Equal(1.0f, normalized.Length, 0.0001f);
    }
    
    [Fact]
    public void Vector2_Dot()
    {
        var a = new Vector2(1.0f, 2.0f);
        var b = new Vector2(3.0f, 4.0f);
        var dot = Vector2.Dot(a, b);
        
        Assert.Equal(11.0f, dot); // 1*3 + 2*4 = 11
    }
    
    [Fact]
    public void Vector2_Distance()
    {
        var a = new Vector2(0.0f, 0.0f);
        var b = new Vector2(3.0f, 4.0f);
        var distance = Vector2.Distance(a, b);
        
        Assert.Equal(5.0f, distance, 0.0001f);
    }
    
    [Fact]
    public void Vector2_Lerp()
    {
        var a = new Vector2(0.0f, 0.0f);
        var b = new Vector2(10.0f, 10.0f);
        var result = Vector2.Lerp(a, b, 0.5f);
        
        Assert.Equal(5.0f, result.X, 0.0001f);
        Assert.Equal(5.0f, result.Y, 0.0001f);
    }
    
    [Fact]
    public void Vector2_Equality()
    {
        var a = new Vector2(10.0f, 20.0f);
        var b = new Vector2(10.0f, 20.0f);
        var c = new Vector2(10.0f, 21.0f);
        
        Assert.True(a == b);
        Assert.False(a == c);
        Assert.True(a != c);
    }
}

