//! Graphics Engine - Rust FFI Library
//! 
//! This library provides a cross-platform 2D graphics rendering engine
//! following the Rusty Sharpy patterns.

mod renderer;
mod window;
mod input;
mod texture;

// ============================================================================
// ERROR CODES
// ============================================================================

/// Success - operation completed successfully
pub const ERROR_SUCCESS: i32 = 0;

/// Invalid parameter provided
pub const ERROR_INVALID_PARAMETER: i32 = -1;

/// Invalid handle provided
pub const ERROR_INVALID_HANDLE: i32 = -2;

/// Operation failed
pub const ERROR_FAILED: i32 = -3;

// ============================================================================
// FFI TYPES
// ============================================================================

/// Window handle - opaque identifier
#[repr(C)]
#[derive(Copy, Clone, Debug, PartialEq, Eq)]
pub struct WindowHandle {
    /// Window ID (0 is invalid)
    pub value: u32,
}

/// Window configuration for creation
#[repr(C)]
pub struct WindowConfig {
    /// Window title (UTF-8 encoded)
    pub title: *const u8,
    /// Length of title in bytes
    pub title_len: usize,
    /// Window width in pixels
    pub width: u32,
    /// Window height in pixels
    pub height: u32,
    /// Whether window is resizable
    pub resizable: bool,
    /// Whether VSync is enabled (not yet implemented)
    pub vsync: bool,
}

// ============================================================================
// INPUT EVENT TYPES
// ============================================================================

/// Input event type constants
pub const EVENT_KEY: u32 = 1;
pub const EVENT_MOUSE_BUTTON: u32 = 2;
pub const EVENT_MOUSE_MOTION: u32 = 3;
pub const EVENT_MOUSE_WHEEL: u32 = 4;
pub const EVENT_WINDOW: u32 = 5;

/// Key event data
#[repr(C)]
#[derive(Copy, Clone, Debug)]
pub struct KeyEvent {
    /// Key code (scan code or logical key code)
    pub key_code: u32,
    /// Physical scan code from keyboard
    pub scan_code: u32,
    /// Whether key is pressed (1) or released (0)
    pub pressed: u8,
    /// Whether this is a key repeat event (1) or initial press (0)
    pub repeat: u8,
    /// Padding to align struct
    _padding: [u8; 2],
}

/// Mouse button event data
#[repr(C)]
#[derive(Copy, Clone, Debug)]
pub struct MouseButtonEvent {
    /// Button ID (0=left, 1=right, 2=middle, etc.)
    pub button: u32,
    /// Whether button is pressed (1) or released (0)
    pub pressed: u8,
    /// X position in window coordinates
    pub x: f32,
    /// Y position in window coordinates
    pub y: f32,
}

/// Mouse motion event data
#[repr(C)]
#[derive(Copy, Clone, Debug)]
pub struct MouseMotionEvent {
    /// X position in window coordinates
    pub x: f32,
    /// Y position in window coordinates
    pub y: f32,
    /// X delta (movement since last event)
    pub delta_x: f32,
    /// Y delta (movement since last event)
    pub delta_y: f32,
}

/// Mouse wheel event data
#[repr(C)]
#[derive(Copy, Clone, Debug)]
pub struct MouseWheelEvent {
    /// X scroll delta
    pub delta_x: f32,
    /// Y scroll delta
    pub delta_y: f32,
}

/// Window event data
#[repr(C)]
#[derive(Copy, Clone, Debug)]
pub struct WindowEventData {
    /// Window event type (resize, focus, etc.)
    pub event_type: u32,
    /// Width (for resize events)
    pub width: u32,
    /// Height (for resize events)
    pub height: u32,
    /// Padding
    _padding: [u8; 4],
}

/// Input event data union - matches spec
#[repr(C)]
#[derive(Copy, Clone, Debug)]
pub struct InputEventData {
    /// Key event data (when event_type == EVENT_KEY)
    pub key: KeyEvent,
    /// Mouse button event data (when event_type == EVENT_MOUSE_BUTTON)
    pub mouse_button: MouseButtonEvent,
    /// Mouse motion event data (when event_type == EVENT_MOUSE_MOTION)
    pub mouse_motion: MouseMotionEvent,
    /// Mouse wheel event data (when event_type == EVENT_MOUSE_WHEEL)
    pub mouse_wheel: MouseWheelEvent,
    /// Window event data (when event_type == EVENT_WINDOW)
    pub window: WindowEventData,
}

