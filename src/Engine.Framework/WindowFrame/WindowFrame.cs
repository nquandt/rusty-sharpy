using System;
using System.Collections.Generic;
using Engine.Framework.Math;
using Engine.Framework.Input;

namespace Engine.Framework.Frames;

/// <summary>
/// Helper class for WindowFrames to subscribe to input events.
/// Subscriptions are automatically tracked and disposed when the frame is detached.
/// </summary>
public sealed class FrameInputEventBus
{
    private readonly InputEventBus _eventBus;
    private readonly List<InputSubscription> _subscriptions = new();
    
    internal FrameInputEventBus(InputEventBus eventBus)
    {
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
    }
    
    /// <summary>
    /// Subscribes to an input event.
    /// The subscription is automatically tracked and will be disposed when the frame is detached.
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
    /// Subscribes to an input event with a callback that receives deltaTime.
    /// Use this for continuous movement or time-based actions.
    /// </summary>
    public InputSubscription Subscribe(string eventName, uint keyCode, Action<float> callback)
    {
        var subscription = _eventBus.Subscribe(eventName, keyCode, callback);
        _subscriptions.Add(subscription);
        return subscription;
    }
    
    /// <summary>
    /// Subscribes to an input event with a typed callback.
    /// </summary>
    public InputSubscription Subscribe<T>(string eventName, uint keyCode, Action<T> callback, T context)
    {
        var subscription = _eventBus.Subscribe(eventName, keyCode, callback, context);
        _subscriptions.Add(subscription);
        return subscription;
    }
    
    /// <summary>
    /// Disposes all tracked subscriptions.
    /// Called automatically when the frame is detached.
    /// </summary>
    internal void Dispose()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }
        _subscriptions.Clear();
    }
}

/// <summary>
/// Base class for all window frames.
/// A WindowFrame is a bounded rectangular region within a Window that:
/// - Has its own local coordinate system
/// - Receives OnUpdate and OnRender callbacks each frame
/// - Handles input events with consume/passthrough semantics
/// - Can be shown/hidden and enabled/disabled independently
/// - Has explicit z-order for layering
/// </summary>
public abstract class WindowFrame
{
    private IWindow? _window;
    private Rectangle _bounds;
    private Func<float, float, Rectangle>? _boundsFunction;
    private bool _visible = true;
    private bool _enabled = true;
    private int _zOrder = 0;
    private FrameInputEventBus? _inputEvents;
    
    /// <summary>
    /// Gets or sets the unique identifier for this frame.
    /// </summary>
    public string Id { get; set; }
    
    /// <summary>
    /// Gets the window this frame is attached to, or null if not attached.
    /// 
    /// ⚠️ ANTI-PATTERN WARNING: Do NOT use Window.Width or Window.Height from within a frame.
    /// Frames operate in their own local coordinate system. Always use:
    /// - Width / Height properties (frame-local dimensions)
    /// - Size property (frame-local size as Vector2)
    /// - Bounds property (frame-local rectangle)
    /// - DeltaTime property (frame timing)
    /// 
    /// Window is only exposed for advanced edge cases (e.g., accessing Input.DeltaTime,
    /// which is now available via the DeltaTime property). If you find yourself needing
    /// Window.Width/Height, you're likely making a coordinate system mistake.
    /// </summary>
    public IWindow? Window => _window;
    
    /// <summary>
    /// Gets the width of this frame in frame-local coordinates.
    /// This is the same as Bounds.Width but more convenient.
    /// </summary>
    public float Width => _bounds.Width;
    
    /// <summary>
    /// Gets the height of this frame in frame-local coordinates.
    /// This is the same as Bounds.Height but more convenient.
    /// </summary>
    public float Height => _bounds.Height;
    
    /// <summary>
    /// Gets the size of this frame as a Vector2 (Width, Height) in frame-local coordinates.
    /// </summary>
    public Vector2 Size => new Vector2(_bounds.Width, _bounds.Height);
    
