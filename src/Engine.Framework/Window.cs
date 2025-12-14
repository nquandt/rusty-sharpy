using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Engine.Framework.Native;
using Engine.Framework.Input;
using Engine.Framework.Math;
using WindowHandle = Engine.Framework.Native.WindowHandle;
using WindowConfig = Engine.Framework.Native.WindowConfig;
using RenderContext = Engine.Framework.Native.RenderContext;
using Engine.Framework.Frames;

namespace Engine.Framework;

/// <summary>
/// Represents a window that can display graphics.
/// </summary>
public sealed class Window : IWindow
{
    private readonly WindowHandle _handle;
    private bool _disposed;
    private string _title;
    private readonly List<WindowFrame> _frames = new();
    
    /// <summary>
    /// Gets the unique identifier for this window.
    /// </summary>
    public uint Id { get; }
    
    /// <summary>
    /// Gets the width of the window in pixels.
    /// </summary>
    public int Width { get; }
    
    /// <summary>
    /// Gets the height of the window in pixels.
    /// </summary>
    public int Height { get; }
    
    /// <summary>
    /// Gets the input manager for this window.
    /// </summary>
    public InputManager Input { get; }
    
    /// <summary>
    /// Gets the collection of frames attached to this window.
    /// </summary>
    public IReadOnlyList<WindowFrame> Frames => _frames;
    
    /// <summary>
    /// Gets the window handle value for native calls.
    /// </summary>
    public uint GetHandleValue() => _handle.value;
    
    /// <summary>
    /// Gets the window handle for native calls (internal use).
    /// </summary>
    internal WindowHandle GetHandle() => _handle;
    
    /// <summary>
    /// Retrieves input events from the native window.
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<Input.InputEvent> RetrieveEvents()
    {
        if (_disposed)
        {
            return Array.Empty<Input.InputEvent>();
        }
        
        const int maxEvents = 256;
        var events = new List<Input.InputEvent>();
        
        unsafe
        {
            var nativeEvents = stackalloc Native.InputEvent[maxEvents];
            var count = NativeMethods.window_get_events(_handle, nativeEvents, (nuint)maxEvents);
            
            for (nuint i = 0; i < count; i++)
            {
                var evt = new Input.InputEvent(nativeEvents[i]);
                events.Add(evt);
                
                // Debug: log wheel events (disabled)
                // if (evt.EventType == 4) // EVENT_MOUSE_WHEEL
                // {
                //     var wheel = evt.MouseWheel;
                //     System.Console.WriteLine($"[Window.RetrieveEvents] Got wheel event: DeltaX={wheel.DeltaX}, DeltaY={wheel.DeltaY}");
                // }
            }
        }
        
        return events;
    }
    
    /// <summary>
    /// Gets or sets the window title.
    /// </summary>
    public string Title
    {
        get => _title;
        set
        {
            _title = value;
            SetTitleNative(value);
        }
    }
    
    /// <summary>
    /// Creates a new window with the specified configuration.
    /// Windows should be created in Program.cs and passed to GameApplication.
    /// </summary>
    public Window(string title, int width, int height, bool resizable = true, bool vsync = true)
    {
        _title = title;
        Width = width;
        Height = height;
        
        unsafe
        {
            var titleBytes = Encoding.UTF8.GetBytes(title);
            fixed (byte* titlePtr = titleBytes)
            {
                var config = new WindowConfig
                {
                    title = titlePtr,
                    title_len = (nuint)titleBytes.Length,
                    width = (uint)width,
                    height = (uint)height,
                    resizable = resizable,
                    vsync = vsync
                };
                
                _handle = NativeMethods.window_create(config);
            }
        }
        
        if (_handle.value == 0)
        {
            throw new InvalidOperationException("Failed to create window");
        }
        
        Id = _handle.value;
        Input = new InputManager(this);
    }
    
