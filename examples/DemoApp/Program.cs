using Engine.Framework;
using Engine.Framework.Frames;

namespace DemoApp;

/// <summary>
/// Graphics engine demo application.
/// </summary>
class Program
{
    static void Main(string[] args)
    {
        // Run Pong game with keyboard input using fluent API
        var app = GameApplication.Create();
        
        app.AddWindow("Rusty Sharpy - Pong", 1200, 800, resizable: false, vsync: false)
            .AddFrame<PongGameFrame>(WindowDefaultBounds.FullWindow);
            
        app.Run();
        
        Console.WriteLine("[Program] Run() returned, Main() ending");
    }
}