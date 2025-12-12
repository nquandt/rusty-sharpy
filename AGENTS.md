# AGENTS.md - AI Agent Guidelines for Rusty Sharpy

This document provides guidance for AI agents working on the Rusty Sharpy graphics engine project. It outlines the project structure, coding standards, architectural principles, and best practices.

## Project Overview

Rusty Sharpy is a cross-platform 2D graphics rendering engine with:
- **Rust kernel** for high-performance rendering (wgpu/OpenGL)
- **C# framework** for developer-friendly APIs
- **Zero-copy FFI** via shared command buffers
- **Cross-platform** support (Windows, macOS, Linux, iOS, Android, WebAssembly)

## Architecture Principles

### 1. Separation of Concerns

**Rust Kernel Responsibilities:**
- Graphics API interfacing (wgpu/OpenGL)
- Window lifecycle management (winit)
- GPU resource management
- Command buffer execution
- Platform abstraction

**C# Framework Responsibilities:**
- Application lifecycle
- Game loop structure
- High-level rendering API
- Scene management
- Developer-facing abstractions

**Never mix these concerns.** Rust should never contain game logic, and C# should never directly access GPU resources.

### 2. FFI Design Rules

When working with FFI boundaries:

1. **Always use `#[repr(C)]`** for Rust structs exposed to C#
2. **Use blittable types only**: `i32`, `u32`, `f32`, `f64`, `*const T`, `*mut T`
3. **Never pass Rust types** like `String`, `Vec<T>`, `Option<T>` across FFI
4. **Strings**: Pass as `*const u8` + `usize` length, UTF-8 encoded
5. **Error handling**: Return error codes (i32), never panic across FFI
6. **Memory ownership**: Rust allocates buffers, C# writes to them, Rust frees them
7. **⚠️ CRITICAL - Memory Layout**: Struct layouts MUST match exactly. Use `[StructLayout(LayoutKind.Explicit)]` with `[FieldOffset]` in C# to guarantee compatibility with Rust's `#[repr(C)]`. `LayoutKind.Sequential` does NOT guarantee C-compatible layout and can cause silent data corruption.

### 3. Command Buffer Pattern

The command buffer is the core performance optimization:

- **Zero-copy**: C# writes directly to Rust-allocated memory
- **Batching**: Commands are processed in batches by type/texture
- **Minimal FFI crossings**: Only 2 per frame (begin + end)
- **Buffer reuse**: Same buffer reused every frame, no allocations

When adding new draw commands:
1. Add command type constant in Rust
2. Add data struct with `#[repr(C)]`
3. Add to `DrawCommandData` union
4. Implement batching logic in Rust
5. Add C# API method that writes to buffer

### 4. Performance Guidelines

- **Target**: < 16.6ms per frame (60 FPS)
- **Zero allocations per frame**: Reuse buffers
- **Batch draw calls**: Group by texture/type
- **Cache-friendly layouts**: Use `#[repr(C, align(64))]` for hot paths
- **Avoid pointer chasing**: Prefer inline data over indirection

## Code Organization

### Rust Project Structure

```
graphics_engine/
├── src/
│   ├── lib.rs              # FFI exports only
│   ├── window.rs           # Window management
│   ├── renderer.rs         # Rendering backend
│   ├── command_buffer.rs   # Command processing
│   ├── input.rs            # Input handling
│   ├── resources.rs        # GPU resource management
│   └── platform/           # Platform-specific code
│       ├── mod.rs
│       ├── desktop.rs
│       ├── mobile.rs
│       └── web.rs
├── Cargo.toml
└── build.rs                # csbindgen integration
```

### C# Project Structure

**IMPORTANT: Encapsulation Pattern**

Native bindings MUST be in a separate project with `internal` visibility, and the public API in another project. This ensures:
- Unsafe FFI code is never directly accessible
- Only safe abstractions are public
- Better separation of concerns
- Easier maintenance and testing

```
Engine.Framework.Native/          # Internal bindings project
├── Generated/
│   └── NativeMethods.g.cs         # Auto-generated, INTERNAL only
└── Engine.Framework.Native.csproj

Engine.Framework/                  # Public API project
├── Core/
│   ├── GameApplication.cs         # Public API
│   ├── Window.cs                  # Public API
│   └── Scene.cs                   # Public API
├── Graphics/
│   ├── Renderer.cs                # Public API
│   ├── Camera.cs                  # Public API
│   └── Color.cs                   # Public API
├── Input/
│   ├── InputManager.cs            # Public API
│   └── Keyboard.cs                # Public API
├── Math/
│   └── Vector2.cs                 # Public API
├── Resources/
│   └── ResourceManager.cs         # Public API
└── Engine.Framework.csproj        # References Engine.Framework.Native

YourApp/                           # Application project
├── Program.cs
└── YourApp.csproj                 # References Engine.Framework only
```

## Coding Standards

### Rust Code Style

- Use `rustfmt` default settings
- Prefer `snake_case` for functions and variables
- Use `PascalCase` for types (even FFI types)
- Document all public FFI functions with `///` comments
- Use `unsafe` blocks only when necessary, document why

