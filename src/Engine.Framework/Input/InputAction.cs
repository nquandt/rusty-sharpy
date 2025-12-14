using System;
using System.Collections.Generic;

namespace Engine.Framework.Input;

/// <summary>
/// Represents a semantic input action (e.g., "MoveUp", "Pause", "Reset").
/// Maps physical keys to game actions, allowing remapping and context switching.
/// </summary>
public class InputAction
{
    private readonly HashSet<uint> _boundKeys = new();
    private bool _isPressed;
    private bool _wasPressed;
    
    /// <summary>
    /// Gets the name of this action.
    /// </summary>
    public string Name { get; }
    
    /// <summary>
    /// Gets whether this action is currently active (any bound key is down).
    /// </summary>
    public bool IsPressed => _isPressed;
    
    /// <summary>
    /// Gets whether this action was just pressed this frame (not held).
    /// </summary>
    public bool WasPressedThisFrame => _isPressed && !_wasPressed;
    
    /// <summary>
    /// Gets whether this action was just released this frame.
    /// </summary>
    public bool WasReleasedThisFrame => !_isPressed && _wasPressed;
    
    /// <summary>
    /// Event fired when this action is pressed.
    /// </summary>
    public event Action? OnPressed;
    
    /// <summary>
    /// Event fired when this action is released.
    /// </summary>
    public event Action? OnReleased;
    
    public InputAction(string name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }
    
    /// <summary>
    /// Binds a key code to this action.
    /// </summary>
    public InputAction Bind(uint keyCode)
    {
        _boundKeys.Add(keyCode);
        return this;
    }
    
    /// <summary>
    /// Binds multiple key codes to this action.
    /// </summary>
    public InputAction Bind(params uint[] keyCodes)
    {
        foreach (var keyCode in keyCodes)
        {
            _boundKeys.Add(keyCode);
        }
        return this;
    }
    
    /// <summary>
    /// Unbinds a key code from this action.
    /// </summary>
    public void Unbind(uint keyCode)
    {
        _boundKeys.Remove(keyCode);
    }
    
    /// <summary>
    /// Clears all key bindings.
    /// </summary>
    public void ClearBindings()
    {
        _boundKeys.Clear();
    }
    
    /// <summary>
    /// Updates the action state based on current input.
    /// Called by InputActionMap each frame.
    /// </summary>
    internal void Update(InputManager inputManager)
    {
        _wasPressed = _isPressed;
        _isPressed = false;
        
        foreach (var keyCode in _boundKeys)
        {
            if (inputManager.IsKeyDown(keyCode))
            {
                _isPressed = true;
                break;
            }
        }
        
        // Fire events
        if (WasPressedThisFrame)
        {
            OnPressed?.Invoke();
        }
        else if (WasReleasedThisFrame)
        {
            OnReleased?.Invoke();
        }
    }
}

/// <summary>
/// Maps input actions and manages their state.
/// Provides a layer of abstraction between physical input and game logic.
/// </summary>
public class InputActionMap
{
    private readonly Dictionary<string, InputAction> _actions = new();
    private readonly InputManager _inputManager;
    
    public InputActionMap(InputManager inputManager)
    {
        _inputManager = inputManager ?? throw new ArgumentNullException(nameof(inputManager));
    }
    
    /// <summary>
    /// Creates or gets an input action with the specified name.
    /// </summary>
    public InputAction GetOrCreateAction(string name)
    {
        if (!_actions.TryGetValue(name, out var action))
        {
            action = new InputAction(name);
            _actions[name] = action;
        }
        return action;
    }
    
    /// <summary>
    /// Gets an input action by name, or null if not found.
    /// </summary>
    public InputAction? GetAction(string name)
    {
        return _actions.TryGetValue(name, out var action) ? action : null;
    }
    
    /// <summary>
    /// Updates all actions in this map.
    /// Should be called each frame after InputManager.ProcessEvents().
    /// </summary>
    public void Update()
    {
        foreach (var action in _actions.Values)
        {
            action.Update(_inputManager);
        }
    }
    
    /// <summary>
    /// Removes an action from this map.
    /// </summary>
    public void RemoveAction(string name)
    {
        _actions.Remove(name);
    }
    
    /// <summary>
    /// Clears all actions from this map.
    /// </summary>
    public void Clear()
    {
        _actions.Clear();
    }
}

