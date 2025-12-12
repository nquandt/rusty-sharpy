# 18. Appendices

## 18.1 Key Decisions

| Decision | Rationale |
|----------|-----------|
| Rust for kernel | Cross-platform, safe, high-performance |
| C# for framework | Developer-friendly, productive, .NET ecosystem |
| wgpu for graphics | Modern, cross-platform, Vulkan/Metal/DX12 |
| Command buffer pattern | Minimal FFI, batching, zero-copy |
| C# owns game loop | Flexibility, idiomatic, extensible |
| LibraryImport | Modern, AOT-friendly, performant (preferred over DllImport) |

## 18.2 References

- [winit documentation](https://docs.rs/winit)
- [wgpu documentation](https://docs.rs/wgpu)
- [csbindgen repository](https://github.com/Cysharp/csbindgen)
- [LibraryImport documentation](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke-source-generation)
- [Rust FFI guide](https://doc.rust-lang.org/nomicon/ffi.html)

## 18.3 Example Projects

### Flappy Bird Clone

```csharp
class FlappyBird : GameApplication
{
    protected override void OnInitialize()
    {
        var window = CreateWindow("Flappy Bird", 800, 600);
        window.SetScene(new GameScene());
    }
}

class GameScene : Scene
{
    private Bird _bird;
    private List<Pipe> _pipes;
    private int _score;
    
    protected override void OnLoad()
    {
        _bird = new Bird { Position = new Vector2(100, 300) };
        _pipes = new List<Pipe>();
    }
    
    public override void OnUpdate(float deltaTime)
    {
        _bird.Update(deltaTime);
        UpdatePipes(deltaTime);
        CheckCollisions();
    }
    
    public override void OnRender(Renderer renderer)
    {
        renderer.Clear(Color.SkyBlue);
        _bird.Draw(renderer);
        foreach (var pipe in _pipes)
            pipe.Draw(renderer);
        renderer.DrawText($"Score: {_score}", 10, 10, 32, Color.White);
    }
}
```

## 18.4 Performance Benchmarks

Target metrics for final release:

| Scenario | Draw Calls | Frame Time | Memory |
|----------|-----------|------------|--------|
| Empty scene | 0 | < 1ms | 1 MB |
| 1000 rectangles | 1 | < 2ms | 1 MB |
| 1000 sprites (10 textures) | 10 | < 3ms | 5 MB |
| Complex scene (mixed) | 50 | < 5ms | 10 MB |

## 18.5 Testing Strategy

```csharp
// Unit tests (C#)
[Fact]
public void Renderer_DrawRectangle_AddsCommandToBuffer()
{
    // Arrange
    var context = CreateTestContext();
    using var renderer = new Renderer(context);
    
    // Act
    renderer.DrawRectangle(10, 20, 100, 50, Color.Red);
    
    // Assert
    Assert.Equal(1, context->command_count);
    Assert.Equal(CommandType.Rectangle, context->commands[0].Type);
}
```

```rust
// Integration tests (Rust) - tests/integration_tests.rs
// These test the public FFI API as external users would
use graphics_engine::{window_create, WindowConfig, ERROR_SUCCESS};

#[test]
fn test_window_creation() {
    let config = WindowConfig {
        title: b"Test\0".as_ptr(),
        title_len: 4,
        width: 800,
        height: 600,
        resizable: true,
        vsync: true,
    };
    
    let handle = window_create(config);
    assert_ne!(handle.value, 0);
}

#[test]
fn test_struct_layout_compatibility() {
    // Verify struct sizes match C# definitions
    assert_eq!(std::mem::size_of::<WindowConfig>(), expected_size);
}
```

```rust
// Unit tests (Rust) - src/lib.rs or src/module.rs
// These test internal implementation details
#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_internal_helper_function() {
        // Test private implementation details
    }
}
```

