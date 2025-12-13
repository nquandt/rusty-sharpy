# Input Subscription Pattern - Performance & Ergonomics Analysis

## Event Timing

**When events fire:**
```
Frame Loop:
  Phase 1: Calculate Delta Time
  Phase 2: Poll Platform Events → Rust queues InputEvents
  Phase 3: ProcessEvents() → Rust → C# (updates InputManager state)
  Phase 4: DistributeEvents() → Fires subscriptions HERE ⬅️
  Phase 4.5: OnUpdateState() → Time-based state updates
  Phase 5: OnUpdate() → Game logic (no input queries!)
  Phase 6: Render
```

**Key Point:** Subscriptions fire in **Phase 4**, BEFORE `OnUpdateState()` and `OnUpdate()`. This means:
- State mutations happen before game logic runs
- Game logic can read final state in `OnUpdate()`
- No need to query input in `OnUpdate()` - state is already updated

## Closure Performance Analysis

### ✅ Good: Closures Created Once

**Closures are created in `OnInitialize()`, not every frame:**
```csharp
// This runs ONCE at startup
events.Subscribe("onKeyDown", Key.W, () => {
    _leftPaddlePos.Y -= PADDLE_SPEED * State.DeltaTime;
});
```

**Performance Impact:**
- ✅ Closure allocation: **Once** (startup)
- ✅ No per-frame allocations for closures
- ✅ Captured variables (`_leftPaddlePos`, `PADDLE_SPEED`, `State`) are captured once

### ⚠️ Potential Issues & Solutions

#### 1. String Allocation in Hot Path

**Current Code:**
```csharp
var key = $"onKeyDown:{keyCode}";  // Allocates string every frame!
```

**Impact:** 
- For 4 movement keys held = 4 string allocations per frame
- ~100-200 bytes per frame (minor, but avoidable)

**Solution:** Cache keys or use struct-based keys
```csharp
// Option 1: Cache keys (simple)
private readonly Dictionary<uint, string> _keyCache = new();

private string GetKey(string eventName, uint keyCode)
{
    var fullKey = (eventName, keyCode);
    if (!_keyCache.TryGetValue(keyCode, out var key))
    {
        key = $"{eventName}:{keyCode}";
        _keyCache[keyCode] = key;
    }
    return key;
}

// Option 2: Use value tuples (zero allocation)
private (string eventName, uint keyCode) GetKeyTuple(string eventName, uint keyCode)
    => (eventName, keyCode);
```

#### 2. Closure Captures `this`

**Current Pattern:**
```csharp
events.Subscribe("onKeyDown", Key.W, () => {
    _leftPaddlePos.Y -= ...;  // Captures 'this'
});
```

**Impact:**
- Closure captures entire `PongGame` instance
- Can prevent GC if subscription outlives game instance
- **Solution:** Unsubscribe in `OnShutdown()` ✅ (we do this)

#### 3. Multiple Subscriptions Per Key

**If multiple systems subscribe to same key:**
```csharp
// System 1
events.Subscribe("onKeyDown", Key.W, () => MovePlayer());
// System 2  
events.Subscribe("onKeyDown", Key.W, () => UpdateUI());
```

**Performance:**
- Both callbacks fire every frame while W is held
- O(n) where n = number of subscribers
- **Acceptable** - typically 1-2 subscribers per key

## Ergonomics Analysis

### ✅ Pros

1. **All input in one place** - `OnInitialize()` has all subscriptions
2. **No input queries in game logic** - `OnUpdate()` is pure game logic
3. **Easy to understand** - "When W is pressed, do this"
4. **Testable** - Can mock `InputEventBus` easily
5. **Remappable** - Change key bindings without touching game logic

### ⚠️ Potential Developer Pain Points

#### 1. **Closure Captures - Accidental Bugs**

**Problem:**
```csharp
for (int i = 0; i < 10; i++)
{
    events.Subscribe("onKeyPressed", Key.Digit0 + i, () => {
        SelectItem(i);  // BUG: i is always 10!
    });
}
```

**Solution:** Document pattern, provide helper:
```csharp
// Helper method that captures correctly
events.Subscribe("onKeyPressed", Key.Digit0 + i, i, (index) => {
    SelectItem(index);  // Correctly captures
});
```

#### 2. **Memory Leaks if Not Unsubscribed**

**Problem:**
```csharp
// If game doesn't unsubscribe, subscriptions persist
// Can cause memory leaks or callbacks on disposed objects
```

**Solution:** 
- ✅ `InputSubscription` implements `IDisposable`
- ✅ Store subscriptions in list, dispose in `OnShutdown()`
- Document best practice

#### 3. **String-Based Event Names**

**Current:**
```csharp
events.Subscribe("onKeyDown", Key.W, ...);
```

**Potential Issues:**
- Typos: `"onKeydDown"` (silent failure)
- No IntelliSense
- String allocations (minor)

**Alternative (if desired):**
```csharp
// Could use enum for event types
events.Subscribe(InputEventType.KeyDown, Key.W, ...);
```

## Performance Recommendations

### Current Performance (Good)

- **Closure creation:** Once at startup ✅
- **Event firing:** O(keys_down × subscribers_per_key) ✅
- **String allocation:** ~4-8 per frame (acceptable) ⚠️
- **No per-frame allocations in callbacks** ✅

### Optimizations (If Needed)

1. **Cache event keys** (reduce string allocations)
2. **Use value tuples** for keys (zero allocation)
3. **Batch subscriptions** (if many keys)
4. **Consider struct-based callbacks** (advanced)

## Best Practices for Developers

### ✅ Do This

```csharp
protected override void OnInitialize()
{
    _window = CreateWindow(...);
    
    // Store subscriptions for cleanup
    _inputSubscriptions = new List<InputSubscription>
    {
        _window.Input.Events.Subscribe("onKeyDown", Key.W, () => {
            if (!_gameState.IsPaused)
                _leftPaddlePos.Y -= PADDLE_SPEED * State.DeltaTime;
        }),
        // ... more subscriptions
    };
}

protected override void OnShutdown()
{
    // Clean up subscriptions
    foreach (var sub in _inputSubscriptions)
    {
        sub.Dispose();
    }
    _inputSubscriptions.Clear();
}
```

### ❌ Avoid This

```csharp
// Don't create subscriptions in Update() - creates closures every frame!
protected override void OnUpdate(float deltaTime)
{
    _window.Input.Events.Subscribe(...);  // BAD!
}

// Don't capture loop variables incorrectly
for (int i = 0; i < 10; i++)
{
    events.Subscribe("onKeyPressed", Key.Digit0 + i, () => Use(i));  // BUG!
}
```

## Conclusion

**The pattern is sound!** Closures are created once, not every frame. The only minor optimization would be caching event key strings, but current performance is acceptable for typical game use cases.

**Event timing is correct:** Events fire in Phase 4, before game logic runs, so state mutations happen at the right time.

