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
public sealed class Window : IDisposable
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
    /// Gets the window handle for native calls.
    /// </summary>
    internal WindowHandle GetHandle() => _handle;
    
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
    internal bool PollEvents()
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
    internal unsafe Renderer? BeginFrame()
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
    /// Ends the frame and presents the rendered content.
    /// </summary>
    /// <param name="context">The render context from BeginFrame</param>
    /// <param name="renderer">The renderer that was used (for cleanup)</param>
    /// <returns>True on success, false on failure</returns>
    internal unsafe bool EndFrame(RenderContext* context, Renderer? renderer)
    {
        if (_disposed || context == null)
        {
            return false;
        }
        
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
        
        _frames.Add(frame);
        frame.Attach(this, getBounds);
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
    /// Gets frames sorted by z-order (lowest first for rendering, highest first for input).
    /// </summary>
    internal IEnumerable<WindowFrame> GetFramesForRender()
    {
        return _frames.OrderBy(f => f.ZOrder);
    }
    
    /// <summary>
    /// Gets frames sorted by z-order (highest first for input routing).
    /// </summary>
    internal IEnumerable<WindowFrame> GetFramesForInput()
    {
        return _frames.OrderByDescending(f => f.ZOrder);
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

