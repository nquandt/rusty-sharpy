using Engine.Framework;

namespace DemoApp;

/// <summary>
/// Graphics engine demo application.
/// </summary>
class Program
{
        static void Main(string[] args)
        {
            // Run Pong game with keyboard input
            // Create window and frame directly - no need for a custom GameApplication subclass
            var window = new Window("Rusty Sharpy - Pong", 1200, 800, resizable: false, vsync: false);
            var gameFrame = new PongGameFrame();
            window.AddFrame(gameFrame);
            
            // Create GameApplication with the window and run
            using var app = new GameApplication(window);
            app.Run();
            
            // Uncomment to run automated Pong (no inputs needed - good for testing rendering):
            // var window = new Window("Rusty Sharpy - Auto Pong", 1200, 800, resizable: false, vsync: true);
            // var gameFrame = new AutoPongGameFrame();
            // window.AddFrame(gameFrame);
            // using var app = new GameApplication(window);
            // app.Run();
            
            // Uncomment to run animated demo instead:
            // var window = new Window("Rusty Sharpy - Animated 2D Demo", 1200, 800, resizable: true, vsync: false);
            // using var app = new DemoApp(window);
            // app.Run();
        }
}

// Old animated demo - commented out, use PongGame instead
/*
using Engine.Framework.Math;
using System;

/// <summary>
/// Demo application with animated graphics.
/// </summary>
class AnimatedDemo : GameApplication
{
    private float _time;
    private Vector2[] _bouncingRects = null!;
    private Vector2[] _bouncingVelocities = null!;
    private Color[] _bouncingColors = null!;
    
    protected override void OnInitialize()
    {
        Console.WriteLine("Initializing graphics engine demo...");
        
        // Create a window with a title (VSync disabled to show actual FPS)
        var window = CreateWindow("Rusty Sharpy - Animated 2D Demo", 1200, 800, resizable: true, vsync: false);
        Console.WriteLine($"Window created with ID: {window.Id}, Title: {window.Title}");
        
        // Initialize bouncing rectangles
        var random = new Random(42); // Fixed seed for reproducibility
        _bouncingRects = new Vector2[20];
        _bouncingVelocities = new Vector2[20];
        _bouncingColors = new Color[20];
        
        for (int i = 0; i < _bouncingRects.Length; i++)
        {
            _bouncingRects[i] = new Vector2(
                random.Next(50, 1150),
                random.Next(50, 750)
            );
            _bouncingVelocities[i] = new Vector2(
                (float)(random.NextDouble() * 200 - 100),
                (float)(random.NextDouble() * 200 - 100)
            );
            _bouncingColors[i] = new Color(
                (byte)random.Next(100, 256),
                (byte)random.Next(100, 256),
                (byte)random.Next(100, 256)
            );
        }
    }
    
    protected override void OnUpdate(float deltaTime)
    {
        _time += deltaTime;
        
        // Update bouncing rectangles
        for (int i = 0; i < _bouncingRects.Length; i++)
        {
            var pos = _bouncingRects[i];
            var vel = _bouncingVelocities[i];
            
            // Update position
            pos += vel * deltaTime;
            
            // Bounce off walls
            if (pos.X < 0 || pos.X > 1200 - 80)
            {
                vel = new Vector2(-vel.X, vel.Y);
            }
            if (pos.Y < 0 || pos.Y > 800 - 80)
            {
                vel = new Vector2(vel.X, -vel.Y);
            }
            
            // Clamp position
            pos = new Vector2(
                Math.Clamp(pos.X, 0, 1200 - 80),
                Math.Clamp(pos.Y, 0, 800 - 80)
            );
            
            _bouncingRects[i] = pos;
            _bouncingVelocities[i] = vel;
        }
    }
    
    protected override void OnRender(Window window, Renderer renderer)
    {
        // Clear with dark gray background
        renderer.Clear(new Color(20, 20, 30));
        
        // Draw animated grid lines
        DrawAnimatedGrid(renderer);
        
        // Draw bouncing rectangles
        for (int i = 0; i < _bouncingRects.Length; i++)
        {
            var pos = _bouncingRects[i];
            var color = _bouncingColors[i];
            
            // Add pulsing effect
            var pulse = (MathF.Sin(_time * 2.0f + i) + 1.0f) * 0.5f;
            var size = 60.0f + pulse * 20.0f;
            
            renderer.DrawRectangle(
                pos.X, pos.Y,
                size, size,
                color
            );
        }
        
        // Draw rotating shapes in center
        DrawRotatingShapes(renderer);
        
        // Draw animated lines
        DrawAnimatedLines(renderer);
        
        // Draw FPS counter in top-left corner
        var fps = FPS;
        renderer.DrawText(10, 10, 24, $"FPS: {fps:F1}", Color.White);
        renderer.DrawText(10, 40, 18, $"Time: {_time:F2}s", Color.LightGray);
    }
    
    private void DrawAnimatedGrid(Renderer renderer)
    {
        var gridColor = new Color(40, 40, 50);
        var spacing = 50.0f;
        var offset = (_time * 30.0f) % spacing;
        
        // Vertical lines
        for (float x = -offset; x < 1200; x += spacing)
        {
            renderer.DrawLine(x, 0, x, 800, gridColor, 1.0f);
        }
        
        // Horizontal lines
        for (float y = -offset; y < 800; y += spacing)
        {
            renderer.DrawLine(0, y, 1200, y, gridColor, 1.0f);
        }
    }
    
    private void DrawRotatingShapes(Renderer renderer)
    {
        var center = new Vector2(600, 400);
        var radius = 150.0f;
        var numShapes = 8;
        
        for (int i = 0; i < numShapes; i++)
        {
            var angle = (_time * 1.5f + i * MathF.PI * 2 / numShapes);
            var x = center.X + MathF.Cos(angle) * radius;
            var y = center.Y + MathF.Sin(angle) * radius;
            
            var hue = (i / (float)numShapes + _time * 0.1f) % 1.0f;
            var color = HsvToRgb(hue, 0.8f, 0.9f);
            
            renderer.DrawRectangle(x - 20, y - 20, 40, 40, color);
        }
        
        // Draw connecting lines
        for (int i = 0; i < numShapes; i++)
        {
            var angle1 = (_time * 1.5f + i * MathF.PI * 2 / numShapes);
            var angle2 = (_time * 1.5f + (i + 1) % numShapes * MathF.PI * 2 / numShapes);
            
            var x1 = center.X + MathF.Cos(angle1) * radius;
            var y1 = center.Y + MathF.Sin(angle1) * radius;
            var x2 = center.X + MathF.Cos(angle2) * radius;
            var y2 = center.Y + MathF.Sin(angle2) * radius;
            
            var hue = (i / (float)numShapes + _time * 0.1f) % 1.0f;
            var color = HsvToRgb(hue, 0.6f, 0.7f);
            
            renderer.DrawLine(x1, y1, x2, y2, color, 2.0f);
        }
    }
    
    private void DrawAnimatedLines(Renderer renderer)
    {
        var numLines = 15;
        var centerY = 150.0f;
        var amplitude = 100.0f;
        var frequency = 2.0f;
        
        for (int i = 0; i < numLines; i++)
        {
            var x1 = i * (1200.0f / numLines);
            var x2 = (i + 1) * (1200.0f / numLines);
            
            var y1 = centerY + MathF.Sin(_time * frequency + i * 0.5f) * amplitude;
            var y2 = centerY + MathF.Sin(_time * frequency + (i + 1) * 0.5f) * amplitude;
            
            var hue = (i / (float)numLines + _time * 0.2f) % 1.0f;
            var color = HsvToRgb(hue, 0.9f, 1.0f);
            
            renderer.DrawLine(x1, y1, x2, y2, color, 3.0f);
        }
    }
    
    private Color HsvToRgb(float h, float s, float v)
    {
        var c = v * s;
        var x = c * (1 - MathF.Abs((h * 6) % 2 - 1));
        var m = v - c;
        
        float r, g, b;
        
        if (h < 1.0f / 6.0f)
        {
            r = c; g = x; b = 0;
        }
        else if (h < 2.0f / 6.0f)
        {
            r = x; g = c; b = 0;
        }
        else if (h < 3.0f / 6.0f)
        {
            r = 0; g = c; b = x;
        }
        else if (h < 4.0f / 6.0f)
        {
            r = 0; g = x; b = c;
        }
        else if (h < 5.0f / 6.0f)
        {
            r = x; g = 0; b = c;
        }
        else
        {
            r = c; g = 0; b = x;
        }
        
        return new Color(r + m, g + m, b + m);
    }
    
    protected override void OnShutdown()
    {
        Console.WriteLine("Shutting down graphics engine demo...");
    }
}
*/
