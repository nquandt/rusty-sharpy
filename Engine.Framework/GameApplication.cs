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
    private InputEventSubscriptionHelper? _eventsHelper;
    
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
    protected GameApplication(params Window[] windows)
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
    /// Removes a window from the application and disposes it.
    /// Called automatically when a window requests to close.
    /// </summary>
    private void DestroyWindow(Window window)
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
        _eventsHelper = new InputEventSubscriptionHelper(this);
        OnInitialize(_eventsHelper);
    }
    
    private void Update(double deltaTime)
    {
        OnUpdate((float)deltaTime);
    }
    
    private void Shutdown()
    {
        OnShutdown();
        
        // Dispose all tracked input subscriptions automatically
        _eventsHelper?.Dispose();
        _eventsHelper = null;
        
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

