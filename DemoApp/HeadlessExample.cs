using Engine.Framework;
using Engine.Framework.Core;
using System;

namespace DemoApp;

/// <summary>
/// Example of a headless GameApplication (no windows).
/// Useful for servers, automated tests, batch processing, etc.
/// </summary>
class HeadlessExample : GameApplication
{
    private int _updateCount = 0;
    private float _totalTime = 0f;
    
    /// <summary>
    /// Creates a headless application with no windows.
    /// </summary>
    public HeadlessExample() : base() // No windows = headless mode
    {
    }
    
    protected override void OnInitialize(InputEventSubscriptionHelper events)
    {
        Console.WriteLine("Initializing headless application...");
        Console.WriteLine("This application runs without any windows.");
    }
    
    protected override void OnUpdateState(GameState state)
    {
        _totalTime = state.TotalTime;
        
        // Example: Exit after 5 seconds
        if (_totalTime >= 5.0f)
        {
            Console.WriteLine($"Headless application ran for {_totalTime:F2} seconds. Exiting...");
            Exit();
        }
    }
    
    protected override void OnShutdown()
    {
        Console.WriteLine($"Headless application completed. Total updates: {_updateCount}");
    }
}