```rust
/// Creates a new window with the specified configuration.
/// Returns a window handle (0 is invalid).
/// 
/// # Safety
/// The config.title pointer must be valid for config.title_len bytes.
#[no_mangle]
pub extern "C" fn window_create(config: WindowConfig) -> WindowHandle {
    // Implementation
}
```

### C# Code Style

- Follow C# naming conventions (PascalCase for public members)
- Use XML documentation comments (`///`) for public APIs
- Hide unsafe code behind safe abstractions
- Use `using` statements for IDisposable resources
- Prefer `readonly` fields where possible

```csharp
/// <summary>
/// Draws a filled rectangle at the specified position.
/// </summary>
/// <param name="x">X coordinate of the top-left corner</param>
/// <param name="y">Y coordinate of the top-left corner</param>
/// <param name="width">Width of the rectangle</param>
/// <param name="height">Height of the rectangle</param>
/// <param name="color">Fill color</param>
public void DrawRectangle(float x, float y, float width, float height, Color color)
{
    // Implementation
}
```

## Common Patterns

### Adding a New Draw Command

1. **Rust side** (`src/command_buffer.rs`):
```rust
pub const COMMAND_NEW_SHAPE: u32 = 5;

#[repr(C)]
#[derive(Copy, Clone)]
pub struct NewShapeData {
    pub x: f32,
    pub y: f32,
    pub radius: f32,
    pub color: u32,
}

// Add to DrawCommandData union
#[repr(C)]
pub union DrawCommandData {
    // ... existing fields
    pub new_shape: NewShapeData,
}
```

2. **Rust processing** (`src/renderer.rs`):
```rust
fn process_commands(&mut self, commands: &[DrawCommand]) {
    let mut new_shapes = Vec::new();
    
    for cmd in commands {
        match cmd.command_type {
            COMMAND_NEW_SHAPE => {
                new_shapes.push(unsafe { cmd.data.new_shape });
            }
            // ... other commands
        }
    }
    
    self.render_new_shapes(&new_shapes);
}
```

3. **C# side** (`Graphics/Renderer.cs`):
```csharp
public void DrawNewShape(float x, float y, float radius, Color color)
{
    ref var cmd = ref _commands[_commandCount++];
    cmd.command_type = CommandType.NewShape;
    cmd.data.new_shape = new NewShapeData
    {
        x = x,
        y = y,
        radius = radius,
        color = color.ToUInt32()
    };
}
```

### Adding a New Resource Type

1. **Rust FFI** (`src/lib.rs`):
```rust
#[no_mangle]
pub extern "C" fn new_resource_create(
    data: *const u8,
    data_len: usize,
) -> u32 {
    // Load resource, return handle
}

#[no_mangle]
pub extern "C" fn new_resource_destroy(handle: u32) -> i32 {
    // Cleanup
}
```

2. **C# wrapper** (`Resources/NewResource.cs`):
```csharp
public class NewResource : IDisposable
{
    internal uint Id { get; }
    
    public NewResource(byte[] data)
    {
        unsafe
        {
            fixed (byte* ptr = data)
            {
                Id = NativeMethods.new_resource_create(ptr, (nuint)data.Length);
            }
        }
    }
    
    public void Dispose()
    {
        NativeMethods.new_resource_destroy(Id);
    }
}
```

## Testing Guidelines

### Rust Tests

Rust has two standard test organization patterns:

1. **Unit Tests** - Co-located in `src/` modules using `#[cfg(test)] mod tests { ... }`
   - Test private implementation details
   - Test individual functions/modules
   - Standard practice for small, focused tests
   - Only compiled when running tests (`cargo test`)

2. **Integration Tests** - Separate files in `tests/` directory
   - Test public API as external users would
   - Each file is compiled as a separate binary
   - Better for FFI testing (tests the actual exported functions)
   - Can test cross-language compatibility

**For FFI libraries, prefer integration tests** because they:
- Test the actual exported functions (not internal helpers)
- Verify the public API works correctly
- Can test memory layout compatibility
- Better match how the library is actually used

```rust
// tests/integration_tests.rs - Integration tests
use graphics_engine::{window_create, WindowConfig, WindowHandle, ERROR_SUCCESS};

#[test]
fn test_add_basic() {
    let result = calculator_add(5, 3);
    assert_eq!(result.error_code, ERROR_SUCCESS);
    assert_eq!(result.result, 8);
}

#[test]
fn test_struct_size() {
    // Verify struct size matches C# definition
    assert_eq!(std::mem::size_of::<CalculatorResult>(), 8);
}
```

```rust
// src/lib.rs - Unit tests (for internal helpers only)
#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_internal_helper() {
        // Test private implementation details
    }
}
```

### C# Tests

- Use xUnit or NUnit
- Test public APIs only
- Mock FFI calls when testing high-level logic
- Integration tests for full rendering pipeline

