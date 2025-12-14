using System;
using Engine.Framework.Native;

namespace Engine.Framework.Input;

/// <summary>
/// Represents an input event (keyboard, mouse, etc.).
/// Public wrapper around the internal native InputEvent type.
/// </summary>
public struct InputEvent
{
    private readonly Native.InputEvent _nativeEvent;
    
    /// <summary>
    /// Gets the event type (EVENT_KEY, EVENT_MOUSE_BUTTON, etc.).
    /// </summary>
    public uint EventType => _nativeEvent.event_type;
    
    /// <summary>
    /// Gets the key event data (valid when EventType == EVENT_KEY).
    /// </summary>
    public KeyEvent Key => new KeyEvent(_nativeEvent.data.key);
    
    /// <summary>
    /// Gets the mouse button event data (valid when EventType == EVENT_MOUSE_BUTTON).
    /// </summary>
    public MouseButtonEvent MouseButton => new MouseButtonEvent(_nativeEvent.data.mouse_button);
    
    /// <summary>
    /// Gets the mouse motion event data (valid when EventType == EVENT_MOUSE_MOTION).
    /// </summary>
    public MouseMotionEvent MouseMotion => new MouseMotionEvent(_nativeEvent.data.mouse_motion);
    
    /// <summary>
    /// Gets the mouse wheel event data (valid when EventType == EVENT_MOUSE_WHEEL).
    /// </summary>
    public MouseWheelEvent MouseWheel => new MouseWheelEvent(_nativeEvent.data.mouse_wheel);
    
    /// <summary>
    /// Gets the window event data (valid when EventType == EVENT_WINDOW).
    /// </summary>
    public WindowEventData Window => new WindowEventData(_nativeEvent.data.window);
    
    internal InputEvent(Native.InputEvent nativeEvent)
    {
        _nativeEvent = nativeEvent;
    }
    
    internal Native.InputEvent ToNative() => _nativeEvent;
}

/// <summary>
/// Represents a keyboard key event.
/// </summary>
public struct KeyEvent
{
    private readonly Native.KeyEvent _native;
    
    /// <summary>
    /// Gets the key code (scan code or logical key code).
    /// </summary>
    public uint KeyCode => _native.key_code;
    
    /// <summary>
    /// Gets the physical scan code from keyboard.
    /// </summary>
    public uint ScanCode => _native.scan_code;
    
    /// <summary>
    /// Gets whether the key is pressed (true) or released (false).
    /// </summary>
    public bool Pressed => _native.pressed != 0;
    
    /// <summary>
    /// Gets whether this is a key repeat event (true) or initial press (false).
    /// </summary>
    public bool Repeat => _native.repeat != 0;
    
    internal KeyEvent(Native.KeyEvent native)
    {
        _native = native;
    }
}

/// <summary>
/// Represents a mouse button event.
/// </summary>
public struct MouseButtonEvent
{
    private readonly Native.MouseButtonEvent _native;
    
    /// <summary>
    /// Gets the button ID (0=left, 1=right, 2=middle, etc.).
    /// </summary>
    public uint Button => _native.button;
    
    /// <summary>
    /// Gets whether the button is pressed (true) or released (false).
    /// </summary>
    public bool Pressed => _native.pressed != 0;
    
    /// <summary>
    /// Gets the X position in window coordinates.
    /// </summary>
    public float X => _native.x;
    
    /// <summary>
    /// Gets the Y position in window coordinates.
    /// </summary>
    public float Y => _native.y;
    
    internal MouseButtonEvent(Native.MouseButtonEvent native)
    {
        _native = native;
    }
}

/// <summary>
/// Represents a mouse motion event.
/// </summary>
public struct MouseMotionEvent
{
    private readonly Native.MouseMotionEvent _native;
    
    /// <summary>
    /// Gets the X position in window coordinates.
    /// </summary>
    public float X => _native.x;
    
    /// <summary>
    /// Gets the Y position in window coordinates.
    /// </summary>
    public float Y => _native.y;
    
    /// <summary>
    /// Gets the X delta (movement since last event).
    /// </summary>
    public float DeltaX => _native.delta_x;
    
    /// <summary>
    /// Gets the Y delta (movement since last event).
    /// </summary>
    public float DeltaY => _native.delta_y;
    
    internal MouseMotionEvent(Native.MouseMotionEvent native)
    {
        _native = native;
    }
}

/// <summary>
/// Represents a mouse wheel event.
/// </summary>
public struct MouseWheelEvent
{
    private readonly Native.MouseWheelEvent _native;
    
    /// <summary>
    /// Gets the X scroll delta.
    /// </summary>
    public float DeltaX => _native.delta_x;
    
    /// <summary>
    /// Gets the Y scroll delta.
    /// </summary>
    public float DeltaY => _native.delta_y;
    
    internal MouseWheelEvent(Native.MouseWheelEvent native)
    {
        _native = native;
    }
}

/// <summary>
/// Represents a window event.
/// </summary>
public struct WindowEventData
{
    private readonly Native.WindowEventData _native;
    
    /// <summary>
    /// Gets the window event type (resize, focus, etc.).
    /// </summary>
    public uint EventType => _native.event_type;
    
    /// <summary>
    /// Gets the width (for resize events).
    /// </summary>
    public uint Width => _native.width;
    
    /// <summary>
    /// Gets the height (for resize events).
    /// </summary>
    public uint Height => _native.height;
    
    internal WindowEventData(Native.WindowEventData native)
    {
        _native = native;
    }
}

