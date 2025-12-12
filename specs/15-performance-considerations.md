# 15. Performance Considerations

## 15.1 Performance Targets

| Metric | Target | Notes |
|--------|--------|-------|
| Frame Time | < 16.6ms | 60 FPS |
| FFI Overhead | < 10μs/frame | Negligible |
| Draw Calls | < 100/frame | Batching critical |
| Memory Allocations | 0/frame | Reuse buffers |
| Command Buffer | 10,000 commands | 640 KB |

## 15.2 Optimization Strategies

### Command Batching

```rust
// Bad: One draw call per sprite (100 sprites = 100 draw calls)
for sprite in sprites {
    gpu.draw_sprite(sprite);
}

// Good: Batch by texture (100 sprites, 5 textures = 5 draw calls)
for (texture_id, sprites) in sprites.group_by_texture() {
    gpu.bind_texture(texture_id);
    gpu.draw_sprites_batch(&sprites);
}
```

### Zero-Copy Transfer

```csharp
// Bad: Copy data across FFI
var commands = new DrawCommand[1000];
// ... fill commands ...
NativeMethods.submit_commands(commands, 1000);  // Copies array

// Good: Write directly to shared buffer
using var renderer = new Renderer(context);
for (int i = 0; i < 1000; i++)
{
    renderer.DrawRectangle(...);  // Writes to Rust memory
}
// Dispose sets count, no copy
```

## 15.3 Memory Layout

All structs should be cache-friendly:

```rust
// Good: 64 bytes, cache line aligned
#[repr(C, align(64))]
pub struct DrawCommand {
    pub command_type: u32,
    pub data: DrawCommandData,
}

// Bad: Pointer chasing
pub struct DrawCommand {
    pub command_type: u32,
    pub data: Box<DrawCommandData>,  // Heap allocation!
}
```