    /// <summary>
    /// Gets the current frame's delta time (time since last frame in seconds).
    /// Only available when the frame is attached to a window.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if frame is not attached to a window</exception>
    public float DeltaTime
    {
        get
        {
            if (_window == null)
                throw new InvalidOperationException("Cannot access DeltaTime when frame is not attached to a window.");
            return _window.Input.DeltaTime;
        }
    }
    
    
    /// <summary>
    /// Gets the current bounds of this frame in window coordinates.
    /// </summary>
    public Rectangle Bounds => _bounds;
    
    /// <summary>
    /// Gets or sets the function that calculates bounds based on window dimensions.
    /// Called when frame is attached or window is resized.
    /// </summary>
    public Func<float, float, Rectangle>? GetBounds
    {
        get => _boundsFunction;
        set
        {
            _boundsFunction = value;
            if (_window != null && value != null)
            {
                // Recalculate bounds immediately
                var windowSize = GetWindowSize();
                _bounds = value(windowSize.X, windowSize.Y);
            }
        }
    }
    
    /// <summary>
    /// Gets or sets whether this frame is visible.
    /// When false, OnRender() is not called, but OnUpdate() still runs if Enabled=true.
    /// </summary>
    public bool Visible
    {
        get => _visible;
        set => _visible = value;
    }
    
