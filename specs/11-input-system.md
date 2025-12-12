# 11. Input System

## 11.1 Input Event Flow

```
Hardware Input
      ↓
OS Event Queue
      ↓
winit Event Loop
      ↓
[Rust] Convert to InputEvent
      ↓
[Rust] Invoke callback: extern "C" fn(InputEvent)
      ↓
[C#] InputManager receives event
      ↓
[C#] Update input state
      ↓
[C#] Distribute to:
  ├─ Scene.OnInput()
  ├─ Registered listeners
  └─ Query methods (IsKeyDown, etc.)
```

## 11.2 Input Event Types

```rust
#[repr(C)]
pub struct InputEvent {
    pub event_type: u32,
    pub data: InputEventData,
}

pub const EVENT_KEY: u32 = 1;
pub const EVENT_MOUSE_BUTTON: u32 = 2;
pub const EVENT_MOUSE_MOTION: u32 = 3;
pub const EVENT_MOUSE_WHEEL: u32 = 4;
pub const EVENT_WINDOW: u32 = 5;

#[repr(C)]
pub union InputEventData {
    pub key: KeyEvent,
    pub mouse_button: MouseButtonEvent,
    pub mouse_motion: MouseMotionEvent,
    pub mouse_wheel: MouseWheelEvent,
    pub window: WindowEvent,
}

#[repr(C)]
pub struct KeyEvent {
    pub key_code: u32,
    pub scan_code: u32,
    pub pressed: u8,  // bool as u8
    pub repeat: u8,
}

#[repr(C)]
pub struct MouseButtonEvent {
    pub button: u32,
    pub pressed: u8,
    pub x: f32,
    pub y: f32,
}
```

## 11.3 C# Input Manager

```csharp
public class InputManager
{
    private readonly HashSet<KeyCode> _keysDown = new();
    private readonly HashSet<KeyCode> _keysPressed = new();
    private readonly HashSet<MouseButton> _buttonsDown = new();
    private Vector2 _mousePosition;
    
    internal void ProcessEvent(InputEvent evt)
    {
        switch (evt.EventType)
        {
            case EventType.Key:
                HandleKeyEvent(evt.Data.Key);
                break;
            case EventType.MouseButton:
                HandleMouseButtonEvent(evt.Data.MouseButton);
                break;
            case EventType.MouseMotion:
                HandleMouseMotionEvent(evt.Data.MouseMotion);
                break;
        }
    }
    
    // Query methods
    public bool IsKeyDown(KeyCode key) => _keysDown.Contains(key);
    public bool IsKeyPressed(KeyCode key) => _keysPressed.Contains(key);
    public Vector2 MousePosition => _mousePosition;
    
    internal void EndFrame()
    {
        _keysPressed.Clear();
    }
}
```

