using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Engine.Framework.Math;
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
    // Keep text strings alive until after end_frame (they're read by Rust during end_frame)
    private readonly List<IntPtr> _textBuffers = new();
    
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
            Console.WriteLine($"ERROR: Command buffer full in Clear! Count={_commandCount}, Capacity={_commandCapacity}");
            throw new InvalidOperationException("Command buffer is full");
        }
        
        ref var cmd = ref _commands[_commandCount];
        // Zero-initialize the entire command struct first
        cmd = default;
        
        // Set command type
        cmd.command_type = NativeMethods.COMMAND_CLEAR;
        
        // Set clear color - write directly to the struct field
        var colorValue = color.ToUInt32();
        cmd.data.clear_color = colorValue;
        
        // Immediately verify the write worked
        var readBack = cmd.data.clear_color;
        if (readBack != colorValue)
        {
            throw new InvalidOperationException(
                $"Struct layout mismatch! Wrote 0x{colorValue:X8} to clear_color but read back 0x{readBack:X8}. " +
                $"This indicates a struct layout problem between C# and Rust.");
        }
        
        _commandCount++;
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
        DrawRectangleInternal(x, y, width, height, color);
    }
    
    /// <summary>
    /// Draws a filled rectangle using a Rectangle struct.
    /// </summary>
    /// <param name="rect">The rectangle to draw</param>
    /// <param name="color">Fill color</param>
    public void DrawRectangle(Rectangle rect, Color color)
    {
        DrawRectangleInternal(rect.X, rect.Y, rect.Width, rect.Height, color);
    }
    
    /// <summary>
    /// Draws a filled rectangle at a position with size.
    /// </summary>
    /// <param name="position">Position of the top-left corner</param>
    /// <param name="size">Size of the rectangle</param>
    /// <param name="color">Fill color</param>
    public void DrawRectangle(Vector2 position, Vector2 size, Color color)
    {
        DrawRectangleInternal(position.X, position.Y, size.X, size.Y, color);
    }
    
    private void DrawRectangleInternal(float x, float y, float width, float height, Color color)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(Renderer));
        }
        
        if (_commandCount >= _commandCapacity)
        {
            Console.WriteLine($"ERROR: Command buffer full! Count={_commandCount}, Capacity={_commandCapacity}");
            throw new InvalidOperationException("Command buffer is full");
        }
        
        ref var cmd = ref _commands[_commandCount];
        // Zero-initialize the command to ensure all fields are set
        cmd = default;
        cmd.command_type = NativeMethods.COMMAND_RECTANGLE;
        cmd.data.rect_x = x;
        cmd.data.rect_y = y;
        cmd.data.rect_width = width;
        cmd.data.rect_height = height;
        cmd.data.rect_color = color.ToUInt32();
        
        // Debug logging - only compiled in DEBUG builds
#if DEBUG
        if (_commandCount < 5)
        {
            unsafe
            {
                fixed (DrawCommand* cmdPtr = &cmd)
                {
                    byte* ptr = (byte*)cmdPtr;
                    string rawHex = "";
                    for (int i = 0; i < 16; i++)
                    {
                        rawHex += $"{ptr[i]:X2} ";
                    }
                    // Console.WriteLine($"C# Rect[{_commandCount}]: x={x}, y={y}, w={width}, h={height}, color=0x{color.ToUInt32():X8}, type={cmd.command_type}, raw_bytes[0-15]={rawHex}");
                }
            }
        }
