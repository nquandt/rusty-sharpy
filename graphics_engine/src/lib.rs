//! Graphics Engine - Rust FFI Library
//! 
//! This library provides a cross-platform 2D graphics rendering engine
//! following the Rusty Sharpy patterns.

mod renderer;

use std::collections::HashMap;
use std::sync::{Arc, Mutex, atomic::{AtomicBool, Ordering}};
use std::thread;
use winit::application::ApplicationHandler;
use winit::event_loop::{ActiveEventLoop, EventLoop};
use winit::window::{Window, WindowId};
use winit::event::WindowEvent;

#[cfg(target_os = "windows")]
use winit::platform::windows::{WindowAttributesExtWindows, EventLoopBuilderExtWindows};

use renderer::RenderState;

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
// RENDERING TYPES
// ============================================================================

/// Command type constants
pub const COMMAND_CLEAR: u32 = 0;
pub const COMMAND_RECTANGLE: u32 = 1;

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

/// Draw command data - all fields, use based on command_type
/// This is a struct instead of union for C# compatibility
#[repr(C)]
#[derive(Copy, Clone)]
pub struct DrawCommandData {
    // Clear command fields
    pub clear_color: u32,
    
    // Rectangle command fields
    pub rect_x: f32,
    pub rect_y: f32,
    pub rect_width: f32,
    pub rect_height: f32,
    pub rect_color: u32,
    
    // Padding to ensure consistent size (total: 32 bytes)
    _padding: [u8; 8],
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
// INITIALIZATION
// ============================================================================

// Window entry stores window, close flag, and render state
struct WindowEntry {
    window: Arc<Mutex<Option<Window>>>,
    should_close: Arc<AtomicBool>,
    render_state: Arc<Mutex<Option<RenderState>>>,
}

// Application handler for winit event loop
struct WindowApplicationHandler {
    window: Arc<Mutex<Option<Window>>>,
    should_close: Arc<AtomicBool>,
    render_state: Arc<Mutex<Option<RenderState>>>,
    window_id: Option<WindowId>,
    window_attrs: Option<winit::window::WindowAttributes>,
}

impl ApplicationHandler for WindowApplicationHandler {
    fn resumed(&mut self, event_loop: &ActiveEventLoop) {
        // Application resumed - create window if not already created
        if self.window_id.is_none() {
            if let Some(attrs) = self.window_attrs.take() {
                match event_loop.create_window(attrs) {
                    Ok(window) => {
                        let window_id = window.id();
                        self.window_id = Some(window_id);
                        
                        // Initialize render state
                        match RenderState::new(&window) {
                            Ok(state) => {
                                if let Ok(mut rs) = self.render_state.lock() {
                                    *rs = Some(state);
                                }
                            }
                            Err(e) => {
                                log::error!("Failed to initialize render state: {}", e);
                            }
                        }
                        
                        if let Ok(mut opt) = self.window.lock() {
                            *opt = Some(window);
                        }
                    }
                    Err(e) => {
                        log::error!("Failed to create window: {:?}", e);
                        self.should_close.store(true, Ordering::Relaxed);
                        event_loop.exit();
                    }
                }
            }
        }
    }

    fn window_event(&mut self, event_loop: &ActiveEventLoop, _window_id: WindowId, event: WindowEvent) {
        match event {
            WindowEvent::CloseRequested => {
                self.should_close.store(true, Ordering::Relaxed);
                event_loop.exit();
            }
            WindowEvent::Resized(new_size) => {
                // Handle window resize
                if let Ok(mut rs) = self.render_state.lock() {
                    if let Some(ref mut state) = *rs {
                        state.resize(new_size);
                    }
                }
            }
            WindowEvent::RedrawRequested => {
                // Request redraw - rendering happens via window_end_frame
            }
            _ => {}
        }
    }

    fn about_to_wait(&mut self, _event_loop: &ActiveEventLoop) {
        // Request redraw on each frame
        if let Ok(opt) = self.window.lock() {
            if let Some(w) = opt.as_ref() {
                w.request_redraw();
            }
        }
    }
}

// ============================================================================
// RENDERING FUNCTIONS
// ============================================================================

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
    if handle.value == 0 {
        return std::ptr::null_mut();
    }
    
    let registry = get_registry();
    let reg = registry.lock().unwrap();
    
