using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Engine.Framework.Native;
using Engine.Framework.Input;
using Engine.Framework.Core;
using Engine.Framework.Frames;
using Engine.Framework.Math;

namespace Engine.Framework;

/// <summary>
/// Base class for all applications using the graphics engine.
/// Manages the main game loop and window lifecycle.
/// Can be used directly for simple applications that only need frames.
/// </summary>
public class GameApplication : IDisposable
{
    private readonly List<IWindow> _windows = new();
    private bool _disposed;
    private bool _running;
    private readonly Stopwatch _frameTimer = Stopwatch.StartNew();
    private double _lastFrameTime;
    private double _lastDeltaTime;
    private readonly GameState _state = new();
    private ulong _frameCounter;
    private InputEventSubscriptionHelper? _eventsHelper;
    
    /// <summary>
    /// Gets whether the application is currently running.
    /// </summary>
    protected bool Running => _running && !_disposed;
    
    /// <summary>
    /// Gets the collection of all windows.
    /// </summary>
    protected IReadOnlyList<IWindow> Windows => _windows;
    
    /// <summary>
    /// Gets the current game state.
    /// Updated each frame before OnUpdate() is called.
    /// </summary>
    protected GameState State => _state;
    
    /// <summary>
    /// Creates a new builder for fluent application creation.
    /// </summary>
    /// <returns>A builder instance for configuring and running the application</returns>
    /// <example>
    /// <code>
    /// var app = GameApplication.Create();
    /// app.AddWindow("My Game", 1200, 800)
    ///     .AddFrame(new MyGameFrame(), WindowFrameBounds.FullWindow());
    /// app.Run();
    /// </code>
    /// </example>
    public static Builder Create()
    {
        return Builder.Create();
    }
    
    /// <summary>
    /// Initializes a new instance of GameApplication with the specified windows.
    /// Windows should be created in Program.cs before creating the GameApplication.
    /// </summary>
    /// <param name="windows">The windows to manage. At least one window is required.</param>
    /// <example>
    /// <code>
    /// // In Program.cs:
    /// var window = new Window("My Game", 800, 600);
    /// using var app = new MyGame(window);
    /// app.Run();
    /// </code>
    /// </example>
    public GameApplication(params IWindow[] windows)
    {
        if (windows == null || windows.Length == 0)
        {
            throw new ArgumentException("At least one window is required", nameof(windows));
        }
        
        var result = NativeMethods.engine_initialize();
        if (result != NativeMethods.ERROR_SUCCESS)
        {
            throw new InvalidOperationException(
                $"Failed to initialize graphics engine: error code {result}");
        }
        
        foreach (var window in windows)
        {
            if (window == null)
                throw new ArgumentNullException(nameof(windows), "Window cannot be null");
            _windows.Add(window);
        }
    }
    
    // ========================================================================
    // LIFECYCLE METHODS - Override these in your game
    // ========================================================================
    
    /// <summary>
    /// Helper class for subscribing to input events during initialization.
    /// This is passed to OnInitialize() to guide users to register subscriptions
    /// only during initialization, not during the game loop.
    /// 
    /// Subscriptions are automatically tracked and disposed when the application shuts down.
    /// Users do not need to manually track or dispose subscriptions.
    /// </summary>
    public sealed class InputEventSubscriptionHelper : IDisposable
    {
        private readonly GameApplication _application;
        private readonly List<InputSubscription> _subscriptions = new();
        
        internal InputEventSubscriptionHelper(GameApplication application)
        {
            _application = application;
        }
        
        /// <summary>
        /// Gets the input event bus for a specific window.
        /// Use this to subscribe to input events during OnInitialize().
        /// Subscriptions are automatically tracked and cleaned up on shutdown.
        /// </summary>
        /// <param name="window">The window to get events for</param>
        /// <returns>A tracked event bus wrapper that automatically manages subscriptions</returns>
        public TrackedInputEventBus ForWindow(Window window)
        {
            if (window == null)
                throw new ArgumentNullException(nameof(window));
            
            return new TrackedInputEventBus(window.Input.Events, _subscriptions);
        }
        
