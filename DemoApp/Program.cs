using Engine.Framework;

namespace DemoApp;

/// <summary>
/// Simple graphics engine demo application.
/// Opens a window with a title to demonstrate the Rust/C# graphics engine.
/// </summary>
class Program
{
    static void Main(string[] args)
    {
        using var app = new DemoApp();
        app.Run();
    }
}

/// <summary>
/// Demo application that opens a window.
/// </summary>
class DemoApp : GameApplication
{
    protected override void OnInitialize()
    {
        Console.WriteLine("Initializing graphics engine demo...");
        
        // Create a window with a title (VSync disabled to show actual FPS)
        var window = CreateWindow("Rusty Sharpy - Graphics Engine Demo", 800, 600, resizable: true, vsync: false);
        Console.WriteLine($"Window created with ID: {window.Id}, Title: {window.Title}");
    }
    
    protected override void OnUpdate(float deltaTime)
    {
        // Game logic goes here
    }
    
    protected override void OnRender(Window window, Renderer renderer)
    {
        // Clear with dark gray background
        renderer.Clear(new Color(30, 30, 30));
        
        // Draw multiple rectangles of different colors
        
        // Red rectangle - top left
        renderer.DrawRectangle(50, 50, 150, 100, Color.Red);
        
        // Green rectangle - top right
        renderer.DrawRectangle(600, 50, 150, 100, Color.Green);
        
        // Blue rectangle - bottom left
        renderer.DrawRectangle(50, 450, 150, 100, Color.Blue);
        
        // Yellow rectangle - bottom right
        renderer.DrawRectangle(600, 450, 150, 100, Color.Yellow);
        
        // Cyan rectangle - center
        renderer.DrawRectangle(325, 250, 150, 100, Color.Cyan);
        
        // Magenta rectangle - center left
        renderer.DrawRectangle(150, 250, 100, 100, Color.Magenta);
        
        // White rectangle - center right
        renderer.DrawRectangle(550, 250, 100, 100, Color.White);
        
        // Draw FPS counter in top-left corner
        var fps = FPS;
        renderer.DrawText(10, 10, 24, $"FPS: {fps:F1}", Color.White);
    }
    
    protected override void OnShutdown()
    {
        Console.WriteLine("Shutting down graphics engine demo...");
    }
}
