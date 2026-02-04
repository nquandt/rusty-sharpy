# Rusty Sharpy

A cross-platform 2D graphics engine that combines Rust's performance with C#'s developer-friendly APIs.

## What is it?

Rusty Sharpy is a graphics engine built on two layers:
- **Rust kernel** handles GPU rendering, window management, and input via wgpu/OpenGL and winit
- **C# framework** provides a clean API for building games and graphical applications

The two layers communicate through zero-copy FFI using shared command buffers, giving you C#'s ease of use with Rust's performance.

## Platform Support

- Windows, macOS, Linux

## Quick Start

### Prerequisites

- [Rust](https://rustup.rs/) (latest stable)
- [.NET 10+](https://dotnet.microsoft.com/download)

### Build

**Windows:**
```bash
build.bat
```

**macOS/Linux:**
```bash
./build.sh
```

Or manually:
```bash
# 1. Build Rust library
cd src/Engine.Framework.Native/graphics_engine
cargo build --release
cd ../../..

# 2. Build C# solution
dotnet build GraphicsEngine.sln --configuration Release
```

### Run the Demo

```bash
dotnet run --project examples/DemoApp/DemoApp.csproj
```

This launches a Pong game demonstrating rendering, input handling, and game state management.

## Example Code

```csharp
using Engine.Framework;
using Engine.Framework.Frames;

var app = GameApplication.Create();

app.AddWindow("My Game", 1280, 720)
   .AddFrame<MyGameFrame>(WindowDefaultBounds.FullWindow);

app.Run();
```

A frame handles game logic and rendering:

```csharp
class MyGameFrame : WindowFrame
{
    protected override void OnAttach(FrameInputEventBus events)
    {
        events.Subscribe(InputEventNames.OnKeyPressed, Key.Space, Jump);
    }

    protected override void Update(float deltaTime)
    {
        // Update game state
    }

    protected override void Render(Renderer renderer)
    {
        renderer.Clear(Color.CornflowerBlue);
        renderer.DrawRectangle(x, y, width, height, Color.White);
    }
}
```

## Project Structure

```
src/
├── Engine.Framework.Native/    # Internal FFI bindings (not public API)
│   └── graphics_engine/        # Rust rendering kernel
├── Engine.Framework/           # Public C# API
└── Engine.Framework.Html/      # HTML/CSS renderer (experimental)

examples/
├── DemoApp/                    # Pong game demo
└── HtmlDemoApp/                # HTML rendering demo

specs/                          # Architecture documentation
```

## Architecture

### FFI Interop with csbindgen

The Rust-C# boundary uses [csbindgen](https://github.com/Cysharp/csbindgen) to auto-generate type-safe bindings.

#### Memory Layout Guarantees

Rust structs exposed to C# must use `#[repr(C)]` to match C's memory layout:

```rust
#[repr(C)]
#[derive(Copy, Clone, Debug)]
pub struct RectangleData {
    pub x: f32,
    pub y: f32,
    pub width: f32,
    pub height: f32,
    pub color: u32,  // 0xAABBGGRR format
}
```

This guarantees:
- **Predictable field order** - fields laid out in declaration order
- **C-compatible alignment** - matches what C# expects
- **No hidden fields** - no vtables, discriminants, or padding unless explicit

C# mirrors this with `LayoutKind.Explicit` and `[FieldOffset]`:

```csharp
[StructLayout(LayoutKind.Explicit, Size = 20)]
internal struct RectangleData
{
    [FieldOffset(0)] public float x;
    [FieldOffset(4)] public float y;
    [FieldOffset(8)] public float width;
    [FieldOffset(12)] public float height;
    [FieldOffset(16)] public uint color;
}
```

**Why not `LayoutKind.Sequential`?** The CLR's sequential layout uses its own alignment rules which may differ from C. Explicit offsets prevent silent data corruption.

#### Draw Commands

Rendering uses a command pattern where C# writes structured commands to a shared buffer. Commands are defined in Rust:

```rust
// Command type constants
pub const COMMAND_CLEAR: u32 = 0;
pub const COMMAND_RECTANGLE: u32 = 1;
pub const COMMAND_LINE: u32 = 2;
pub const COMMAND_TEXT: u32 = 3;
pub const COMMAND_SPRITE: u32 = 4;

#[repr(C)]
#[derive(Copy, Clone)]
pub struct DrawCommand {
    pub command_type: u32,
    pub data: DrawCommandData,  // All command fields in one struct
}
```

C# writes commands directly to Rust-allocated memory:

```csharp
// C# has a pointer to Rust's command buffer
DrawCommand* commands = context->command_buffer;

// Write a rectangle command
commands[0].command_type = COMMAND_RECTANGLE;
commands[0].data.rect_x = 100.0f;
commands[0].data.rect_y = 50.0f;
commands[0].data.rect_width = 200.0f;
commands[0].data.rect_height = 100.0f;
commands[0].data.rect_color = 0xFF0000FF; // Red
```

The Rust renderer processes commands by type:

```rust
fn process_commands(&mut self, commands: &[DrawCommand]) {
    for cmd in commands {
        match cmd.command_type {
            COMMAND_CLEAR => self.clear(cmd.data.clear_color),
            COMMAND_RECTANGLE => self.draw_rect(&cmd.data),
            COMMAND_TEXT => self.draw_text(&cmd.data),
            // ...
        }
    }
}
```

**Available Commands:**
- `COMMAND_CLEAR` - Clear screen to solid color
- `COMMAND_RECTANGLE` - Draw filled rectangle
- `COMMAND_LINE` - Draw line with thickness
- `COMMAND_TEXT` - Render text with font/size/color
- `COMMAND_SPRITE` - Draw textured sprite with source rect

#### String Passing

Strings cross the FFI boundary as raw pointers + length:

**Rust:**
```rust
#[no_mangle]
pub extern "C" fn window_set_title(
    handle: WindowHandle,
    title: *const u8,
    title_len: usize,
) -> i32 {
    let bytes = unsafe { slice::from_raw_parts(title, title_len) };
    let text = str::from_utf8(bytes)?;
    // Use text...
}
```

**C#:**
```csharp
public void SetTitle(string title)
{
    byte[] utf8 = Encoding.UTF8.GetBytes(title);
    fixed (byte* ptr = utf8)
    {
        NativeMethods.window_set_title(_handle, ptr, (nuint)utf8.Length);
    }
}
```

This avoids marshaling overhead - Rust directly reads C#'s UTF-8 bytes.

#### Build-Time Code Generation

During `cargo build`, `build.rs` runs csbindgen to generate C# bindings:

1. **Scan Rust types** - Finds all `#[repr(C)]` structs and `extern "C"` functions
2. **Generate C# code** - Creates matching structs and P/Invoke declarations
3. **Auto-convert to LibraryImport** - Transforms `DllImport` → `LibraryImport` for better AOT support

The generated bindings are internal-only. The public API wraps them in safe abstractions.

### Two-Project Separation

The native bindings are kept separate from the public API:
- `Engine.Framework.Native` contains generated FFI bindings (internal only)
- `Engine.Framework` provides the safe, public C# API
- Applications reference only `Engine.Framework`, never the native layer directly

### Command Buffer System

Rendering uses a batched command buffer for performance:
1. C# writes draw commands to a Rust-allocated buffer
2. Only 2 FFI calls per frame (begin + end)
3. Rust batches commands by texture/type before GPU submission
4. Zero allocations after initialization

### FFI Safety

All unsafe FFI code is hidden behind safe C# abstractions. Structs crossing the FFI boundary use `#[repr(C)]` in Rust and `LayoutKind.Explicit` in C# to guarantee memory layout compatibility.

## Key Features

- **Zero-copy rendering**: Direct memory writes, no data marshaling
- **Input system**: Event-based with support for keyboard, mouse, and gamepad
- **Frame-based architecture**: Composable UI components with their own input/render logic
- **HTML/CSS renderer**: Experimental support for HTML-based UIs
- **Hot-path optimization**: Command batching, texture atlasing, buffer reuse

## Documentation

See the `specs/` directory for detailed architecture documentation:
- [Executive Summary](specs/01-executive-summary.md)
- [Architecture Overview](specs/02-architecture-overview.md)
- [FFI Boundary Design](specs/07-ffi-boundary-design.md)
- [Command Buffer System](specs/09-command-buffer-system.md)

For AI agents working on this project, see [AGENTS.md](AGENTS.md).

## Development

### Running Tests

```bash
# Rust tests
cd src/Engine.Framework.Native/graphics_engine
cargo test

# C# tests
dotnet test tests/Engine.Framework.Tests
```

### Debugging

Enable verbose logging in the Rust kernel:
```bash
cd src/Engine.Framework.Native/graphics_engine
cargo build --features verbose-logging
```

### FFI Bindings

Bindings are auto-generated using [csbindgen](https://github.com/Cysharp/csbindgen) and automatically converted from `DllImport` to `LibraryImport` for better performance. See [Engine.Framework.Native/README.md](src/Engine.Framework.Native/README.md) for details.