using System;
using System.Collections.Generic;
using Engine.Framework.Native;
using Engine.Framework.Math;
using Native = Engine.Framework.Native;

namespace Engine.Framework.Input;

/// <summary>
/// Manages input state and processes input events.
/// Matches the specification in specs/11-input-system.md.
/// </summary>
public class InputManager
{
    private readonly IWindow _window;
    private readonly HashSet<uint> _keysDown = new();
    private readonly HashSet<uint> _keysPressed = new();
    private readonly List<InputEvent> _eventQueue = new();
    private readonly List<IInputListener> _listeners = new();
    private Action<InputEvent>? _onInputCallback;
    private InputEventBus? _eventBus;
    private readonly HashSet<uint> _keysDownLastFrame = new();
    private float _currentDeltaTime;
    
    /// <summary>
    /// Gets the current mouse position.
    /// </summary>
    public Vector2 MousePosition { get; private set; }
    
    /// <summary>
    /// Gets the current frame's delta time.
    /// Set by GameApplication before DistributeEvents().
    /// </summary>
    public float DeltaTime => _currentDeltaTime;
    
    /// <summary>
    /// Gets the collection of keys currently held down.
    /// </summary>
    public IReadOnlySet<uint> KeysDown => _keysDown;
    
    /// <summary>
    /// Gets the collection of keys pressed this frame.
    /// </summary>
    public IReadOnlySet<uint> KeysPressed => _keysPressed;
    
    /// <summary>
    /// Gets the input event bus for subscribing to input events.
    /// </summary>
    public InputEventBus Events
    {
        get
        {
            if (_eventBus == null)
            {
                _eventBus = new InputEventBus(this);
            }
            return _eventBus;
        }
    }
    