    if let Some(reg_inner) = reg.as_ref() {
        if let Some(entry) = reg_inner.windows.get(&handle.value) {
            if let Ok(mut rs) = entry.render_state.lock() {
                if let Some(ref mut state) = *rs {
                    // Reset command count
                    // C# will write commands and set command_count before calling end_frame
                    // For now, we just return a pointer to a static context
                    // Actually, we need to return a pointer to the context stored in RenderState
                    // But RenderContext contains a pointer, so we need to construct it
                    // Let's store a RenderContext in RenderState instead
                    // Actually, let's return a pointer to a boxed RenderContext
                    let context = Box::new(RenderContext {
                        command_buffer: state.command_buffer_ptr,
                        command_capacity: state.command_capacity,
                        command_count: 0, // Will be set by C#
                    });
                    Box::into_raw(context)
                } else {
                    std::ptr::null_mut()
                }
            } else {
                std::ptr::null_mut()
            }
        } else {
            std::ptr::null_mut()
        }
    } else {
        std::ptr::null_mut()
    }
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
    if handle.value == 0 || context.is_null() {
        return ERROR_INVALID_PARAMETER;
    }
    
    let command_count = (*context).command_count;
    log::info!("window_end_frame: command_count={}", command_count);
    
    // Free the context box
    let _ = Box::from_raw(context);
    
    let registry = get_registry();
    let reg = registry.lock().unwrap();
    
    if let Some(reg_inner) = reg.as_ref() {
        if let Some(entry) = reg_inner.windows.get(&handle.value) {
            if let Ok(mut rs) = entry.render_state.lock() {
                if let Some(ref mut state) = *rs {
                    match state.render(command_count) {
                        Ok(_) => ERROR_SUCCESS,
                        Err(e) => {
                            log::error!("Render error: {}", e);
                            ERROR_FAILED
                        }
                    }
                } else {
                    ERROR_FAILED
                }
            } else {
                ERROR_FAILED
            }
        } else {
            ERROR_INVALID_HANDLE
        }
    } else {
        ERROR_INVALID_HANDLE
    }
}

// Global window registry
struct WindowRegistry {
    windows: HashMap<u32, WindowEntry>,
    next_id: u32,
}

static WINDOW_REGISTRY: Mutex<Option<WindowRegistry>> = Mutex::new(None);
static INIT: std::sync::Once = std::sync::Once::new();

fn get_registry() -> &'static Mutex<Option<WindowRegistry>> {
    INIT.call_once(|| {
        let registry = WindowRegistry {
            windows: HashMap::new(),
            next_id: 1,
        };
        *WINDOW_REGISTRY.lock().unwrap() = Some(registry);
    });
    
    &WINDOW_REGISTRY
}

/// Initialize the graphics engine.
/// 
/// Must be called before any other engine functions.
/// 
/// # Returns
/// Returns ERROR_SUCCESS (0) on success, negative error code on failure.
#[no_mangle]
pub extern "C" fn engine_initialize() -> i32 {
    // Initialize logging
    let _ = env_logger::Builder::from_default_env()
        .filter_level(log::LevelFilter::Info)
        .try_init();
    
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
    // Cleanup will happen automatically when APP is dropped
}