```csharp
[Fact]
public void Renderer_DrawRectangle_AddsCommand()
{
    // Arrange
    var context = CreateTestContext();
    using var renderer = new Renderer(context);
    
    // Act
    renderer.DrawRectangle(10, 20, 100, 50, Color.Red);
    
    // Assert
    Assert.Equal(1, context->command_count);
}
```

## Error Handling

### Rust Error Handling

- Return error codes (`i32`) from FFI functions
- Use `Result<T, E>` internally, convert to error codes at FFI boundary
- Log errors using `log` crate, never panic across FFI
- Define error constants:

```rust
pub const ERROR_SUCCESS: i32 = 0;
pub const ERROR_INVALID_HANDLE: i32 = -1;
pub const ERROR_OUT_OF_MEMORY: i32 = -2;
pub const ERROR_INVALID_PARAMETER: i32 = -3;
```

### C# Error Handling

- Convert error codes to exceptions
- Provide clear, actionable error messages
- Never expose raw error codes to developers

```csharp
public static void SomeOperation()
{
    var result = NativeMethods.some_operation();
    if (result != 0)
    {
        throw new EngineException(
            $"Operation failed: {GetErrorMessage(result)}");
    }
}
```

## Platform-Specific Code

Use conditional compilation for platform differences:

```rust
#[cfg(target_os = "windows")]
mod windows_impl {
    // Windows-specific code
}

#[cfg(target_os = "macos")]
mod macos_impl {
    // macOS-specific code
}

#[cfg(target_arch = "wasm32")]
mod web_impl {
    // WebAssembly-specific code
}
```

## Documentation Requirements

### For New Features

1. Update relevant spec file in `specs/` directory
2. Add XML documentation to C# public APIs
3. Add rustdoc comments to Rust public FFI functions
4. Update examples if applicable
5. Add to changelog

### Code Comments

- Explain **why**, not **what** (code should be self-documenting)
- Document unsafe blocks and FFI boundaries
- Explain performance-critical decisions
- Note platform-specific behavior

## Common Pitfalls to Avoid

1. **❌ Don't pass Rust `String` across FFI**
   - ✅ Use `*const u8` + length

2. **❌ Don't allocate in hot paths**
   - ✅ Reuse buffers, pre-allocate

3. **❌ Don't panic across FFI**
   - ✅ Return error codes

4. **❌ Don't expose unsafe code to developers**
   - ✅ Wrap in safe abstractions
   - ✅ Use separate projects: Native (internal) + Framework (public)

5. **❌ Don't mix game logic with rendering**
   - ✅ Keep Rust kernel pure

6. **❌ Don't forget to update command buffer capacity**
   - ✅ Check buffer bounds in C#

7. **❌ Don't ignore platform differences**
   - ✅ Use conditional compilation

8. **❌ Don't put NativeMethods in the same project as public API**
   - ✅ Use `Engine.Framework.Native` (internal) + `Engine.Framework` (public)
   - ✅ Use `InternalsVisibleTo` to allow Framework to access Native internals
   - ✅ Applications reference only Framework, never Native directly

9. **❌ Don't use DllImport when LibraryImport is available**
   - ✅ Use `LibraryImport` for better performance and AOT support (.NET 7+)
   - ✅ Note: csbindgen doesn't support LibraryImport yet, so manually convert after generation
   - ✅ Use `[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]` for C calling convention

10. **❌ Don't use LayoutKind.Sequential for FFI structs**
    - ✅ Use `LayoutKind.Explicit` with `[FieldOffset]` for guaranteed C-compatible layout
    - ✅ `Sequential` uses CLR alignment rules which may differ from C alignment
    - ✅ Explicit offsets prevent silent data corruption from layout mismatches
    - ✅ Always verify struct sizes match between Rust and C#
    - ✅ Test on multiple platforms (x86, x64, ARM) to catch layout issues

## Getting Help

When stuck:

1. Check the relevant spec file in `specs/` directory
2. Review existing similar implementations
3. Consult FFI documentation (see specs/18-appendices.md)
4. Test incrementally - don't build everything at once

## Quick Reference

### FFI Type Mapping

| Rust | C# |
|------|-----|
| `i32` | `int` |
| `u32` | `uint` |
| `f32` | `float` |
| `*const u8` | `byte*` (unsafe) |
| `#[repr(C)] struct` | `[StructLayout(Explicit)] struct` with `[FieldOffset]` |

### Command Buffer Lifecycle

1. `window_begin_frame()` → Returns `RenderContext*`
2. C# creates `Renderer` from context
3. C# writes commands to buffer
4. `Renderer.Dispose()` → Sets `command_count`
5. `window_end_frame()` → Processes commands

### Memory Ownership

- **Rust allocates**: Command buffers, GPU resources
- **C# writes**: Command buffer (via pointer)
- **Rust frees**: On window destruction or explicit cleanup
- **C# manages**: High-level objects, caches

---

**Remember**: The goal is to provide a fast, safe, and developer-friendly graphics engine. When in doubt, prioritize safety and clarity over micro-optimizations.