    internal InputManager(IWindow window)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
    }
    
    /// <summary>
    /// Processes queued input events from the window.
    /// Should be called each frame before Update().
    /// </summary>
    internal void ProcessEvents()
    {
        // Clear pressed keys from last frame
        _keysPressed.Clear();
        
        // Retrieve events from the window (window is responsible for its event source)
        var events = _window.RetrieveEvents();
        
        // Process each event
        foreach (var evt in events)
        {
            ProcessEvent(evt.ToNative());
        }
    }
    
    /// <summary>
    /// Processes a single input event and updates state.
    /// </summary>
    internal void ProcessEvent(Native.InputEvent evt)
    {
        switch (evt.event_type)
        {
            case NativeMethods.EVENT_KEY:
                HandleKeyEvent(evt.data.key);
                break;
            case NativeMethods.EVENT_MOUSE_BUTTON:
                HandleMouseButtonEvent(evt.data.mouse_button);
                break;
            case NativeMethods.EVENT_MOUSE_MOTION:
                HandleMouseMotionEvent(evt.data.mouse_motion);
                break;
            case NativeMethods.EVENT_MOUSE_WHEEL:
                // Debug output disabled
                // {
                //     var wheel = evt.data.mouse_wheel;
                //     System.Console.WriteLine($"[InputManager.ProcessEvent] Processing wheel event: DeltaX={wheel.delta_x}, DeltaY={wheel.delta_y}");
                // }
                HandleMouseWheelEvent(evt.data.mouse_wheel);
                break;
            case NativeMethods.EVENT_WINDOW:
                HandleWindowEvent(evt.data.window);
                break;
        }
        
        // Queue event for distribution (wrap in public type)
        _eventQueue.Add(new InputEvent(evt));
    }
    
    /// <summary>
    /// Sets the current frame's delta time.
    /// Called by GameApplication before DistributeEvents().
    /// </summary>
    internal void SetDeltaTime(float deltaTime)
    {
        _currentDeltaTime = deltaTime;
    }
    
    /// <summary>
    /// Distributes queued events to registered listeners and callback.
    /// Should be called after ProcessEvents().
    /// </summary>
    internal void DistributeEvents()
    {
        foreach (var evt in _eventQueue)
        {
            // Call callback if set
            _onInputCallback?.Invoke(evt);
            
            // Notify registered listeners
            foreach (var listener in _listeners)
            {
                listener.OnInput(evt);
            }
        }
        
        // Process event bus subscriptions (with deltaTime available)
        _eventBus?.ProcessEvents(_currentDeltaTime);
        
        // Update last frame's keys for release detection
        _keysDownLastFrame.Clear();
        foreach (var key in _keysDown)
        {
            _keysDownLastFrame.Add(key);
        }
        
        _eventQueue.Clear();
    }
    
    /// <summary>
    /// Sets a callback to be invoked for each input event.
    /// Internal use only.
    /// </summary>
    internal void SetInputCallback(Action<InputEvent>? callback)
    {
        _onInputCallback = callback;
    }
    
    /// <summary>
    /// Gets the queued events without clearing them.
    /// Used for iteration without distribution.
    /// </summary>
    internal IReadOnlyList<InputEvent> GetQueuedEvents()
    {
        return _eventQueue;
    }
    
    /// <summary>
    /// Injects an input event programmatically.
    /// Useful for testing, automation, and headless window simulation.
    /// The event will be processed and distributed through the normal event pipeline.
    /// </summary>
    /// <param name="evt">The event to inject</param>
    public void InjectEvent(InputEvent evt)
    {
        ProcessEvent(evt.ToNative());
    }
    
    /// <summary>
    /// Injects multiple input events programmatically.
    /// Useful for testing, automation, and headless window simulation.
    /// Events will be processed and distributed through the normal event pipeline.
    /// </summary>
    /// <param name="events">The events to inject</param>
    public void InjectEvents(System.Collections.Generic.IEnumerable<InputEvent> events)
    {
        foreach (var evt in events)
        {
            ProcessEvent(evt.ToNative());
        }
    }
    
    /// <summary>
    /// Registers an input listener to receive input events.
    /// </summary>
    public void RegisterListener(IInputListener listener)
    {
        if (listener == null)
            throw new ArgumentNullException(nameof(listener));
        
        if (!_listeners.Contains(listener))
        {
            _listeners.Add(listener);
        }
    }
    
    /// <summary>
    /// Unregisters an input listener.
    /// </summary>
    public void UnregisterListener(IInputListener listener)
    {
        _listeners.Remove(listener);
    }
    
    /// <summary>
    /// Checks if a key is currently held down.
    /// </summary>
    public bool IsKeyDown(uint keyCode)
    {
        return _keysDown.Contains(keyCode);
    }
    
    /// <summary>
    /// Checks if a key was pressed this frame (not held).
    /// </summary>
    public bool IsKeyPressed(uint keyCode)
    {
        return _keysPressed.Contains(keyCode);
    }
    
    /// <summary>
    /// Gets the keys that were down last frame (for release detection).
    /// </summary>
    internal IReadOnlySet<uint> KeysDownLastFrame => _keysDownLastFrame;
    
    /// <summary>
    /// Clears input state. Called at end of frame.
    /// </summary>
    internal void EndFrame()
    {
        _keysPressed.Clear();
    }
    
    private void HandleKeyEvent(Native.KeyEvent keyEvent)
    {
        var keyCode = keyEvent.key_code;
        var pressed = keyEvent.pressed != 0;
        
        if (pressed)
        {
            // Key was just pressed
            if (!_keysDown.Contains(keyCode))
            {
                _keysDown.Add(keyCode);
                _keysPressed.Add(keyCode);
            }
        }
        else
        {
            // Key was released
            _keysDown.Remove(keyCode);
        }
    }
    
    private void HandleMouseButtonEvent(Native.MouseButtonEvent mouseEvent)
    {
        // Update mouse position
        MousePosition = new Vector2(mouseEvent.x, mouseEvent.y);
        
        // TODO: Track mouse button state
    }
    
    private void HandleMouseMotionEvent(Native.MouseMotionEvent motionEvent)
    {
        // Update mouse position
        MousePosition = new Vector2(motionEvent.x, motionEvent.y);
    }
    
    private void HandleMouseWheelEvent(Native.MouseWheelEvent wheelEvent)
    {
        // TODO: Handle mouse wheel events
    }
    
    private void HandleWindowEvent(Native.WindowEventData windowEvent)
    {
        // TODO: Handle window events (resize, focus, etc.)
    }
}

/// <summary>
/// Interface for objects that receive input events.
/// </summary>
public interface IInputListener
{
    /// <summary>
    /// Called when an input event occurs.
    /// </summary>
    void OnInput(InputEvent evt);
}

