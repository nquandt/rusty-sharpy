using System;
using Engine.Framework.Native;
using DrawCommand = Engine.Framework.Native.DrawCommand;
using DrawCommandData = Engine.Framework.Native.DrawCommandData;
using RenderContext = Engine.Framework.Native.RenderContext;

namespace Engine.Framework;

/// <summary>
/// Renderer for drawing graphics to a window.
/// Wraps the command buffer system for efficient rendering.
/// </summary>
public unsafe sealed class Renderer : IDisposable
{
    private readonly RenderContext* _context;
    private readonly DrawCommand* _commands;
    private readonly int _commandCapacity;
    private int _commandCount;
    private bool _disposed;
    
    /// <summary>
    /// Creates a new renderer from a render context.
    /// </summary>
    /// <param name="context">The render context from window_begin_frame</param>
    internal Renderer(RenderContext* context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }
        
        _context = context;
        _commands = context->command_buffer;
        _commandCapacity = (int)context->command_capacity;
        _commandCount = 0;
    }
    
    /// <summary>
    /// Clears the screen with the specified color.
    /// </summary>
    /// <param name="color">The clear color</param>
    public void Clear(Color color)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(Renderer));
        }
        
        if (_commandCount >= _commandCapacity)
        {
            throw new InvalidOperationException("Command buffer is full");
        }
        
        ref var cmd = ref _commands[_commandCount++];
        cmd.command_type = NativeMethods.COMMAND_CLEAR;
        cmd.data.clear_color = color.ToUInt32();
    }
    
    /// <summary>
    /// Draws a filled rectangle.
    /// </summary>
    /// <param name="x">X position (top-left corner)</param>
    /// <param name="y">Y position (top-left corner)</param>
    /// <param name="width">Width of the rectangle</param>
    /// <param name="height">Height of the rectangle</param>
    /// <param name="color">Fill color</param>
    public void DrawRectangle(float x, float y, float width, float height, Color color)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(Renderer));
        }
        
        if (_commandCount >= _commandCapacity)
        {
            throw new InvalidOperationException("Command buffer is full");
        }
        
        ref var cmd = ref _commands[_commandCount++];
        cmd.command_type = NativeMethods.COMMAND_RECTANGLE;
        cmd.data.rect_x = x;
        cmd.data.rect_y = y;
        cmd.data.rect_width = width;
        cmd.data.rect_height = height;
        cmd.data.rect_color = color.ToUInt32();
    }
    
    /// <summary>
    /// Gets the render context pointer (for use with window_end_frame).
    /// </summary>
    internal RenderContext* GetContext() => _context;
    
    /// <summary>
    /// Disposes the renderer and sets the command count in the context.
    /// This must be called before window_end_frame.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        
        // Set the command count so Rust knows how many commands to process
        if (_context != null)
        {
            _context->command_count = (nuint)_commandCount;
        }
        
        _disposed = true;
    }
}

