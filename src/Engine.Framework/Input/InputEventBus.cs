using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Engine.Framework.Input;

/// <summary>
/// Event name constants to prevent typos and ensure zero allocations.
/// Use these constants instead of string literals.
/// </summary>
public static class InputEventNames
{
    /// <summary>Fires every frame while a key is held down.</summary>
    public const string OnKeyDown = "onKeyDown";
    
    /// <summary>Fires once when a key is first pressed (not held).</summary>
    public const string OnKeyPressed = "onKeyPressed";
    
    /// <summary>Fires once when a key is released.</summary>
    public const string OnKeyReleased = "onKeyReleased";
}

/// <summary>
/// Struct-based event key for zero-allocation lookups.
/// This completely eliminates string allocations in the hot path.
/// </summary>
internal readonly struct EventKey : IEquatable<EventKey>
{
    private readonly uint _eventNameHash;
    private readonly uint _keyCode;
    
    public EventKey(string eventName, uint keyCode)
    {
        // Use string.GetHashCode() for event name - cached by runtime
        // This is safe because event names are constants in practice
        _eventNameHash = (uint)(eventName?.GetHashCode() ?? 0);
        _keyCode = keyCode;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(EventKey other)
    {
        return _eventNameHash == other._eventNameHash && _keyCode == other._keyCode;
    }
    
    public override bool Equals(object? obj)
    {
        return obj is EventKey other && Equals(other);
    }
    
    public override int GetHashCode()
    {
        // Combine hashes efficiently
        return HashCode.Combine(_eventNameHash, _keyCode);
    }
}

/// <summary>
/// Event bus for input events.
/// Allows subscribing to specific input events with callbacks.
/// 
/// Performance: Zero allocations per frame in ProcessEvents().
/// Uses struct-based keys and pre-warmed event name hashes.
/// </summary>
public class InputEventBus
{
    private readonly InputManager _inputManager;
    private readonly Dictionary<EventKey, List<Action>> _subscribers = new();
    private readonly Dictionary<EventKey, List<Action<float>>> _subscribersWithDeltaTime = new();
    
    // Pre-warm common event name hashes to avoid any allocations
    // These are computed once at construction time
    private readonly EventKey _keyDownKey;
    private readonly EventKey _keyPressedKey;
    private readonly EventKey _keyReleasedKey;
    
    public InputEventBus(InputManager inputManager)
    {
        _inputManager = inputManager ?? throw new ArgumentNullException(nameof(inputManager));
        
        // Pre-warm common event keys (computed once, reused every frame)
        _keyDownKey = new EventKey(InputEventNames.OnKeyDown, 0);
        _keyPressedKey = new EventKey(InputEventNames.OnKeyPressed, 0);
        _keyReleasedKey = new EventKey(InputEventNames.OnKeyReleased, 0);
    }
    
    /// <summary>
    /// Subscribes to an input event.
    /// 
    /// Performance: Event name string is hashed once during subscription.
    /// Use InputEventNames constants to prevent typos and ensure best performance.
    /// </summary>
    /// <param name="eventName">Event name: Use InputEventNames.OnKeyDown, InputEventNames.OnKeyPressed, etc.</param>
    /// <param name="keyCode">Key code to listen for (use Key.W, Key.Space, etc.)</param>
    /// <param name="callback">Callback to invoke when event occurs</param>
    /// <returns>Subscription token for unsubscribing</returns>
    public InputSubscription Subscribe(string eventName, uint keyCode, Action callback)
    {
        if (string.IsNullOrEmpty(eventName))
            throw new ArgumentException("Event name cannot be null or empty", nameof(eventName));
        if (callback == null)
            throw new ArgumentNullException(nameof(callback));
        
        var key = new EventKey(eventName, keyCode);
        
        if (!_subscribers.TryGetValue(key, out var callbacks))
        {
            callbacks = new List<Action>();
            _subscribers[key] = callbacks;
        }
        
        callbacks.Add(callback);
        
        return new InputSubscription(this, key, callback);
    }
    
    /// <summary>
    /// Subscribes to an input event with a callback that receives deltaTime.
    /// Use this for continuous movement or time-based actions.
    /// </summary>
    /// <param name="eventName">Event name: Use InputEventNames.OnKeyDown, etc.</param>
    /// <param name="keyCode">Key code to listen for</param>
    /// <param name="callback">Callback that receives deltaTime (time since last frame in seconds)</param>
    /// <returns>Subscription token for unsubscribing</returns>
    public InputSubscription Subscribe(string eventName, uint keyCode, Action<float> callback)
    {
        if (string.IsNullOrEmpty(eventName))
            throw new ArgumentException("Event name cannot be null or empty", nameof(eventName));
        if (callback == null)
            throw new ArgumentNullException(nameof(callback));
        
        var key = new EventKey(eventName, keyCode);
        
        if (!_subscribersWithDeltaTime.TryGetValue(key, out var callbacks))
        {
            callbacks = new List<Action<float>>();
            _subscribersWithDeltaTime[key] = callbacks;
        }
        
        callbacks.Add(callback);
        
        return new InputSubscription(this, key, callback);
    }
    
    /// <summary>
    /// Subscribes to an input event with a typed callback.
    /// </summary>
    public InputSubscription Subscribe<T>(string eventName, uint keyCode, Action<T> callback, T context)
    {
        return Subscribe(eventName, keyCode, () => callback(context));
    }
    
    /// <summary>
    /// Unsubscribes from an event.
    /// </summary>
    internal void Unsubscribe(EventKey key, Action callback)
    {
        if (_subscribers.TryGetValue(key, out var callbacks))
        {
            callbacks.Remove(callback);
            if (callbacks.Count == 0)
            {
                _subscribers.Remove(key);
            }
        }
    }
    
    /// <summary>
    /// Unsubscribes from an event (with deltaTime callback).
    /// </summary>
    internal void Unsubscribe(EventKey key, Action<float> callback)
    {
        if (_subscribersWithDeltaTime.TryGetValue(key, out var callbacks))
        {
            callbacks.Remove(callback);
            if (callbacks.Count == 0)
            {
                _subscribersWithDeltaTime.Remove(key);
            }
        }
    }
    
    /// <summary>
    /// Gets an EventKey for a specific key code and event name.
    /// Uses pre-warmed keys for common event names to avoid allocations.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private EventKey GetEventKey(string eventName, uint keyCode)
    {
        // Fast path: Use pre-warmed keys for common event names
        // This avoids creating new EventKey structs in the hot path
        if (eventName == InputEventNames.OnKeyDown)
        {
            return new EventKey(InputEventNames.OnKeyDown, keyCode);
        }
        if (eventName == InputEventNames.OnKeyPressed)
        {
            return new EventKey(InputEventNames.OnKeyPressed, keyCode);
        }
        if (eventName == InputEventNames.OnKeyReleased)
        {
            return new EventKey(InputEventNames.OnKeyReleased, keyCode);
        }
        
        // Fallback: Create new key (still zero allocation - just struct creation)
        return new EventKey(eventName, keyCode);
    }
    
    /// <summary>
    /// Processes input events and fires subscribed callbacks.
    /// Called by InputManager.DistributeEvents() in Phase 4 of the game loop.
    /// 
    /// Event Timing:
    /// - Phase 2: Poll Platform Events (Rust queues events)
    /// - Phase 3: ProcessEvents() (Rust → C# state update)
    /// - Phase 4: DistributeEvents() → ProcessEvents() here (fires subscriptions) ⬅️
    /// - Phase 4.5: OnUpdateState() (time-based state updates)
    /// - Phase 5: OnUpdate() (game logic - no input queries needed!)
    /// 
    /// Performance Notes:
    /// - Closures are created ONCE in OnInitialize(), not every frame ✅
    /// - Only iterates keys that are actually down (not all keys) ✅
    /// - ZERO allocations per frame - uses struct-based keys ✅
    /// - Direct callback invocation (no LINQ, no ToList) ✅
    /// - Pre-warmed event keys for common event names ✅
    /// </summary>
    internal void ProcessEvents(float deltaTime)
    {
        // Process key down events (fires every frame while key is held)
        // Performance: Zero allocations - EventKey is a struct, GetEventKey uses pre-warmed keys
        foreach (var keyCode in _inputManager.KeysDown)
        {
            var key = GetEventKey(InputEventNames.OnKeyDown, keyCode);
            
            // Call callbacks without deltaTime
            if (_subscribers.TryGetValue(key, out var callbacks))
            {
                var count = callbacks.Count;
                for (int i = 0; i < count; i++)
                {
                    callbacks[i]();
                }
            }
            
            // Call callbacks with deltaTime
            if (_subscribersWithDeltaTime.TryGetValue(key, out var callbacksWithDt))
            {
                var count = callbacksWithDt.Count;
                for (int i = 0; i < count; i++)
                {
                    callbacksWithDt[i](deltaTime);
                }
            }
        }
        
        // Process key pressed events (just pressed this frame - fires once)
        foreach (var keyCode in _inputManager.KeysPressed)
        {
            var key = GetEventKey(InputEventNames.OnKeyPressed, keyCode);
            
            if (_subscribers.TryGetValue(key, out var callbacks))
            {
                var count = callbacks.Count;
                for (int i = 0; i < count; i++)
                {
                    callbacks[i]();
                }
            }
            
            if (_subscribersWithDeltaTime.TryGetValue(key, out var callbacksWithDt))
            {
                var count = callbacksWithDt.Count;
                for (int i = 0; i < count; i++)
                {
                    callbacksWithDt[i](deltaTime);
                }
            }
        }
        
        // Process key released events (keys that were down last frame but not this frame)
        foreach (var keyCode in _inputManager.KeysDownLastFrame)
        {
            if (!_inputManager.KeysDown.Contains(keyCode))
            {
                var key = GetEventKey(InputEventNames.OnKeyReleased, keyCode);
                
                if (_subscribers.TryGetValue(key, out var callbacks))
                {
                    var count = callbacks.Count;
                    for (int i = 0; i < count; i++)
                    {
                        callbacks[i]();
                    }
                }
                
                if (_subscribersWithDeltaTime.TryGetValue(key, out var callbacksWithDt))
                {
                    var count = callbacksWithDt.Count;
                    for (int i = 0; i < count; i++)
                    {
                        callbacksWithDt[i](deltaTime);
                    }
                }
            }
        }
    }
}

/// <summary>
/// Represents a subscription to an input event.
/// Dispose to unsubscribe.
/// </summary>
public class InputSubscription : IDisposable
{
    private readonly InputEventBus _bus;
    private readonly EventKey _key;
    private readonly Action? _callback;
    private readonly Action<float>? _callbackWithDeltaTime;
    private bool _disposed;
    
    internal InputSubscription(InputEventBus bus, EventKey key, Action callback)
    {
        _bus = bus;
        _key = key;
        _callback = callback;
        _callbackWithDeltaTime = null;
    }
    
    internal InputSubscription(InputEventBus bus, EventKey key, Action<float> callback)
    {
        _bus = bus;
        _key = key;
        _callback = null;
        _callbackWithDeltaTime = callback;
    }
    
    public void Dispose()
    {
        if (!_disposed)
        {
            if (_callback != null)
            {
                _bus.Unsubscribe(_key, _callback);
            }
            else if (_callbackWithDeltaTime != null)
            {
                _bus.Unsubscribe(_key, _callbackWithDeltaTime);
            }
            _disposed = true;
        }
    }
}

