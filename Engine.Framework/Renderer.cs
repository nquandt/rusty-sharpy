using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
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
            throw new InvalidOperationException("Command buffer is full");
        }
        
        ref var cmd = ref _commands[_commandCount++];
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
        // Zero-initialize the command to ensure all fields are set
        cmd = default;
        cmd.command_type = NativeMethods.COMMAND_RECTANGLE;
        cmd.data.rect_x = x;
        cmd.data.rect_y = y;
        cmd.data.rect_width = width;
        cmd.data.rect_height = height;
        cmd.data.rect_color = color.ToUInt32();
    }
    
    /// <summary>
    /// Draws text at the specified position.
    /// </summary>
    /// <param name="x">X position (top-left corner)</param>
    /// <param name="y">Y position (top-left corner)</param>
    /// <param name="size">Font size (height in pixels)</param>
    /// <param name="text">Text to draw</param>
    /// <param name="color">Text color</param>
    public void DrawText(float x, float y, float size, string text, Color color)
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

