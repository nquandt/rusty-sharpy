using System;
using System.Collections.Generic;
using Engine.Framework.Frames;
using Engine.Framework.Input;
using Engine.Framework.Math;

namespace Engine.Framework;

/// <summary>
/// Interface for windows that can display graphics and handle input.
/// Implementations include Window (real window) and HeadlessWindow (no-op for headless mode).
/// </summary>
public interface IWindow : IDisposable
{
    /// <summary>
    /// Gets the unique identifier for this window.
    /// </summary>
    uint Id { get; }
    
    /// <summary>
    /// Gets the width of the window in pixels.
    /// </summary>
    int Width { get; }
    
    /// <summary>
    /// Gets the height of the window in pixels.
    /// </summary>
    int Height { get; }
    
    /// <summary>
    /// Gets the input manager for this window.
    /// </summary>
    InputManager Input { get; }
    
    /// <summary>
    /// Gets the collection of frames attached to this window.
    /// </summary>
    IReadOnlyList<WindowFrame> Frames { get; }
    
    /// <summary>
    /// Polls window events. Should be called every frame.
    /// </summary>
    /// <returns>True if window should continue, false if window should close</returns>
    bool PollEvents();
    
    /// <summary>
    /// Begins a new frame and returns a renderer for drawing.
    /// </summary>
    /// <returns>Renderer instance, or null if rendering is not available</returns>
    Renderer? BeginFrame();
    
    /// <summary>
    /// Ends the frame and presents the rendered content.
    /// </summary>
    /// <param name="context">The render context from BeginFrame</param>
    /// <param name="renderer">The renderer that was used (for cleanup)</param>
    /// <returns>True on success, false on failure</returns>
    unsafe bool EndFrame(IntPtr context, Renderer? renderer);
    
    /// <summary>
    /// Adds a frame to this window with the specified bounds function.
    /// Frames are automatically maintained in sorted order by z-order (ascending).
    /// </summary>
    void AddFrame(WindowFrame frame, Func<float, float, Rectangle> getBounds);
    
    /// <summary>
    /// Re-sorts frames by z-order. Called automatically when a frame's ZOrder changes.
    /// </summary>
    void ResortFrames();
    
    /// <summary>
    /// Gets the window handle value for native calls.
    /// Returns 0 for headless windows (invalid handle).
    /// </summary>
    uint GetHandleValue();
    
    /// <summary>
    /// Retrieves input events from the window's event source.
    /// For regular windows, this retrieves events from the native window.
    /// For headless windows, this returns an empty list (events are injected via InjectEvent).
    /// </summary>
    /// <returns>Collection of input events to process this frame</returns>
    System.Collections.Generic.IReadOnlyList<Input.InputEvent> RetrieveEvents();
    
    /// <summary>
    /// Measures text dimensions using this window's font.
    /// </summary>
    /// <param name="text">Text to measure</param>
    /// <param name="size">Font size (height in pixels)</param>
    /// <returns>Text dimensions (width, height)</returns>
    Math.Vector2 MeasureText(string text, float size);
}
