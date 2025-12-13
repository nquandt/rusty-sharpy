using System;
using Engine.Framework.Native;

namespace Engine.Framework.Input;

/// <summary>
/// Builder for creating input events programmatically.
/// Useful for testing, automation, and headless window simulation.
/// </summary>
public static class InputEventBuilder
{
    /// <summary>
    /// Creates a key press event.
    /// </summary>
    /// <param name="keyCode">The key code (use Key.W, Key.Space, etc.)</param>
    /// <param name="pressed">True for key press, false for key release</param>
    /// <param name="repeat">True if this is a key repeat event</param>
    /// <returns>An InputEvent that can be injected</returns>
    public static InputEvent CreateKeyEvent(uint keyCode, bool pressed, bool repeat = false)
    {
        unsafe
        {
            var nativeEvent = new Native.InputEvent
            {
                event_type = NativeMethods.EVENT_KEY,
                data = new Native.InputEventData
                {
                    key = new Native.KeyEvent
                    {
                        key_code = keyCode,
                        scan_code = keyCode, // Use same value for scan code in programmatic events
                        pressed = (byte)(pressed ? 1 : 0),
                        repeat = (byte)(repeat ? 1 : 0)
                    }
                }
            };
            return new InputEvent(nativeEvent);
        }
    }
    
    /// <summary>
    /// Creates a mouse button event.
    /// </summary>
    /// <param name="button">Button ID (0=left, 1=right, 2=middle)</param>
    /// <param name="pressed">True for button press, false for button release</param>
    /// <param name="x">Mouse X position in window coordinates</param>
    /// <param name="y">Mouse Y position in window coordinates</param>
    /// <returns>An InputEvent that can be injected</returns>
    public static InputEvent CreateMouseButtonEvent(uint button, bool pressed, float x, float y)
    {
        unsafe
        {
            var nativeEvent = new Native.InputEvent
            {
                event_type = NativeMethods.EVENT_MOUSE_BUTTON,
                data = new Native.InputEventData
                {
                    mouse_button = new Native.MouseButtonEvent
                    {
                        button = button,
                        pressed = (byte)(pressed ? 1 : 0),
                        x = x,
                        y = y
                    }
                }
            };
            return new InputEvent(nativeEvent);
        }
    }
    
    /// <summary>
    /// Creates a mouse motion event.
    /// </summary>
    /// <param name="x">Mouse X position in window coordinates</param>
    /// <param name="y">Mouse Y position in window coordinates</param>
    /// <returns>An InputEvent that can be injected</returns>
    public static InputEvent CreateMouseMotionEvent(float x, float y)
    {
        unsafe
        {
            var nativeEvent = new Native.InputEvent
            {
                event_type = NativeMethods.EVENT_MOUSE_MOTION,
                data = new Native.InputEventData
                {
                    mouse_motion = new Native.MouseMotionEvent
                    {
                        x = x,
                        y = y
                    }
                }
            };
            return new InputEvent(nativeEvent);
        }
    }
    
    /// <summary>
    /// Creates a mouse wheel event.
    /// </summary>
    /// <param name="deltaX">Horizontal scroll delta</param>
    /// <param name="deltaY">Vertical scroll delta</param>
    /// <returns>An InputEvent that can be injected</returns>
    public static InputEvent CreateMouseWheelEvent(float deltaX, float deltaY)
    {
        unsafe
        {
            var nativeEvent = new Native.InputEvent
            {
                event_type = NativeMethods.EVENT_MOUSE_WHEEL,
                data = new Native.InputEventData
                {
                    mouse_wheel = new Native.MouseWheelEvent
                    {
                        delta_x = deltaX,
                        delta_y = deltaY
                    }
                }
            };
            return new InputEvent(nativeEvent);
        }
    }
}
