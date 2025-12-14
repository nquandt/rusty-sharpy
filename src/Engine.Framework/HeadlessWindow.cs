using System;
using System.Collections.Generic;
using System.Linq;
using Engine.Framework.Frames;
using Engine.Framework.Input;
using Engine.Framework.Math;
using Engine.Framework.Native;

namespace Engine.Framework;

/// <summary>
/// A headless window implementation that provides a no-op window for headless applications.
/// This allows the application to run without a visible window while still supporting
/// frames, input, and rendering logic (though rendering won't be displayed).
/// </summary>
public sealed class HeadlessWindow : IWindow
{
    private static uint _nextId = 1;
    private readonly List<WindowFrame> _frames = new();
    private bool _disposed;
    
    /// <summary>
    /// Gets the unique identifier for this window.
    /// </summary>
    public uint Id { get; }
    
    /// <summary>
    /// Gets the input manager for this window.
    /// </summary>
    public InputManager Input { get; }
    
    /// <summary>
    /// Gets the collection of frames attached to this window.
    /// </summary>
    public IReadOnlyList<WindowFrame> Frames => _frames;
    
    /// <summary>
    /// Gets the width of the window (virtual size for headless mode).
    /// </summary>
    public int Width { get; }
    
    /// <summary>
    /// Gets the height of the window (virtual size for headless mode).
    /// </summary>
    public int Height { get; }
    
    /// <summary>
    /// Creates a new headless window with the specified virtual dimensions.
    /// </summary>
    /// <param name="width">Virtual width in pixels</param>
    /// <param name="height">Virtual height in pixels</param>
    public HeadlessWindow(int width = 1920, int height = 1080)
    {
        Id = _nextId++;
        Width = width;
        Height = height;
        Input = new InputManager(this);
    }
    
    /// <summary>
    /// Polls window events. In headless mode, always returns true (window never closes).
    /// </summary>
    /// <returns>Always true (headless window never closes)</returns>
    public bool PollEvents()
    {
        return !_disposed;
    }
    
    /// <summary>
    /// Begins a new frame. In headless mode, returns null (no rendering).
    /// </summary>
    /// <returns>Always null for headless windows</returns>
    public Renderer? BeginFrame()
    {
        return null; // No rendering in headless mode
    }
    
    /// <summary>
    /// Ends the frame. In headless mode, this is a no-op.
    /// </summary>
    /// <param name="context">Ignored in headless mode</param>
    /// <param name="renderer">Ignored in headless mode</param>
    /// <returns>Always true</returns>
    public unsafe bool EndFrame(IntPtr context, Renderer? renderer)
    {
        return true; // No-op in headless mode
    }
    
    /// <summary>
    /// Adds a frame to this window with the specified bounds function.
    /// Frames are automatically maintained in sorted order by z-order (ascending).
    /// </summary>
    public void AddFrame(WindowFrame frame, Func<float, float, Rectangle> getBounds)
    {
        if (frame == null)
            throw new ArgumentNullException(nameof(frame));
        if (getBounds == null)
            throw new ArgumentNullException(nameof(getBounds));
        
        if (_frames.Contains(frame))
        {
            throw new InvalidOperationException($"Frame '{frame.Id}' is already added to this window");
        }
        
        frame.Attach(this, getBounds);
        _frames.Add(frame);
        // Maintain sorted order by z-order (ascending for rendering)
        _frames.Sort((a, b) => a.ZOrder.CompareTo(b.ZOrder));
    }
    
    /// <summary>
    /// Removes a frame from this window.
    /// </summary>
    public void RemoveFrame(WindowFrame frame)
    {
        if (frame == null)
            return;
        
        if (_frames.Remove(frame))
        {
            frame.Detach();
        }
    }
    
    /// <summary>
    /// Updates all frame bounds when window is resized.
    /// </summary>
    internal void UpdateFrameBounds()
    {
        foreach (var frame in _frames)
        {
            frame.UpdateBounds(Width, Height);
        }
    }
    
    /// <summary>
    /// Re-sorts frames by z-order. Called automatically when a frame's ZOrder changes.
    /// </summary>
    public void ResortFrames()
    {
        _frames.Sort((a, b) => a.ZOrder.CompareTo(b.ZOrder));
    }
    
    /// <summary>
    /// Gets the window handle value for native calls.
    /// Returns 0 for headless windows (invalid handle).
    /// </summary>
    public uint GetHandleValue() => 0; // Headless windows have no native handle
    
    /// <summary>
    /// Retrieves input events from the headless window's event queue.
    /// Returns events that were injected via InjectEvent().
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<Input.InputEvent> RetrieveEvents()
    {
        // Headless windows don't retrieve events from native source
        // Events are injected programmatically and processed directly
        return Array.Empty<Input.InputEvent>();
    }
    
    /// <summary>
    /// Measures text dimensions. In headless mode, returns an estimation.
    /// </summary>
    /// <param name="text">Text to measure</param>
    /// <param name="size">Font size (height in pixels)</param>
    /// <returns>Estimated text dimensions (width, height)</returns>
    public Vector2 MeasureText(string text, float size)
    {
        // Headless windows can't measure text accurately, so return estimation
        if (string.IsNullOrEmpty(text))
            return new Vector2(0, size * 1.2f);
        
        return new Vector2(text.Length * size * 0.55f, size * 1.2f);
    }
    
    /// <summary>
    /// Injects an input event programmatically.
    /// This is the primary way to provide input to headless windows for testing and automation.
    /// The event is immediately processed by the InputManager.
    /// </summary>
    public void InjectEvent(Input.InputEvent evt)
    {
        Input.InjectEvent(evt);
    }
    
    /// <summary>
    /// Injects multiple input events programmatically.
    /// This is the primary way to provide input to headless windows for testing and automation.
    /// Events are immediately processed by the InputManager.
    /// </summary>
    public void InjectEvents(System.Collections.Generic.IEnumerable<Input.InputEvent> events)
    {
        Input.InjectEvents(events);
    }
    
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        
        // Detach all frames
        foreach (var frame in _frames.ToArray())
        {
            frame.Detach();
        }
        _frames.Clear();
        
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
