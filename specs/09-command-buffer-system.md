# 9. Command Buffer System

## 9.1 Design Rationale

The command buffer is the core of our rendering architecture. It enables:
- **Zero-copy data transfer** between C# and Rust
- **Batching** of draw calls for GPU efficiency
- **Minimal FFI crossings** (1-2 per frame instead of hundreds)

## 9.2 Command Buffer Layout

```
┌─────────────────────────────────────────────────┐
│             RenderContext                       │
├─────────────────────────────────────────────────┤
│  command_buffer: *mut DrawCommand               │ ← Shared pointer
│  command_capacity: 10000                        │
│  command_count: 0                               │
└─────────────────────────────────────────────────┘
                    ↓ (points to)
┌─────────────────────────────────────────────────┐
│         Command Buffer (Rust heap)              │
├─────────────────────────────────────────────────┤
│  [0] DrawCommand { type: Rectangle, ... }      │
│  [1] DrawCommand { type: Text, ... }           │
│  [2] DrawCommand { type: Sprite, ... }         │
│  [3] DrawCommand { type: Rectangle, ... }      │
│  ...                                            │
│  [9999] DrawCommand { unused }                 │
└─────────────────────────────────────────────────┘
        ↑ C# writes directly here (unsafe)
```

## 9.3 Command Types

```rust
// Command type constants
pub const COMMAND_CLEAR: u32 = 0;
pub const COMMAND_RECTANGLE: u32 = 1;
pub const COMMAND_LINE: u32 = 2;
pub const COMMAND_TEXT: u32 = 3;
pub const COMMAND_SPRITE: u32 = 4;

#[repr(C)]
pub struct DrawCommand {
    pub command_type: u32,
    pub data: DrawCommandData,
}

// 64 bytes total per command
#[repr(C)]
pub union DrawCommandData {
    pub clear: ClearData,           // 4 bytes
    pub rectangle: RectangleData,   // 20 bytes
    pub line: LineData,             // 24 bytes
    pub text: TextData,             // 32 bytes
    pub sprite: SpriteData,         // 40 bytes
}
```

## 9.4 Buffer Lifecycle

```
Frame N:
  1. Rust calls window_begin_frame()
     - Resets command_count = 0
     - Returns RenderContext pointer
  
  2. C# creates Span<DrawCommand> from pointer
     - Wraps in Renderer object
  
  3. C# makes draw calls
     - Each call writes DrawCommand to buffer
     - Increments local counter
  
  4. C# disposes Renderer
     - Sets context->command_count
  
  5. Rust calls window_end_frame()
     - Reads commands [0..command_count]
     - Processes and renders
     - Presents frame

Frame N+1:
  - Buffer reused (no allocation)
```

## 9.5 Performance Characteristics

- **Buffer Size**: 10,000 commands = 640 KB (fits in L2 cache)
- **Zero Allocations**: Buffer reused every frame
- **Zero Copies**: C# writes directly to Rust memory
- **Cache Friendly**: Linear memory access pattern
- **FFI Crossings**: 2 per frame (begin + end)

