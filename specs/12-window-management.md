# 12. Window Management

## 12.1 Multi-Window Support

```csharp
public class MyGame : GameApplication
{
    protected override void OnInitialize()
    {
        // Main game window
        var gameWindow = CreateWindow("Game", 1280, 720);
        gameWindow.SetScene(new GameScene());
        
        // Editor/debug window
        var editorWindow = CreateWindow("Editor", 800, 600);
        editorWindow.SetScene(new EditorScene());
    }
}
```

Each window:
- Has its own command buffer
- Has its own input state
- Renders independently
- Can have different scenes

## 12.2 Window Events

```rust
#[repr(C)]
pub struct WindowEvent {
    pub event_type: u32,
    pub data: WindowEventData,
}

pub const WINDOW_RESIZED: u32 = 1;
pub const WINDOW_MOVED: u32 = 2;
pub const WINDOW_CLOSE_REQUESTED: u32 = 3;
pub const WINDOW_FOCUS_CHANGED: u32 = 4;

#[repr(C)]
pub union WindowEventData {
    pub resized: ResizedData,
    pub moved: MovedData,
    pub focus: FocusData,
}
```