#endif
        
        _commandCount++;
    }
    
    /// <summary>
    /// Draws a line between two points.
    /// </summary>
    /// <param name="x1">X coordinate of the first point</param>
    /// <param name="y1">Y coordinate of the first point</param>
    /// <param name="x2">X coordinate of the second point</param>
    /// <param name="y2">Y coordinate of the second point</param>
    /// <param name="color">Line color</param>
    /// <param name="thickness">Line thickness in pixels (default: 1.0)</param>
    public void DrawLine(float x1, float y1, float x2, float y2, Color color, float thickness = 1.0f)
    {
        DrawLineInternal(x1, y1, x2, y2, color, thickness);
    }
    
    /// <summary>
    /// Draws a line between two points.
    /// </summary>
    /// <param name="start">Start point</param>
    /// <param name="end">End point</param>
    /// <param name="color">Line color</param>
    /// <param name="thickness">Line thickness in pixels (default: 1.0)</param>
    public void DrawLine(Vector2 start, Vector2 end, Color color, float thickness = 1.0f)
    {
        DrawLineInternal(start.X, start.Y, end.X, end.Y, color, thickness);
    }
    
    private void DrawLineInternal(float x1, float y1, float x2, float y2, Color color, float thickness)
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
        // Zero-initialize the command to ensure all fields are set
        cmd = default;
        cmd.command_type = NativeMethods.COMMAND_LINE;
        cmd.data.line_x1 = x1;
        cmd.data.line_y1 = y1;
        cmd.data.line_x2 = x2;
        cmd.data.line_y2 = y2;
        cmd.data.line_thickness = thickness;
        cmd.data.line_color = color.ToUInt32();
    }
    
    /// <summary>
    /// Draws text at the specified position.
    /// </summary>
    /// <param name="x">X position (top-left corner)</param>
    /// <param name="y">Y position (top-left corner)</param>
    /// <param name="size">Font size (height in pixels)</param>
    /// <param name="text">Text to draw</param>
    /// <param name="color">Text color</param>
    /// <param name="bold">Whether to use bold font</param>
    public void DrawText(float x, float y, float size, string text, Color color, bool bold = false)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(Renderer));
        }
        
        if (_commandCount >= _commandCapacity)
        {
            throw new InvalidOperationException("Command buffer is full");
        }
        
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        
        // Convert string to UTF-8 bytes
        var textBytes = System.Text.Encoding.UTF8.GetBytes(text);
        
        // Allocate unmanaged memory for the text (kept alive until after end_frame)
        var textPtr = Marshal.AllocHGlobal(textBytes.Length);
        Marshal.Copy(textBytes, 0, textPtr, textBytes.Length);
        
        // Store the buffer so we can free it later (after Rust processes it)
        _textBuffers.Add(textPtr);
        
        ref var cmd = ref _commands[_commandCount++];
        cmd.command_type = NativeMethods.COMMAND_TEXT;
        cmd.data.text_x = x;
        cmd.data.text_y = y;
        cmd.data.text_size = size;
        cmd.data.text_color = color.ToUInt32();
        cmd.data.text_bold = (uint)(bold ? 1 : 0);
        cmd.data.text_ptr = (byte*)textPtr;
        cmd.data.text_len = (nuint)textBytes.Length;
    }
    
    /// <summary>
    /// Gets the render context pointer (for use with window_end_frame).
    /// </summary>
    internal RenderContext* GetContext() => _context;
    
    /// <summary>
    /// Gets the text buffers that need to be freed after end_frame.
    /// </summary>
    internal List<IntPtr> GetTextBuffers() => _textBuffers;
    
    /// <summary>
    /// Disposes the renderer and sets the command count in the context.
    /// This must be called before window_end_frame.
    /// Note: Text buffers are NOT freed here - they must be freed after end_frame.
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
#if DEBUG
            // Console.WriteLine($"C# Renderer.Dispose: Setting command_count={_commandCount}, capacity={_commandCapacity}");
#endif
        }
        
        // Don't free text buffers here - they're read by Rust during end_frame
        // They'll be freed by Window after end_frame completes
        
        _disposed = true;
    }
    
    /// <summary>
    /// Frees all text buffers. Should be called after end_frame completes.
    /// </summary>
    internal void FreeTextBuffers()
    {
        foreach (var ptr in _textBuffers)
        {
            Marshal.FreeHGlobal(ptr);
        }
        _textBuffers.Clear();
    }
}

