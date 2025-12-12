# 5. Rust Kernel Layer

## 5.1 Module Structure

```
graphics_engine/
├── src/
│   ├── lib.rs              # FFI exports
│   ├── window.rs           # Window management (winit)
│   ├── renderer.rs         # Rendering backend (wgpu/OpenGL)
│   ├── command_buffer.rs   # Command processing
│   ├── input.rs            # Input handling
│   ├── resources.rs        # GPU resource management
│   └── platform/           # Platform-specific code
│       ├── mod.rs
│       ├── desktop.rs      # Windows/macOS/Linux
│       ├── mobile.rs       # iOS/Android
│       └── web.rs          # WebAssembly
├── Cargo.toml
└── build.rs                # csbindgen integration
```

## 5.2 Core Types (FFI-Safe)

```rust
// All types must be repr(C) for FFI safety

/// Window handle - opaque pointer
#[repr(C)]
pub struct WindowHandle(u32);

/// Window configuration
#[repr(C)]
pub struct WindowConfig {
    pub title: *const u8,
    pub title_len: usize,
    pub width: u32,
    pub height: u32,
    pub resizable: bool,
    pub vsync: bool,
}

/// Render context - shared with C#
#[repr(C)]
pub struct RenderContext {
    pub command_buffer: *mut DrawCommand,
    pub command_capacity: usize,
    pub command_count: usize,
}

/// Draw command enumeration
#[repr(C)]
pub struct DrawCommand {
    pub command_type: u32,
    pub data: DrawCommandData,
}

/// Command data union
#[repr(C)]
pub union DrawCommandData {
    pub rectangle: RectangleData,
    pub text: TextData,
    pub sprite: SpriteData,
    pub line: LineData,
}

/// Rectangle draw command
#[repr(C)]
#[derive(Copy, Clone)]
pub struct RectangleData {
    pub x: f32,
    pub y: f32,
    pub width: f32,
    pub height: f32,
    pub color: u32,  // RGBA packed
}

/// Text draw command
#[repr(C)]
#[derive(Copy, Clone)]
pub struct TextData {
    pub x: f32,
    pub y: f32,
    pub text_ptr: *const u8,
    pub text_len: usize,
    pub font_size: f32,
    pub color: u32,
}

/// Sprite draw command
#[repr(C)]
#[derive(Copy, Clone)]
pub struct SpriteData {
    pub x: f32,
    pub y: f32,
    pub width: f32,
    pub height: f32,
    pub texture_id: u32,
    pub source_x: f32,
    pub source_y: f32,
    pub source_width: f32,
    pub source_height: f32,
}

/// Input event
#[repr(C)]
pub struct InputEvent {
    pub event_type: u32,
    pub data: InputEventData,
}

#[repr(C)]
pub union InputEventData {
    pub key: KeyEvent,
    pub mouse_button: MouseButtonEvent,
    pub mouse_motion: MouseMotionEvent,
    pub window: WindowEvent,
}
```

## 5.3 FFI Surface (lib.rs)

