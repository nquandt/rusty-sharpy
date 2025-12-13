using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Engine.Framework.Native;
using Engine.Framework.Input;
using Engine.Framework.Core;

namespace Engine.Framework;

/// <summary>
/// Base class for all applications using the graphics engine.
/// Manages the main game loop and window lifecycle.
/// </summary>
public abstract class GameApplication : IDisposable
{
    private readonly List<Window> _windows = new();
    private bool _disposed;
    private bool _running;
    private readonly Stopwatch _frameTimer = Stopwatch.StartNew();
    private double _lastFrameTime;
    private double _lastDeltaTime;
    private readonly GameState _state = new();
    private ulong _frameCounter;
    
    /// <summary>
    /// Gets whether the application is currently running.
    /// </summary>
    protected bool Running => _running && !_disposed;
    
    /// <summary>
    /// Gets the collection of all windows.
    /// </summary>
    protected IReadOnlyList<Window> Windows => _windows;
    
    /// <summary>
    /// Gets the current game state.
    /// Updated each frame before OnUpdate() is called.
    /// </summary>
    protected GameState State => _state;
    
    protected GameApplication()
    {
        var result = NativeMethods.engine_initialize();
        if (result != NativeMethods.ERROR_SUCCESS)
        {
            throw new InvalidOperationException(
                $"Failed to initialize graphics engine: error code {result}");
        }
    }
    
    // ========================================================================
    // LIFECYCLE METHODS - Override these in your game
    // ========================================================================
    
    /// <summary>
    /// Called once when the application starts.
    /// Create windows and load resources here.
    /// </summary>
    protected virtual void OnInitialize() { }
    
    /// <summary>
    /// Called when input events occur. Override to handle input.
    /// </summary>
    /// <param name="window">The window that received the input</param>
    /// <param name="evt">The input event</param>
    protected virtual void OnInput(Window window, Input.InputEvent evt) { }
    
    /// <summary>
    /// Called every frame before OnUpdate() to update game state based on input.
    /// Override to update state.isPaused, state.isStarted, etc. based on input actions.
    /// </summary>
    /// <param name="state">The current game state (can be modified)</param>
    protected virtual void OnUpdateState(GameState state) { }
    
    /// <summary>
    /// Called every frame. Implement game logic here.
    /// Use State.IsPaused, State.IsStarted, etc. instead of querying input directly.
    /// </summary>
    /// <param name="deltaTime">Time since last frame in seconds</param>
    protected virtual void OnUpdate(float deltaTime) { }
    
    /// <summary>
    /// Called every frame to render graphics.
    /// </summary>
    /// <param name="window">The window being rendered to</param>
    /// <param name="renderer">The renderer for drawing commands</param>
    protected virtual void OnRender(Window window, Renderer renderer) { }
    
    /// <summary>
    /// Called once when the application shuts down.
    /// Cleanup resources here.
    /// </summary>
    protected virtual void OnShutdown() { }
    
    // ========================================================================
    // WINDOW MANAGEMENT
    // ========================================================================
    
    /// <summary>
    /// Creates a new window with the specified configuration.
    /// </summary>
    protected Window CreateWindow(
        string title,
        int width,
        int height,
        bool resizable = true,
        bool vsync = true)
    {
        var window = new Window(title, width, height, resizable, vsync);
        _windows.Add(window);
        return window;
    }
    
    /// <summary>
    /// Destroys a window and removes it from the application.
    /// </summary>
    protected void DestroyWindow(Window window)
    {
        _windows.Remove(window);
        window.Dispose();
    }
    
    // ========================================================================
    // MAIN LOOP
    // ========================================================================
    
