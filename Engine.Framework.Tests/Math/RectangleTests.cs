using Engine.Framework.Math;
using Xunit;

namespace Engine.Framework.Tests.Math;

public class RectangleTests
{
    [Fact]
    public void Rectangle_Creation()
    {
        var rect = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        Assert.Equal(10.0f, rect.X);
        Assert.Equal(20.0f, rect.Y);
        Assert.Equal(100.0f, rect.Width);
        Assert.Equal(50.0f, rect.Height);
    }
    
    [Fact]
    public void Rectangle_FromPositionAndSize()
    {
        var pos = new Vector2(10.0f, 20.0f);
        var size = new Vector2(100.0f, 50.0f);
        var rect = new Rectangle(pos, size);
        
        Assert.Equal(10.0f, rect.X);
        Assert.Equal(20.0f, rect.Y);
        Assert.Equal(100.0f, rect.Width);
        Assert.Equal(50.0f, rect.Height);
    }
    
    [Fact]
    public void Rectangle_Edges()
    {
        var rect = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        
        Assert.Equal(10.0f, rect.Left);
        Assert.Equal(110.0f, rect.Right);
        Assert.Equal(20.0f, rect.Top);
        Assert.Equal(70.0f, rect.Bottom);
    }
    
    [Fact]
    public void Rectangle_Center()
    {
        var rect = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        var center = rect.Center;
        
        Assert.Equal(60.0f, center.X); // 10 + 100/2
        Assert.Equal(45.0f, center.Y); // 20 + 50/2
    }
    
    [Fact]
    public void Rectangle_Contains()
    {
        var rect = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        
        Assert.True(rect.Contains(50.0f, 40.0f));
        Assert.True(rect.Contains(10.0f, 20.0f)); // Top-left corner
        Assert.True(rect.Contains(110.0f, 70.0f)); // Bottom-right corner
        Assert.False(rect.Contains(5.0f, 40.0f)); // Left of rect
        Assert.False(rect.Contains(50.0f, 10.0f)); // Above rect
    }
    
    [Fact]
    public void Rectangle_Contains_Vector2()
    {
        var rect = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        var point = new Vector2(50.0f, 40.0f);
        
        Assert.True(rect.Contains(point));
    }
    
    [Fact]
    public void Rectangle_Intersects()
    {
        var rect1 = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        var rect2 = new Rectangle(50.0f, 40.0f, 100.0f, 50.0f);
        var rect3 = new Rectangle(200.0f, 200.0f, 100.0f, 50.0f);
        
        Assert.True(rect1.Intersects(rect2));
        Assert.False(rect1.Intersects(rect3));
    }
    
    [Fact]
    public void Rectangle_Intersect()
    {
        var rect1 = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        var rect2 = new Rectangle(50.0f, 40.0f, 100.0f, 50.0f);
        var intersection = Rectangle.Intersect(rect1, rect2);
        
        Assert.Equal(50.0f, intersection.X);
        Assert.Equal(40.0f, intersection.Y);
        Assert.Equal(60.0f, intersection.Width); // 110 - 50
        Assert.Equal(30.0f, intersection.Height); // 70 - 40
    }
    
    [Fact]
    public void Rectangle_Equality()
    {
        var rect1 = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        var rect2 = new Rectangle(10.0f, 20.0f, 100.0f, 50.0f);
        var rect3 = new Rectangle(10.0f, 20.0f, 100.0f, 51.0f);
        
        Assert.True(rect1 == rect2);
        Assert.False(rect1 == rect3);
        Assert.True(rect1 != rect3);
    }
}

