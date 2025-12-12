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
        
        // Create a window with a title
        var window = CreateWindow("Rusty Sharpy - Graphics Engine Demo", 800, 600);
        Console.WriteLine($"Window created with ID: {window.Id}, Title: {window.Title}");
    }
    
    protected override void OnUpdate(float deltaTime)
    {
        // For now, just keep the window open
        // In future milestones, we'll add rendering here
    }
    
    protected override void OnShutdown()
    {
        Console.WriteLine("Shutting down graphics engine demo...");
    }
}