    /// <summary>
    /// Main game loop. Runs until Exit() is called or all windows are closed.
    /// </summary>
    public virtual void Run()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(GameApplication));
        }
        
        Initialize();
        
        _running = true;
        _frameTimer.Restart();
        _lastFrameTime = 0;
        
        while (_running && _windows.Count > 0)
        {
            // ================================================================
            // AAA Game Loop Structure (matching example document)
            // ================================================================
            
            // Phase 1: Calculate Delta Time
            var deltaTime = CalculateDeltaTime();
            
            // Phase 2: Poll Platform Events → Queue InputEvents
            var anyWindowOpen = false;
            foreach (var window in _windows.ToArray())
            {
                if (window.PollEvents())
                {
                    anyWindowOpen = true;
                }
                else
                {
                    // Window wants to close
                    DestroyWindow(window);
                }
            }
            
            if (!anyWindowOpen)
            {
                _running = false;
                break;
            }
            
            // Phase 3: Process Deferred Events → Update InputManager state
            foreach (var window in _windows.ToArray())
            {
                window.Input.ProcessEvents();
            }
            
            // Phase 4: Distribute Input Events → OnInput() / listeners
            foreach (var window in _windows.ToArray())
            {
                // Set up callback to route events to OnInput
                window.Input.SetInputCallback(evt => OnInput(window, evt));
                
                // Distribute events (calls callback and listeners)
                window.Input.DistributeEvents();
            }
            
            // Phase 4.5: Update Game State → OnUpdateState(state)
            // Update state based on input before game logic runs
            _state.DeltaTime = (float)deltaTime;
            _state.FrameNumber = _frameCounter++;
            _state.TotalTime += (float)deltaTime;
            OnUpdateState(_state);
            
            // Phase 5: Update Phase → GameApplication.OnUpdate(deltaTime)
            // Note: Pause logic is handled by individual games in OnUpdateState()
            // Games can check their own state.IsPaused in OnUpdate() if needed
            Update((float)deltaTime);
            
            // Phase 6: Render Phase → GameApplication.OnRender(window, renderer)
            foreach (var window in _windows.ToArray())
            {
                unsafe
                {
                    var renderer = window.BeginFrame();
                    if (renderer != null)
                    {
                        OnRender(window, renderer);
                        // Get context before disposing (dispose sets command_count)
                        var context = renderer.GetContext();
                        renderer.Dispose(); // Sets command_count in context
                        if (context != null)
                        {
                            window.EndFrame(context, renderer);
                        }
                    }
                }
            }
            
            // Phase 7: End Frame → Clear frame-specific state
            foreach (var window in _windows.ToArray())
            {
                window.Input.EndFrame();
            }
        }
        
        Shutdown();
    }
    
    /// <summary>
    /// Stops the application, causing Run() to exit.
    /// </summary>
    public void Exit()
    {
        _running = false;
    }
    
    // ========================================================================
    // PRIVATE IMPLEMENTATION
    // ========================================================================
    
    private void Initialize()
    {
        OnInitialize();
    }
    
    private void Update(double deltaTime)
    {
        OnUpdate((float)deltaTime);
    }
    
    private void Shutdown()
    {
        OnShutdown();
        
        foreach (var window in _windows.ToArray())
        {
            window.Dispose();
        }
        
        _windows.Clear();
    }
    
    private double CalculateDeltaTime()
    {
        var currentTime = _frameTimer.Elapsed.TotalSeconds;
        var deltaTime = currentTime - _lastFrameTime;
        _lastFrameTime = currentTime;
        _lastDeltaTime = deltaTime;
        
        return deltaTime;
    }
    
    /// <summary>
    /// Gets the current frames per second (FPS) based on the last frame's delta time.
    /// Simple and efficient: FPS = 1.0 / deltaTime
    /// </summary>
    protected float FPS
    {
        get
        {
            return _lastDeltaTime > 0.0 ? (float)(1.0 / _lastDeltaTime) : 0.0f;
        }
    }
    
    
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        
        if (_running)
        {
            Exit();
            Shutdown();
        }
        
        NativeMethods.engine_shutdown();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