    /// <summary>
    /// Gets or sets whether this frame is enabled.
    /// When false, OnUpdate() and HandleEvent() are not called.
    /// </summary>
    public bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }
    
    /// <summary>
    /// Gets or sets the z-order of this frame.
    /// Lower values render first (appear behind).
    /// Higher values receive input first.
    /// Changing this value automatically re-sorts the window's frame list.
    /// </summary>
    public int ZOrder
    {
        get => _zOrder;
        set
        {
            if (_zOrder != value)
            {
                _zOrder = value;
                // Re-sort frames in the window when z-order changes
                _window?.ResortFrames();
            }
        }
    }
    
    /// <summary>
    /// Creates a new WindowFrame with the specified ID.
    /// </summary>
    protected WindowFrame(string id)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
    }
    
    // ========================================================================
    // LIFECYCLE HOOKS - Override these in derived classes
    // ========================================================================
    
    /// <summary>
    /// Called when this frame is attached to a window.
    /// Window property is now set, and bounds have been calculated.
    /// Override to load resources, initialize state, and subscribe to input events.
    /// 
    /// Note: You do not need to call base.OnAttach() - the base implementation is empty.
    /// </summary>
    /// <param name="events">Event subscriber for registering input event subscriptions. Subscriptions are automatically disposed when the frame is detached.</param>
    protected virtual void OnAttach(FrameInputEventBus events) { }
    
    /// <summary>
    /// Called when this frame is detached from a window.
    /// Override to release resources and cleanup.
    /// </summary>
    protected virtual void OnDetach() { }
    
    /// <summary>
    /// Called when the window is resized and bounds change.
    /// Override to recalculate layouts or adjust rendering.
    /// </summary>
    /// <param name="oldBounds">Previous bounds</param>
    /// <param name="newBounds">New bounds</param>
    protected virtual void OnResize(Rectangle oldBounds, Rectangle newBounds) { }
    
    /// <summary>
    /// Called every frame if Enabled=true.
    /// Override to implement frame logic and state updates.
    /// 
    /// Use Width, Height, or Size properties for frame dimensions.
    /// All coordinates and sizes should be frame-local, not window coordinates.
    /// </summary>
    /// <param name="deltaTime">Time since last frame in seconds</param>
    protected virtual void OnUpdate(float deltaTime) { }
    
    /// <summary>
    /// Called every frame if Visible=true.
    /// Override to implement rendering.
    /// 
    /// IMPORTANT: All coordinates are frame-local. Use Width, Height, or Size properties
    /// to get frame dimensions. Never use Window.Width/Height - frames don't need window coordinates.
    /// (0, 0) is the top-left corner of the frame.
    /// </summary>
    /// <param name="renderer">The renderer for drawing commands</param>
    protected virtual void OnRender(Renderer renderer) { }
    
    /// <summary>
    /// Internal method called by Window to update this frame.
    /// Only updates if frame is attached to a window and enabled.
    /// </summary>
    internal void Update(float deltaTime)
    {
        if (_window == null || !Enabled)
            return;
        
        OnUpdate(deltaTime);
    }
    
    /// <summary>
    /// Internal method called by Window to render this frame.
    /// Only renders if frame is attached to a window and visible.
    /// </summary>
    internal void Render(Renderer renderer)
    {
        if (_window == null || !Visible)
            return;
        
        OnRender(renderer);
    }
    
    /// <summary>
    /// Called when an input event occurs within this frame's bounds.
    /// Override to handle input events.
    /// 
    /// WARNING: Mouse event coordinates are currently in window space (this is a known limitation).
    /// Use WindowToLocal() to convert to frame-local coordinates if handling mouse events.
    /// Prefer using InputEvents subscriptions instead, which don't require coordinate conversion.
    /// 
    /// Keyboard events don't have position and are routed to all enabled frames until one consumes.
    /// </summary>
    /// <param name="evt">The input event (mouse coordinates are in window space, not local)</param>
    /// <returns>EventResult.Consumed to stop propagation, EventResult.PassThrough to continue</returns>
    protected virtual EventResult HandleEvent(Input.InputEvent evt)
    {
        return EventResult.PassThrough;
    }
    
    /// <summary>
    /// Internal method called by Window to route events to this frame.
    /// </summary>
    internal EventResult RouteEvent(Input.InputEvent evt)
    {
        if (!Enabled)
            return EventResult.PassThrough;
        
        return HandleEvent(evt);
    }
    
    // ========================================================================
    // INTERNAL METHODS - Called by Window
    // ========================================================================
    
    /// <summary>
    /// Attaches this frame to a window.
    /// </summary>
    internal void Attach(IWindow window, Func<float, float, Rectangle>? boundsFunction)
    {
        if (_window != null)
        {
            throw new InvalidOperationException($"Frame '{Id}' is already attached to a window");
        }
        
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _boundsFunction = boundsFunction;
        
        // Calculate initial bounds
        if (_boundsFunction != null)
        {
            var windowSize = GetWindowSize();
            _bounds = _boundsFunction(windowSize.X, windowSize.Y);
        }
        else
        {
            // Default to full window if no bounds function provided
            var windowSize = GetWindowSize();
            _bounds = new Rectangle(0, 0, windowSize.X, windowSize.Y);
        }
        
        // Create event bus for this frame and pass it to OnAttach
        _inputEvents = new FrameInputEventBus(_window.Input.Events);
        OnAttach(_inputEvents);
    }
    
    /// <summary>
    /// Detaches this frame from its window.
    /// </summary>
    internal void Detach()
    {
        if (_window == null)
        {
            return;
        }
        
        // Dispose all input subscriptions before detaching
        _inputEvents?.Dispose();
        _inputEvents = null;
        
        OnDetach();
        _window = null;
        _boundsFunction = null;
    }
    
    /// <summary>
    /// Updates bounds when window is resized.
    /// </summary>
    internal void UpdateBounds(float windowWidth, float windowHeight)
    {
        if (_boundsFunction == null)
        {
            return;
        }
        
        var oldBounds = _bounds;
        _bounds = _boundsFunction(windowWidth, windowHeight);
        
        if (oldBounds != _bounds)
        {
            OnResize(oldBounds, _bounds);
        }
    }
    
    /// <summary>
    /// Converts window coordinates to local frame coordinates.
    /// </summary>
    internal Vector2 WindowToLocal(Vector2 windowPos)
    {
        return new Vector2(windowPos.X - _bounds.X, windowPos.Y - _bounds.Y);
    }
    
    /// <summary>
    /// Gets the current window size.
    /// </summary>
    private Vector2 GetWindowSize()
    {
        if (_window == null)
        {
            return Vector2.Zero;
        }
        
        return new Vector2(_window.Width, _window.Height);
    }
}