/// Input event - matches spec
#[repr(C)]
#[derive(Copy, Clone, Debug)]
pub struct InputEvent {
    /// Event type (EVENT_KEY, EVENT_MOUSE_BUTTON, etc.)
    pub event_type: u32,
    /// Event data (union of all event types)
    pub data: InputEventData,
}

// ============================================================================
// RENDERING TYPES
// ============================================================================

/// Command type constants
pub const COMMAND_CLEAR: u32 = 0;
pub const COMMAND_RECTANGLE: u32 = 1;
pub const COMMAND_LINE: u32 = 2;
pub const COMMAND_TEXT: u32 = 3;
pub const COMMAND_SPRITE: u32 = 4;

/// Clear command data
#[repr(C)]
#[derive(Copy, Clone)]
pub struct ClearData {
    /// RGBA color packed as u32 (0xAABBGGRR format)
    pub color: u32,
}

/// Rectangle draw command data
#[repr(C)]
#[derive(Copy, Clone)]
pub struct RectangleData {
    /// X position (top-left corner)
    pub x: f32,
    /// Y position (top-left corner)
    pub y: f32,
    /// Width
    pub width: f32,
    /// Height
    pub height: f32,
    /// RGBA color packed as u32 (0xAABBGGRR format)
    pub color: u32,
}

/// Text command data
#[repr(C)]
#[derive(Copy, Clone)]
pub struct TextData {
    /// X position (top-left corner)
    pub x: f32,
    /// Y position (top-left corner)
    pub y: f32,
    /// Font size (height in pixels)
    pub size: f32,
    /// RGBA color packed as u32 (0xAABBGGRR format)
    pub color: u32,
    /// Text string pointer (UTF-8 encoded, null-terminated)
    pub text_ptr: *const u8,
    /// Text length in bytes
    pub text_len: usize,
}

/// Draw command data - all fields, use based on command_type
/// This is a struct instead of union for C# compatibility
#[repr(C)]
#[derive(Copy, Clone, Default)]
pub struct DrawCommandData {
    // Clear command fields
    pub clear_color: u32,
    
    // Rectangle command fields
    pub rect_x: f32,
    pub rect_y: f32,
    pub rect_width: f32,
    pub rect_height: f32,
    pub rect_color: u32,
    
    // Line command fields
    pub line_x1: f32,
    pub line_y1: f32,
    pub line_x2: f32,
    pub line_y2: f32,
    pub line_thickness: f32,
    pub line_color: u32,
    
    // Sprite command fields
    pub sprite_x: f32,
    pub sprite_y: f32,
    pub sprite_width: f32,
    pub sprite_height: f32,
    pub sprite_texture_id: u32,
    pub sprite_source_x: f32,
    pub sprite_source_y: f32,
    pub sprite_source_width: f32,
    pub sprite_source_height: f32,
    
    // Text command fields
    pub text_x: f32,
    pub text_y: f32,
    pub text_size: f32,
    pub text_color: u32,
    pub text_bold: u32,  // 0 = regular, non-zero = bold (using u32 for alignment)
    pub text_ptr: *const u8,
    pub text_len: usize,
    
    // Padding to ensure consistent size (total: 96 bytes)
    pub _padding: [u8; 0],
}

/// Draw command
#[repr(C)]
#[derive(Copy, Clone)]
pub struct DrawCommand {
    /// Command type (COMMAND_CLEAR, COMMAND_RECTANGLE, etc.)
    pub command_type: u32,
    /// Command data (struct with all fields)
    pub data: DrawCommandData,
}

/// Render context - shared with C#
#[repr(C)]
pub struct RenderContext {
    /// Pointer to command buffer (allocated by Rust)
    pub command_buffer: *mut DrawCommand,
    /// Maximum number of commands the buffer can hold
    pub command_capacity: usize,
    /// Current number of commands (set by C# after writing)
    pub command_count: usize,
}

// ============================================================================
// WINDOW FUNCTIONS (delegated to window module)
// ============================================================================

