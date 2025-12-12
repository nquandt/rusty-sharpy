using System;
using System.Collections.Generic;
using Engine.Framework;

namespace Engine.Framework.Input;

/// <summary>
/// Simple keyboard input state tracker.
/// </summary>
public class Keyboard
{
    private readonly Window _window;
    private readonly HashSet<Key> _keysDownLastFrame = new();
    private readonly HashSet<Key> _keysPressedThisFrame = new();
    
    public Keyboard(Window window)
    {
        _window = window;
    }
    
    /// <summary>
    /// Checks if a key is currently held down.
    /// </summary>
    public bool IsKeyDown(Key key)
    {
        return _window.IsKeyPressed((uint)key);
    }
    
    /// <summary>
    /// Checks if a key was pressed this frame (not held).
    /// </summary>
    public bool IsKeyPressed(Key key) => _keysPressedThisFrame.Contains(key);
    
    /// <summary>
    /// Updates keyboard state. Should be called each frame.
    /// </summary>
    public void Update()
    {
        _keysPressedThisFrame.Clear();
        
        // Check which keys are newly pressed this frame
        foreach (Key key in Enum.GetValues<Key>())
        {
            var isDown = IsKeyDown(key);
            var wasDown = _keysDownLastFrame.Contains(key);
            
            if (isDown && !wasDown)
            {
                _keysPressedThisFrame.Add(key);
            }
            
            if (isDown)
            {
                _keysDownLastFrame.Add(key);
            }
            else
            {
                _keysDownLastFrame.Remove(key);
            }
        }
    }
}

/// <summary>
/// Keyboard key codes.
/// </summary>
public enum Key
{
    Unknown = 0,
    Space = 32,
    W = 87,
    S = 83,
    Up = 38,
    Down = 40,
    Escape = 27,
}