    /// <summary>
    /// Polls window events. Should be called every frame.
    /// </summary>
    /// <returns>True if window should continue, false if window should close</returns>
    public bool PollEvents()
    {
        if (_disposed)
        {
            System.Diagnostics.Debug.WriteLine($"[Window] PollEvents: Window {Id} is disposed, returning false");
            return false;
        }
        
        var result = NativeMethods.window_poll_events(_handle);
        if (!result)
        {
            System.Diagnostics.Debug.WriteLine($"[Window] PollEvents: Window {Id} should close (poll_events returned false)");
        }
        return result;
    }
    
    /// <summary>
    /// Checks if a key is currently pressed.
    /// </summary>
    /// <param name="keyCode">The key code to check</param>
    /// <returns>True if the key is pressed</returns>
    internal bool IsKeyPressed(uint keyCode)
    {
        if (_disposed)
        {
            return false;
        }
        
        return NativeMethods.window_is_key_pressed(_handle, keyCode);
    }
    
    /// <summary>
    /// Begins a new frame and returns a renderer for drawing.
    /// </summary>
    /// <returns>Renderer instance, or null if rendering is not available</returns>
    public unsafe Renderer? BeginFrame()
    {
        if (_disposed)
        {
            return null;
        }
        
        var context = NativeMethods.window_begin_frame(_handle);
        if (context == null)
        {
            return null;
        }
        
        return new Renderer(context);
    }
    
    /// <summary>
    /// Measures text dimensions using this window's font.
    /// </summary>
    /// <param name="text">Text to measure</param>
    /// <param name="size">Font size (height in pixels)</param>
    /// <returns>Text dimensions (width, height)</returns>
    public unsafe Vector2 MeasureText(string text, float size)
    {
        if (_disposed || string.IsNullOrEmpty(text))
        {
            return new Vector2(0, size * 1.2f);
        }
        
        var textBytes = Encoding.UTF8.GetBytes(text);
        fixed (byte* textPtr = textBytes)
        {
            var metrics = NativeMethods.renderer_measure_text(_handle, textPtr, (nuint)textBytes.Length, size);
            return new Vector2(metrics.width, metrics.height);
        }
    }
    
    /// <summary>
    /// Ends the frame and presents the rendered content.
    /// </summary>
    /// <param name="context">The render context from BeginFrame</param>
    /// <param name="renderer">The renderer that was used (for cleanup)</param>
    /// <returns>True on success, false on failure</returns>
    public unsafe bool EndFrame(IntPtr contextPtr, Renderer? renderer)
    {
        if (_disposed || contextPtr == IntPtr.Zero)
        {
            return false;
        }
        
        var context = (RenderContext*)contextPtr;
        var result = NativeMethods.window_end_frame(_handle, context);
        
        // Free text buffers after Rust has processed them
        renderer?.FreeTextBuffers();
        
        return result == NativeMethods.ERROR_SUCCESS;
    }
    
    private unsafe void SetTitleNative(string title)
    {
        if (_disposed)
        {
            return;
        }
        
        var bytes = Encoding.UTF8.GetBytes(title);
        fixed (byte* ptr = bytes)
        {
            var result = NativeMethods.window_set_title(_handle, ptr, (nuint)bytes.Length);
            if (result != NativeMethods.ERROR_SUCCESS)
            {
                throw new InvalidOperationException($"Failed to set window title: error code {result}");
            }
        }
    }
    
    /// <summary>
    /// Adds a frame to this window with the specified bounds function.
    /// The frame will be attached and OnAttach() will be called.
    /// Frames are automatically maintained in sorted order by z-order (ascending).
    /// </summary>
    /// <param name="frame">The frame to add</param>
    /// <param name="getBounds">Function that calculates the frame's bounds based on window dimensions</param>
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
    /// The frame will be detached and OnDetach() will be called.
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
        
        var result = NativeMethods.window_destroy(_handle);
        if (result != NativeMethods.ERROR_SUCCESS)
        {
            // Log warning but don't throw - we're disposing
            System.Diagnostics.Debug.WriteLine($"Warning: Failed to destroy window: error code {result}");
        }
        
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

