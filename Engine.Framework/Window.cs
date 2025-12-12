using System;
using System.Text;
using Engine.Framework.Native;
using WindowHandle = Engine.Framework.Native.NativeMethods.WindowHandle;
using WindowConfig = Engine.Framework.Native.NativeMethods.WindowConfig;

namespace Engine.Framework;

/// <summary>
/// Represents a window that can display graphics.
/// </summary>
public sealed class Window : IDisposable
{
    private readonly WindowHandle _handle;
    private bool _disposed;
    private string _title;
    
    /// <summary>
    /// Gets the unique identifier for this window.
    /// </summary>
    public uint Id { get; }
    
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
    
    internal Window(string title, int width, int height, bool resizable, bool vsync)
    {
        _title = title;
        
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
                    resizable = resizable ? (byte)1 : (byte)0,
                    vsync = vsync ? (byte)1 : (byte)0
                };
                
                _handle = NativeMethods.window_create(config);
            }
        }
        
        if (_handle.value == 0)
        {
            throw new InvalidOperationException("Failed to create window");
        }
        
        Id = _handle.value;
    }
    
    /// <summary>
    /// Polls window events. Should be called every frame.
    /// </summary>
    /// <returns>True if window should continue, false if window should close</returns>
    internal bool PollEvents()
    {
        if (_disposed)
        {
            return false;
        }
        
        return NativeMethods.window_poll_events(_handle);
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
    
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        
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

