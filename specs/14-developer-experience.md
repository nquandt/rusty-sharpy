# 14. Developer Experience

## 14.1 Minimal Example

```csharp
using Engine.Framework;

class SimpleGame : GameApplication
{
    protected override void OnInitialize()
    {
        var window = CreateWindow("Hello World", 800, 600);
        window.SetScene(new HelloScene());
    }
}

class HelloScene : Scene
{
    public override void OnRender(Renderer renderer)
    {
        renderer.Clear(Color.CornflowerBlue);
        renderer.DrawText("Hello, World!", 100, 100, 48, Color.White);
    }
}

class Program
{
    static void Main()
    {
        using var game = new SimpleGame();
        game.Run();
    }
}
```

## 14.2 Advanced Example (Custom Loop)

```csharp
class AdvancedGame : GameApplication
{
    private const float FixedTimeStep = 1f / 60f;
    private float _accumulator;
    
    public override void Run()
    {
        Initialize();
        
        var timer = Stopwatch.StartNew();
        var lastTime = 0.0;
        
        while (Running)
        {
            var currentTime = timer.Elapsed.TotalSeconds;
            var frameTime = (float)(currentTime - lastTime);
            lastTime = currentTime;
            
            _accumulator += frameTime;
            
            PollEvents();
            
            // Fixed timestep updates
            while (_accumulator >= FixedTimeStep)
            {
                Update(FixedTimeStep);
                _accumulator -= FixedTimeStep;
            }
            
            RenderAll();
        }
        
        Shutdown();
    }
}
```

## 14.3 Error Messages

All errors should be clear and actionable:

```csharp
// Good error message
throw new EngineException(
    "Failed to create window. This may be caused by:\n" +
    "  1. No graphics drivers installed\n" +
    "  2. Unsupported graphics API\n" +
    "  3. Out of video memory\n" +
    "Check the log file for details: engine.log");

// Bad error message
throw new Exception("Error -1");
```