```rust
// ============================================================================
// INITIALIZATION
// ============================================================================

/// Initialize the graphics engine
/// Returns 0 on success, negative error code on failure
#[no_mangle]
pub extern "C" fn engine_initialize() -> i32 {
    // Platform-specific initialization
    // Setup logging, graphics context, etc.
}

/// Shutdown the graphics engine
/// Cleanup all resources
#[no_mangle]
pub extern "C" fn engine_shutdown() {
    // Cleanup
}

// ============================================================================
// WINDOW MANAGEMENT
// ============================================================================

/// Create a new window
/// Returns window handle (0 is invalid)
#[no_mangle]
pub extern "C" fn window_create(config: WindowConfig) -> WindowHandle {
    // Create window via winit
}

/// Destroy a window
/// Returns 0 on success
#[no_mangle]
pub extern "C" fn window_destroy(handle: WindowHandle) -> i32 {
    // Cleanup window resources
}

/// Poll window events
/// callback is invoked for each event
/// Returns false if window should close
#[no_mangle]
pub extern "C" fn window_poll_events(
    handle: WindowHandle,
    callback: extern "C" fn(InputEvent),
) -> bool {
    // Process winit event loop
}

/// Set window title
#[no_mangle]
pub extern "C" fn window_set_title(
    handle: WindowHandle,
    title: *const u8,
    title_len: usize,
) -> i32 {
    // Update window title
}

/// Get window size
#[no_mangle]
pub extern "C" fn window_get_size(
    handle: WindowHandle,
    width: *mut u32,
    height: *mut u32,
) -> i32 {
    // Query window dimensions
}

// ============================================================================
// RENDERING
// ============================================================================

/// Begin a new frame
/// Returns pointer to command buffer
#[no_mangle]
pub extern "C" fn window_begin_frame(
    handle: WindowHandle,
) -> *mut RenderContext {
    // Clear command buffer
    // Return pointer for C# to write to
}

/// End frame and present
/// Processes all commands in buffer
#[no_mangle]
pub extern "C" fn window_end_frame(handle: WindowHandle) {
    // Process command buffer
    // Batch by type
    // Submit to GPU
    // Present frame
}

// ============================================================================
// RESOURCE MANAGEMENT
// ============================================================================

/// Load texture from file
/// Returns texture handle (0 is invalid)
#[no_mangle]
pub extern "C" fn texture_load(
    path: *const u8,
    path_len: usize,
) -> u32 {
    // Load image file
    // Upload to GPU
    // Return handle
}

/// Load texture from memory
#[no_mangle]
pub extern "C" fn texture_load_from_memory(
    data: *const u8,
    data_len: usize,
    width: u32,
    height: u32,
) -> u32 {
    // Upload raw pixel data to GPU
}

/// Unload texture
#[no_mangle]
pub extern "C" fn texture_unload(texture_id: u32) -> i32 {
    // Free GPU resources
}

/// Load font
#[no_mangle]
pub extern "C" fn font_load(
    path: *const u8,
    path_len: usize,
    size: f32,
) -> u32 {
    // Load font file
    // Rasterize glyphs
    // Return handle
}

/// Unload font
#[no_mangle]
pub extern "C" fn font_unload(font_id: u32) -> i32 {
    // Free font resources
}
```

## 5.4 Rendering Backend Architecture

The rendering backend is abstracted to support multiple graphics APIs:

```rust
// Trait for graphics backend
trait GraphicsBackend {
    fn begin_frame(&mut self);
    fn process_commands(&mut self, commands: &[DrawCommand]);
    fn present(&mut self);
}

// Implementations
struct WgpuBackend { /* ... */ }
struct OpenGLBackend { /* ... */ }

// Select at runtime based on platform
fn create_backend(platform: Platform) -> Box<dyn GraphicsBackend> {
    match platform {
        Platform::Desktop => Box::new(WgpuBackend::new()),
        Platform::Mobile => Box::new(WgpuBackend::new()),
        Platform::Web => Box::new(WgpuBackend::new()),
    }
}
```

## 5.5 Command Buffer Processing

```rust
impl Renderer {
    fn process_commands(&mut self, commands: &[DrawCommand]) {
        // Batch commands by type for efficiency
        let mut rectangles = Vec::new();
        let mut sprites = Vec::new();
        let mut text = Vec::new();
        
        for cmd in commands {
            match cmd.command_type {
                COMMAND_RECTANGLE => {
                    rectangles.push(unsafe { cmd.data.rectangle });
                }
                COMMAND_SPRITE => {
                    sprites.push(unsafe { cmd.data.sprite });
                }
                COMMAND_TEXT => {
                    text.push(unsafe { cmd.data.text });
                }
                _ => {}
            }
        }
        
        // Render each batch
        self.render_rectangles(&rectangles);
        self.render_sprites(&sprites);
        self.render_text(&text);
    }
}
```