/// Create a new window with the specified configuration.
/// 
/// # Safety
/// The config.title pointer must be valid for config.title_len bytes
/// and contain valid UTF-8 encoded text.
/// 
/// # Returns
/// Returns a WindowHandle with a non-zero value on success, or zero on failure.
#[no_mangle]
pub extern "C" fn window_create(config: WindowConfig) -> WindowHandle {
    window::window_create(config)
}

/// Destroy a window.
/// 
/// # Arguments
/// * `handle` - The window handle to destroy
/// 
/// # Returns
/// Returns ERROR_SUCCESS (0) on success, ERROR_INVALID_HANDLE if handle is invalid.
#[no_mangle]
pub extern "C" fn window_destroy(handle: WindowHandle) -> i32 {
    window::window_destroy(handle)
}

/// Poll window events.
/// 
/// This function checks if the window should close.
/// The event loop runs in a background thread and processes events automatically.
/// 
/// # Arguments
/// * `handle` - The window handle
/// 
/// # Returns
/// Returns true (1) if window should continue, false (0) if window should close.
#[no_mangle]
pub extern "C" fn window_poll_events(handle: WindowHandle) -> bool {
    window::window_poll_events(handle)
}

/// Set window title.
/// 
/// # Safety
/// The title pointer must be valid for title_len bytes and contain valid UTF-8.
/// 
/// # Arguments
/// * `handle` - The window handle
/// * `title` - UTF-8 encoded title string
/// * `title_len` - Length of title in bytes
/// 
/// # Returns
/// Returns ERROR_SUCCESS (0) on success, error code on failure.
#[no_mangle]
pub extern "C" fn window_set_title(
    handle: WindowHandle,
    title: *const u8,
    title_len: usize,
) -> i32 {
    window::window_set_title(handle, title, title_len)
}

/// Begin a new frame and get render context.
/// 
/// This function resets the command buffer and returns a pointer to the
/// RenderContext that C# can use to write draw commands.
/// 
/// # Arguments
/// * `handle` - The window handle
/// 
/// # Returns
/// Returns a pointer to RenderContext on success, null on failure.
/// The RenderContext is valid until window_end_frame() is called.
#[no_mangle]
pub extern "C" fn window_begin_frame(handle: WindowHandle) -> *mut RenderContext {
    window::window_begin_frame(handle)
}

/// End frame and render.
/// 
/// This function reads the commands from the command buffer, processes them,
/// and presents the rendered frame to the window.
/// 
/// # Arguments
/// * `handle` - The window handle
/// * `context` - The RenderContext pointer returned by window_begin_frame
/// 
/// # Returns
/// Returns ERROR_SUCCESS (0) on success, error code on failure.
/// 
/// # Safety
/// The context pointer must be the one returned by window_begin_frame for this handle.
#[no_mangle]
pub unsafe extern "C" fn window_end_frame(handle: WindowHandle, context: *mut RenderContext) -> i32 {
    window::window_end_frame(handle, context)
}

/// Check if a key is currently pressed.
/// 
/// # Arguments
/// * `handle` - The window handle
/// * `key_code` - The key code to check (ASCII value, e.g., 87 for 'W')
/// 
/// # Returns
/// Returns true if the key is pressed, false otherwise.
#[no_mangle]
pub extern "C" fn window_is_key_pressed(handle: WindowHandle, key_code: u32) -> bool {
    window::window_is_key_pressed(handle, key_code)
}

/// Get queued input events for a window.
/// 
/// This function drains the event queue and returns all events that have been
/// queued since the last call. The events are copied into the provided buffer.
/// 
/// # Arguments
/// * `handle` - The window handle
/// * `events_out` - Buffer to write events to (must be large enough)
/// * `capacity` - Maximum number of events the buffer can hold
/// 
/// # Returns
/// Returns the number of events written to the buffer (0 if no events, or capacity if buffer is full).
/// 
/// # Safety
/// The events_out pointer must be valid for at least `capacity * size_of::<InputEvent>()` bytes.
#[no_mangle]
pub unsafe extern "C" fn window_get_events(
    handle: WindowHandle,
    events_out: *mut InputEvent,
    capacity: usize,
) -> usize {
    window::window_get_events(handle, events_out, capacity)
}