// ============================================================================
// WINDOW MANAGEMENT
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
    if config.title.is_null() {
        log::error!("window_create: title pointer is null");
        return WindowHandle { value: 0 };
    }

    unsafe {
        let title_slice = std::slice::from_raw_parts(config.title, config.title_len);
        let title = match std::str::from_utf8(title_slice) {
            Ok(s) => s,
            Err(e) => {
                log::error!("window_create: invalid UTF-8 in title: {}", e);
                return WindowHandle { value: 0 };
            }
        };

        log::info!(
            "Creating window: title='{}', size={}x{}, resizable={}",
            title,
            config.width,
            config.height,
            config.resizable
        );

        // Prepare window configuration
        let title_string = title.to_string();
        let width = config.width;
        let height = config.height;
        let resizable = config.resizable;
        
        // Store window in registry first (before creating it)
        let registry = get_registry();
        let mut reg = registry.lock().unwrap();
        let reg_inner = reg.as_mut().unwrap();
        let id = reg_inner.next_id;
        reg_inner.next_id += 1;
        
        let window_arc: Arc<Mutex<Option<Window>>> = Arc::new(Mutex::new(None));
        let should_close = Arc::new(AtomicBool::new(false));
        let render_state = Arc::new(Mutex::new(None));
        
        let entry = WindowEntry {
            window: window_arc.clone(),
            should_close: should_close.clone(),
            render_state: render_state.clone(),
        };
        
        reg_inner.windows.insert(id, entry);
        drop(reg); // Release lock before spawning thread
        
        // Create event loop and window in background thread
        // This is necessary because EventLoop cannot be sent between threads
        let window_clone = window_arc.clone();
        let should_close_clone = should_close.clone();
        thread::spawn(move || {
            // Create event loop in this thread
            // On Windows, we need to explicitly allow creating event loop on non-main thread
            let event_loop = {
                #[cfg(target_os = "windows")]
                {
                    EventLoop::builder()
                        .with_any_thread(true)
                        .build()
                }
                #[cfg(not(target_os = "windows"))]
                {
                    EventLoop::new()
                }
            };
            
            let event_loop = match event_loop {
                Ok(el) => el,
                Err(e) => {
                    log::error!("Failed to create event loop: {:?}", e);
                    should_close_clone.store(true, Ordering::Relaxed);
                    return;
                }
            };

            // Prepare window attributes
            let mut window_attributes = winit::window::Window::default_attributes()
                .with_title(&title_string)
                .with_inner_size(winit::dpi::LogicalSize::new(
                    width as f64,
                    height as f64,
                ))
                .with_resizable(resizable);
            
            // Disable drag-and-drop on Windows to avoid COM initialization conflicts with .NET
            #[cfg(target_os = "windows")]
            {
                window_attributes = window_attributes.with_drag_and_drop(false);
            }

        // Create application handler with window attributes
        let mut app_handler = WindowApplicationHandler {
            window: window_clone.clone(),
            should_close: should_close_clone.clone(),
            render_state: render_state.clone(),
            window_id: None,
            window_attrs: Some(window_attributes),
        };

            // Run event loop with application handler
            // The window will be created in resumed() callback
            event_loop.run_app(&mut app_handler).unwrap_or_else(|e| {
                log::error!("Event loop error: {:?}", e);
            });
        });
        
        log::info!("Window created with ID: {} (event loop running in background)", id);
        WindowHandle { value: id }
    }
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
    if handle.value == 0 {
        return ERROR_INVALID_HANDLE;
    }

    let registry = get_registry();
    let mut reg = registry.lock().unwrap();
    
    if let Some(reg_inner) = reg.as_mut() {
        if reg_inner.windows.remove(&handle.value).is_some() {
            log::info!("Destroyed window: {}", handle.value);
            ERROR_SUCCESS
        } else {
            log::warn!("Attempted to destroy invalid window: {}", handle.value);
            ERROR_INVALID_HANDLE
        }
    } else {
        ERROR_INVALID_HANDLE
    }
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
    if handle.value == 0 {
        return false;
    }

    let registry = get_registry();
    let reg = registry.lock().unwrap();
    
    if let Some(reg_inner) = reg.as_ref() {
        if let Some(entry) = reg_inner.windows.get(&handle.value) {
            // Check if window should close (set by event loop thread)
            !entry.should_close.load(Ordering::Relaxed)
        } else {
            false
        }
    } else {
        false
    }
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
    if handle.value == 0 {
        return ERROR_INVALID_HANDLE;
    }

    if title.is_null() {
        return ERROR_INVALID_PARAMETER;
    }

    unsafe {
        let title_slice = std::slice::from_raw_parts(title, title_len);
        match std::str::from_utf8(title_slice) {
            Ok(s) => {
                log::info!("Setting window {} title to: {}", handle.value, s);
                
                // Set the window title
                let registry = get_registry();
                let reg = registry.lock().unwrap();
                if let Some(reg_inner) = reg.as_ref() {
                    if let Some(entry) = reg_inner.windows.get(&handle.value) {
                        if let Ok(opt) = entry.window.lock() {
                            if let Some(window) = opt.as_ref() {
                                window.set_title(s);
                                ERROR_SUCCESS
                            } else {
                                ERROR_FAILED // Window not yet created
                            }
                        } else {
                            ERROR_FAILED
                        }
                    } else {
                        ERROR_INVALID_HANDLE
                    }
                } else {
                    ERROR_INVALID_HANDLE
                }
            }
            Err(_) => ERROR_INVALID_PARAMETER,
        }
    }
}