        /// <summary>
        /// Disposes all tracked subscriptions.
        /// Called automatically by GameApplication on shutdown.
        /// </summary>
        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }
            _subscriptions.Clear();
        }
    }
    
    /// <summary>
    /// Wrapper around InputEventBus that automatically tracks subscriptions.
    /// Subscriptions created through this wrapper are automatically disposed
    /// when the application shuts down.
    /// </summary>
    public sealed class TrackedInputEventBus
    {
        private readonly InputEventBus _eventBus;
        private readonly List<InputSubscription> _subscriptions;
        
        internal TrackedInputEventBus(InputEventBus eventBus, List<InputSubscription> subscriptions)
        {
            _eventBus = eventBus;
            _subscriptions = subscriptions;
        }
        
        /// <summary>
        /// Subscribes to an input event.
        /// The subscription is automatically tracked and will be disposed on application shutdown.
        /// You do not need to store or manually dispose the subscription.
        /// </summary>
        /// <param name="eventName">Event name: Use InputEventNames.OnKeyDown, InputEventNames.OnKeyPressed, etc.</param>
        /// <param name="keyCode">Key code to listen for (use Key.W, Key.Space, etc.)</param>
        /// <param name="callback">Callback to invoke when event occurs</param>
        /// <returns>Subscription token (automatically tracked - no need to store)</returns>
        public InputSubscription Subscribe(string eventName, uint keyCode, Action callback)
        {
            var subscription = _eventBus.Subscribe(eventName, keyCode, callback);
            _subscriptions.Add(subscription);
            return subscription;
        }
        
        /// <summary>
        /// Subscribes to an input event with a typed callback.
        /// The subscription is automatically tracked and will be disposed on application shutdown.
        /// </summary>
        public InputSubscription Subscribe<T>(string eventName, uint keyCode, Action<T> callback, T context)
        {
            var subscription = _eventBus.Subscribe(eventName, keyCode, callback, context);
            _subscriptions.Add(subscription);
            return subscription;
        }
    }
    
    /// <summary>
    /// Called once when the application starts.
    /// Windows are already created and available via the Windows property.
    /// Subscribe to input events using the provided events helper.
    /// </summary>
    /// <param name="events">Helper for subscribing to input events. Use events.ForWindow(window) to get the event bus for a window.</param>
    /// <example>
    /// <code>
    /// // In Program.cs:
    /// var window = new Window("My Game", 800, 600);
    /// using var app = new MyGame(window);
    /// app.Run();
    /// 
    /// // In MyGame.OnInitialize():
    /// protected override void OnInitialize(InputEventSubscriptionHelper events)
    /// {
    ///     // Windows are already available via Windows property
    ///     var mainWindow = Windows[0];
    ///     
    ///     // Subscribe to events using the helper - makes it clear this is initialization-only
    ///     var windowEvents = events.ForWindow(mainWindow);
    ///     windowEvents.Subscribe(InputEventNames.OnKeyPressed, Key.Space, () => {
    ///         // Handle input
    ///     });
    /// }
    /// </code>
    /// </example>
    protected virtual void OnInitialize(InputEventSubscriptionHelper events) { }
    
    /// <summary>
    /// Called every frame before frame updates to update game state based on input.
    /// Override to update state.isPaused, state.isStarted, etc. based on input actions.
    /// </summary>
    /// <param name="state">The current game state (can be modified)</param>
    protected virtual void OnUpdateState(GameState state) { }
    
    /// <summary>
    /// Called once when the application shuts down.
    /// Cleanup resources here.
    /// </summary>
    protected virtual void OnShutdown() { }
    
    // ========================================================================
    // WINDOW MANAGEMENT
    // ========================================================================
    
    /// <summary>
    /// Removes a window from the application and disposes it.
    /// Called automatically when a window requests to close.
    /// </summary>
    private void DestroyWindow(IWindow window)
    {
        System.Diagnostics.Debug.WriteLine($"[GameApplication] DestroyWindow: Removing window {window.Id}");
        _windows.Remove(window);
        window.Dispose();
        System.Diagnostics.Debug.WriteLine($"[GameApplication] DestroyWindow: Window {window.Id} disposed");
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
        
        // Run until Exit() is called OR all windows are closed
        // Note: HeadlessWindow instances never return false from PollEvents(),
        // so they will keep the loop running until Exit() is called
        while (_running && _windows.Count > 0)
        {
            // ================================================================
            // AAA Game Loop Structure (matching example document)
            // ================================================================
            
            // Phase 1: Calculate Delta Time
            var deltaTime = CalculateDeltaTime();
            
            // Phase 2: Poll Platform Events → Queue InputEvents
            // Collect windows to destroy (we don't modify _windows during iteration)
            var windowsToDestroy = new List<IWindow>();
            
            foreach (var window in _windows)
            {
                if (!window.PollEvents())
                {
                    // Window wants to close - mark for destruction
                    System.Diagnostics.Debug.WriteLine($"[GameApplication] Window {window.Id} requested close, marking for destruction");
                    windowsToDestroy.Add(window);
                }
            }
            
            // Destroy windows that want to close
            foreach (var window in windowsToDestroy)
            {
                DestroyWindow(window);
            }
            
            // Exit immediately if no windows remain
            // The while loop condition will also check this, but we break early to avoid unnecessary work
            if (_windows.Count == 0)
            {
                System.Diagnostics.Debug.WriteLine("[GameApplication] No windows remaining, setting _running = false and breaking loop");
                _running = false;
                break; // Exit the while loop immediately
            }
            
            // Phase 3: Process Deferred Events → Update InputManager state
            // Safe to iterate directly - windows are only removed in Phase 2, and we break if none remain
            foreach (var window in _windows)
            {
                window.Input.ProcessEvents();
            }
            
            // Phase 4: Distribute Input Events → Route to WindowFrames
            foreach (var window in _windows)
            {
                // Set deltaTime for input subscriptions
                window.Input.SetDeltaTime((float)deltaTime);
                
                // Route events to frames BEFORE distributing to subscriptions
                // This allows frames to handle events first, then subscriptions handle remaining events
                RouteEventsToFrames(window);
                
                // Distribute events to input subscriptions (with deltaTime available)
                window.Input.DistributeEvents();
            }
            
            // Phase 4.5: Update Game State → OnUpdateState(state)
            // Update state based on input before frame updates
            _state.DeltaTime = (float)deltaTime;
            _state.FrameNumber = _frameCounter++;
            _state.TotalTime += (float)deltaTime;
            OnUpdateState(_state);
            
            // Phase 5: Update Phase → Update all enabled frames
            foreach (var window in _windows)
            {
                foreach (var frame in window.Frames)
                {
                    frame.Update((float)deltaTime);
                }
            }
            
            // Phase 6: Render Phase → Render all visible frames
            foreach (var window in _windows)
            {
                unsafe
                {
                    var renderer = window.BeginFrame();
                    if (renderer != null)
                    {
                        // Render frames in z-order (lowest first = behind)
                        // Frames are already sorted by z-order ascending
                        foreach (var frame in window.Frames)
                        {
                            frame.Render(renderer);
                        }
                        
                        // Get context before disposing (dispose sets command_count)
                        var context = renderer.GetContext();
                        renderer.Dispose(); // Sets command_count in context
                        if (context != null)
                        {
                            unsafe
                            {
                                window.EndFrame((IntPtr)context, renderer);
                            }
                        }
                    }
                }
            }
            
            // Phase 7: End Frame → Clear frame-specific state
            foreach (var window in _windows)
            {
                window.Input.EndFrame();
            }
        }
        
        Console.WriteLine("[GameApplication] Exiting main loop, calling Shutdown()");
        System.Diagnostics.Debug.WriteLine("[GameApplication] Exiting main loop, calling Shutdown()");
        Shutdown();
        Console.WriteLine("[GameApplication] Shutdown() completed, Run() method ending");
        System.Diagnostics.Debug.WriteLine("[GameApplication] Shutdown() completed, Run() method ending");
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
        _eventsHelper = new InputEventSubscriptionHelper(this);
        OnInitialize(_eventsHelper);
    }
    /// <summary>
    /// Routes input events to WindowFrames based on mouse position and z-order.
    /// Events are routed to frames in z-order (highest first).
    /// Mouse events are only routed to frames that contain the mouse position.
    /// Keyboard events are routed to all enabled frames until one consumes it.
    /// </summary>
    private void RouteEventsToFrames(IWindow window)
    {
        var queuedEvents = window.Input.GetQueuedEvents();
        if (queuedEvents.Count == 0)
            return;
        
        foreach (var evt in queuedEvents)
        {
            // Debug: log wheel events (disabled)
            // if (evt.EventType == NativeMethods.EVENT_MOUSE_WHEEL)
            // {
            //     var wheel = evt.MouseWheel;
            //     System.Console.WriteLine($"[GameApplication.RouteEventsToFrames] Routing wheel event: DeltaX={wheel.DeltaX}, DeltaY={wheel.DeltaY}");
            // }
            
            var mousePos = GetMousePositionFromEvent(evt, window);
            
            // Special handling for mouse wheel events: if position is unavailable or (0,0),
            // try to route to frames that might want to handle it (e.g., scrollable content)
            bool isWheelEvent = evt.EventType == NativeMethods.EVENT_MOUSE_WHEEL;
            bool usePositionRouting = mousePos.HasValue && (mousePos.Value.X != 0 || mousePos.Value.Y != 0);
            
            // Route to frames in z-order (highest first)
            // Iterate in reverse since frames are sorted ascending for rendering
            bool eventConsumed = false;
            foreach (var frame in window.Frames.Reverse())
            {
                if (!frame.Enabled)
                    continue;
                
                // For mouse events with valid position, only route to frames that contain the mouse
                // For wheel events without valid position, route to all frames (let them decide)
                if (usePositionRouting && mousePos.HasValue)
                {
                    if (!frame.Bounds.Contains(mousePos.Value))
                        continue;
                    
                    // Transform window coordinates to frame-local coordinates
                    var localPos = frame.WindowToLocal(mousePos.Value);
                    // TODO: Create a local-coordinate version of the event for the frame
                    // For now, frames receive window coordinates and must transform themselves
                }
                else if (isWheelEvent && !usePositionRouting)
                {
                    // For wheel events without position, still check if mouse is over frame
                    // using current MousePosition (might be stale, but better than nothing)
                    var currentMousePos = window.Input.MousePosition;
                    if (currentMousePos.X != 0 || currentMousePos.Y != 0)
                    {
                        if (!frame.Bounds.Contains(currentMousePos))
                            continue;
                    }
                    // If MousePosition is also (0,0), route to all frames and let them decide
                }
                else if (!isWheelEvent && !mousePos.HasValue)
                {
                    // For non-mouse events without position (e.g., keyboard), route to all frames
                    // (already handled by the logic above, but explicit for clarity)
                }
                
                // Route event to frame
                var result = frame.RouteEvent(evt);
                if (result == EventResult.Consumed)
                {
                    eventConsumed = true;
                    break; // Stop propagation
                }
            }
            
            // Debug: log if wheel event wasn't consumed (disabled)
            // if (isWheelEvent && !eventConsumed)
            // {
            //     System.Console.WriteLine($"[GameApplication] Wheel event not consumed. MousePos: {mousePos}, CurrentMousePos: {window.Input.MousePosition}");
            // }
        }
    }
    
    /// <summary>
    /// Extracts mouse position from an input event, if applicable.
    /// For events without position (like mouse wheel), uses the current mouse position from InputManager.
    /// </summary>
    private Vector2? GetMousePositionFromEvent(Input.InputEvent evt, IWindow window)
    {
        switch (evt.EventType)
        {
            case NativeMethods.EVENT_MOUSE_BUTTON:
                return new Vector2(evt.MouseButton.X, evt.MouseButton.Y);
            case NativeMethods.EVENT_MOUSE_MOTION:
                return new Vector2(evt.MouseMotion.X, evt.MouseMotion.Y);
            case NativeMethods.EVENT_MOUSE_WHEEL:
                // Mouse wheel events don't have position, use current mouse position as fallback
                return window.Input.MousePosition;
            default:
                return null;
        }
    }
    
    private void Shutdown()
    {
        System.Diagnostics.Debug.WriteLine($"[GameApplication] Shutdown() called, windows remaining: {_windows.Count}");
        OnShutdown();
        
        // Dispose all tracked input subscriptions automatically
        _eventsHelper?.Dispose();
        _eventsHelper = null;
        
        foreach (var window in _windows.ToArray())
        {
            System.Diagnostics.Debug.WriteLine($"[GameApplication] Disposing window {window.Id} in Shutdown()");
            window.Dispose();
        }
        
        _windows.Clear();
        System.Diagnostics.Debug.WriteLine("[GameApplication] Shutdown() completed, all windows disposed");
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
        
        // Only shutdown graphics engine if it was initialized (i.e., we had windows)
        if (_windows.Count > 0)
        {
            NativeMethods.engine_shutdown();
        }
        _disposed = true;
        GC.SuppressFinalize(this);
    }
    
    // ========================================================================
    // FLUENT API BUILDER
    // ========================================================================
    
    /// <summary>
    /// Builder for creating and configuring a GameApplication with a fluent API.
    /// </summary>
    /// <example>
    /// <code>
    /// var app = GameApplication.Create();
    /// app.AddWindow("My Game", 1200, 800)
    ///     .AddFrame(new MyGameFrame(), WindowFrameBounds.FullWindow());
    /// app.Run();
    /// </code>
    /// </example>
    public sealed class Builder
    {
        private readonly List<IWindow> _windows = new();
        
        internal Builder() { }
        
        /// <summary>
        /// Creates a new builder instance for fluent application creation.
        /// </summary>
        public static Builder Create()
        {
            return new Builder();
        }
        
        /// <summary>
        /// Adds a window to the application and returns a window builder for configuring frames.
        /// </summary>
        /// <param name="title">Window title</param>
        /// <param name="width">Window width in pixels</param>
        /// <param name="height">Window height in pixels</param>
        /// <param name="resizable">Whether the window can be resized (default: true)</param>
        /// <param name="vsync">Whether to enable VSync (default: true)</param>
        /// <returns>A window builder for adding frames to this window</returns>
        public WindowBuilder AddWindow(string title, int width, int height, bool resizable = true, bool vsync = true)
        {
            var window = new Window(title, width, height, resizable, vsync);
            _windows.Add(window);
            return new WindowBuilder(this, window);
        }
        
        /// <summary>
        /// Adds a headless window to the application and returns a window builder for configuring frames.
        /// Use this for headless applications that don't need a visible window.
        /// </summary>
        /// <param name="width">Virtual width in pixels (default: 1920)</param>
        /// <param name="height">Virtual height in pixels (default: 1080)</param>
        /// <returns>A window builder for adding frames to this window</returns>
        public WindowBuilder AddHeadlessWindow(int width = 1920, int height = 1080)
        {
            var window = new HeadlessWindow(width, height);
            _windows.Add(window);
            return new WindowBuilder(this, window);
        }
        
        /// <summary>
        /// Creates the GameApplication with all configured windows and frames, then runs it.
        /// The application will run until Exit() is called or all windows are closed.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown if no windows have been added</exception>
        public void Run()
        {
            if (_windows.Count == 0)
            {
                throw new InvalidOperationException(
                    "Cannot run application: at least one window is required. Call AddWindow() first.");
            }
            
            using var app = new GameApplication(_windows.ToArray());
            app.Run();
        }
        
        /// <summary>
        /// Creates the GameApplication with all configured windows and frames.
        /// Use this if you need to customize the application before running.
        /// </summary>
        /// <returns>The created GameApplication instance</returns>
        /// <exception cref="InvalidOperationException">Thrown if no windows have been added</exception>
        public GameApplication Build()
        {
            if (_windows.Count == 0)
            {
                throw new InvalidOperationException(
                    "Cannot build application: at least one window is required. Call AddWindow() first.");
            }
            
            return new GameApplication(_windows.ToArray());
        }
    }
    
    /// <summary>
    /// Builder for configuring a single window with frames.
    /// Returned by Builder.AddWindow() to allow adding frames to that specific window.
    /// </summary>
    /// <example>
    /// <code>
    /// // Generic version (frame must have parameterless constructor):
    /// app.AddWindow("Game", 1200, 800)
    ///     .AddFrame&lt;GameFrame&gt;(WindowDefaultBounds.FullWindow);
    /// 
    /// // Instance version (for frames that need constructor parameters):
    /// app.AddWindow("Game", 1200, 800)
    ///     .AddFrame(new GameFrame("custom-id"), WindowDefaultBounds.FullWindow);
    /// 
    /// // Using function for custom bounds:
    /// app.AddWindow("Game", 1200, 800)
    ///     .AddFrame&lt;GameFrame&gt;(WindowFrameBounds.Centered(800, 600));
    /// </code>
    /// </example>
    public sealed class WindowBuilder
    {
        private readonly Builder _appBuilder;
        private readonly IWindow _window;
        
        internal WindowBuilder(Builder appBuilder, IWindow window)
        {
            _appBuilder = appBuilder;
            _window = window;
        }
        
        /// <summary>
        /// Adds a frame to this window using a default bounds pattern.
        /// The frame type must have a parameterless constructor.
        /// Returns the window builder for method chaining to add more frames.
        /// </summary>
        /// <typeparam name="T">The frame type to instantiate and add</typeparam>
        /// <param name="bounds">Default bounds pattern to use</param>
        /// <returns>The window builder instance for method chaining</returns>
        public WindowBuilder AddFrame<T>(WindowDefaultBounds bounds) where T : WindowFrame, new()
        {
            var frame = new T();
            var getBounds = GetBoundsFromEnum(bounds);
            _window.AddFrame(frame, getBounds);
            return this;
        }
        
        /// <summary>
        /// Adds a frame to this window with a custom bounds function.
        /// The frame type must have a parameterless constructor.
        /// Returns the window builder for method chaining to add more frames.
        /// </summary>
        /// <typeparam name="T">The frame type to instantiate and add</typeparam>
        /// <param name="getBounds">Function that calculates the frame's bounds based on window dimensions</param>
        /// <returns>The window builder instance for method chaining</returns>
        public WindowBuilder AddFrame<T>(Func<float, float, Rectangle> getBounds) where T : WindowFrame, new()
        {
            var frame = new T();
            _window.AddFrame(frame, getBounds);
            return this;
        }
        
        /// <summary>
        /// Adds a frame to this window using a default bounds pattern.
        /// Returns the window builder for method chaining to add more frames.
        /// </summary>
        /// <param name="frame">The frame to add</param>
        /// <param name="bounds">Default bounds pattern to use</param>
        /// <returns>The window builder instance for method chaining</returns>
        public WindowBuilder AddFrame(WindowFrame frame, WindowDefaultBounds bounds)
        {
            var getBounds = GetBoundsFromEnum(bounds);
            _window.AddFrame(frame, getBounds);
            return this;
        }
        
        /// <summary>
        /// Adds a frame to this window with a custom bounds function.
        /// Returns the window builder for method chaining to add more frames.
        /// </summary>
        /// <param name="frame">The frame to add</param>
        /// <param name="getBounds">Function that calculates the frame's bounds based on window dimensions</param>
        /// <returns>The window builder instance for method chaining</returns>
        public WindowBuilder AddFrame(WindowFrame frame, Func<float, float, Rectangle> getBounds)
        {
            _window.AddFrame(frame, getBounds);
            return this;
        }
        
        /// <summary>
        /// Maps a WindowDefaultBounds enum value to its corresponding bounds function.
        /// </summary>
        private static Func<float, float, Rectangle> GetBoundsFromEnum(WindowDefaultBounds bounds)
        {
            return bounds switch
            {
                WindowDefaultBounds.FullWindow => WindowFrameBounds.FullWindow(),
                _ => throw new ArgumentException($"Unknown bounds pattern: {bounds}", nameof(bounds))
            };
        }
        
        /// <summary>
        /// Returns to the application builder to add more windows or run the application.
        /// </summary>
        /// <returns>The application builder instance</returns>
        public Builder Then()
        {
            return _appBuilder;
        }
        
        /// <summary>
        /// Creates the GameApplication with all configured windows and frames, then runs it.
        /// The application will run until Exit() is called or all windows are closed.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown if no windows have been added</exception>
        public void Run()
        {
            _appBuilder.Run();
        }
        
        /// <summary>
        /// Creates the GameApplication with all configured windows and frames.
        /// Use this if you need to customize the application before running.
        /// </summary>
        /// <returns>The created GameApplication instance</returns>
        /// <exception cref="InvalidOperationException">Thrown if no windows have been added</exception>
        public GameApplication Build()
        {
            return _appBuilder.Build();
        }
    }
}