// ============================================================================
// TEXTURE FUNCTIONS (delegated to texture module)
// ============================================================================

/// Load a texture from image data.
/// 
/// # Safety
/// The data pointer must be valid for data_len bytes and contain valid image data.
/// 
/// # Arguments
/// * `data` - Pointer to image data (PNG, JPEG, etc.)
/// * `data_len` - Length of image data in bytes
/// 
/// # Returns
/// Returns texture ID (non-zero) on success, 0 on failure.
#[no_mangle]
pub unsafe extern "C" fn texture_load(data: *const u8, data_len: usize) -> u32 {
    texture::texture_load(data, data_len)
}

/// Unload a texture.
/// 
/// # Arguments
/// * `texture_id` - The texture ID to unload
/// 
/// # Returns
/// Returns ERROR_SUCCESS (0) on success, error code on failure.
#[no_mangle]
pub extern "C" fn texture_unload(texture_id: u32) -> i32 {
    texture::texture_unload(texture_id)
}

// ============================================================================
// INITIALIZATION
// ============================================================================

use window::get_registry;

/// Initialize the graphics engine.
/// 
/// Must be called before any other engine functions.
/// 
/// # Returns
/// Returns ERROR_SUCCESS (0) on success, negative error code on failure.
#[no_mangle]
pub extern "C" fn engine_initialize() -> i32 {
    // Initialize logging
    #[cfg(feature = "verbose-logging")]
    {
        // Initialize logging - use stderr for output (works in release builds)
        #[cfg(feature = "verbose-logging")]
        {
            let _ = env_logger::Builder::from_default_env()
                .filter_level(log::LevelFilter::Info)
                .try_init();
        }
        #[cfg(not(feature = "verbose-logging"))]
        {
            // Fallback: use simple_logger or just print to stderr
            // For now, we'll use eprintln! for critical logs
        }
    }
    
    // Initialize window registry
    get_registry();
    
    log::info!("Graphics engine initialized");
    ERROR_SUCCESS
}

/// Shutdown the graphics engine.
/// 
/// Cleans up all resources. Should be called when done with the engine.
#[no_mangle]
pub extern "C" fn engine_shutdown() {
    log::info!("Graphics engine shutting down");
    // Cleanup will happen automatically when windows are destroyed
}

/// Measure text dimensions for a given window's font
/// 
/// # Safety
/// The text pointer must be valid for text_len bytes and contain valid UTF-8.
/// 
/// # Returns
/// Returns width and height as a packed struct (width in x, height in y)
#[repr(C)]
pub struct TextMetrics {
    pub width: f32,
    pub height: f32,
}

#[no_mangle]
pub unsafe extern "C" fn renderer_measure_text(
    handle: WindowHandle,
    text_ptr: *const u8,
    text_len: usize,
    size: f32,
) -> TextMetrics {
    
    if handle.value == 0 {
        return TextMetrics { width: 0.0, height: 0.0 };
    }
    
    if text_ptr.is_null() || text_len == 0 {
        return TextMetrics { width: 0.0, height: size * 1.2 };
    }
    
    let Ok(registry) = get_registry().lock() else {
        return TextMetrics { width: 0.0, height: 0.0 };
    };
    
    let Some(registry) = registry.as_ref() else {
        return TextMetrics { width: 0.0, height: 0.0 };
    };
    
    let Some(render_state_arc) = registry.get_render_state(handle.value) else {
        return TextMetrics { width: 0.0, height: 0.0 };
    };
    
    let Ok(render_state) = render_state_arc.lock() else {
        return TextMetrics { width: 0.0, height: 0.0 };
    };
    
    let Some(render_state) = render_state.as_ref() else {
        return TextMetrics { width: 0.0, height: 0.0 };
    };
    
    // Read UTF-8 string from pointer
    let text_bytes = std::slice::from_raw_parts(text_ptr, text_len);
    let Ok(text) = std::str::from_utf8(text_bytes) else {
        return TextMetrics { width: 0.0, height: 0.0 };
    };
    
    // For now, measure with regular font (bold support can be added later if needed)
    let (width, height) = render_state.measure_text(text, size, false);
    TextMetrics { width, height }
}
