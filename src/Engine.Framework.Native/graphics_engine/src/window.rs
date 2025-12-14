//! Window management and event handling.
//! 
//! This module handles window creation, destruction, event processing,
//! and the window registry that tracks all active windows.

use std::collections::HashMap;
use std::sync::{Arc, Mutex, atomic::{AtomicBool, Ordering}};
use std::thread;
use winit::application::ApplicationHandler;
use winit::event_loop::{ActiveEventLoop, EventLoop};
use winit::window::{Window, WindowId};
use winit::event::WindowEvent;

#[cfg(target_os = "windows")]
use winit::platform::windows::{EventLoopBuilderExtWindows, WindowAttributesExtWindows};

use crate::renderer::RenderState;
use crate::{WindowHandle, WindowConfig, RenderContext, InputEvent, ERROR_SUCCESS, ERROR_INVALID_HANDLE, ERROR_INVALID_PARAMETER, ERROR_FAILED};
use crate::input::{keyboard_event_to_keycode, keyboard_event_to_input_event};

// ============================================================================
// WINDOW REGISTRY
// ============================================================================

/// Window entry stores window, close flag, render state, keyboard state, and event queue
struct WindowEntry {
    window: Arc<Mutex<Option<Window>>>,
    should_close: Arc<AtomicBool>,
    pub(crate) render_state: Arc<Mutex<Option<RenderState>>>,
    keyboard_state: Arc<Mutex<std::collections::HashSet<u32>>>, // Set of pressed key codes
    event_queue: Arc<Mutex<Vec<InputEvent>>>, // Queue of input events waiting to be processed
}

/// Global window registry
pub(crate) struct WindowRegistry {
    windows: HashMap<u32, WindowEntry>,
    next_id: u32,
}

impl WindowRegistry {
    pub(crate) fn get_render_state(&self, id: u32) -> Option<&Arc<Mutex<Option<RenderState>>>> {
        self.windows.get(&id).map(|entry| &entry.render_state)
    }
}

static WINDOW_REGISTRY: Mutex<Option<WindowRegistry>> = Mutex::new(None);
static INIT: std::sync::Once = std::sync::Once::new();

pub(crate) fn get_registry() -> &'static Mutex<Option<WindowRegistry>> {
    INIT.call_once(|| {
        let registry = WindowRegistry {
            windows: HashMap::new(),
            next_id: 1,
        };
        *WINDOW_REGISTRY.lock().unwrap() = Some(registry);
    });
    
    &WINDOW_REGISTRY
}

// ============================================================================
// APPLICATION HANDLER
// ============================================================================

/// Application handler for winit event loop
struct WindowApplicationHandler {
    window: Arc<Mutex<Option<Window>>>,
    should_close: Arc<AtomicBool>,
    render_state: Arc<Mutex<Option<RenderState>>>,
    keyboard_state: Arc<Mutex<std::collections::HashSet<u32>>>,
    event_queue: Arc<Mutex<Vec<InputEvent>>>,
    window_id: Option<WindowId>,
    window_attrs: Option<winit::window::WindowAttributes>,
    vsync: bool,
    mouse_position: Arc<Mutex<(f32, f32)>>, // Track mouse position for button events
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
                        
                        // Initialize render state with VSync setting
                        match RenderState::new(&window, self.vsync) {
                            Ok(state) => {
                                if let Ok(mut rs) = self.render_state.lock() {
                                    *rs = Some(state);
                                }
                            }
                            Err(e) => {
                                log::error!("Failed to initialize render state: {}", e);
                            }
                        }
                        
                        // Clear keyboard state when window is created
                        if let Ok(mut keys) = self.keyboard_state.lock() {
                            keys.clear();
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
                // Set the close flag so C# side can detect it
                log::info!("Window close requested - setting should_close flag");
                self.should_close.store(true, Ordering::Relaxed);
                // Exit the event loop - this will close the window
                // The C# side will detect should_close via window_poll_events() and clean up
                log::info!("Exiting event loop");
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
            WindowEvent::KeyboardInput { event, .. } => {
                // Update keyboard state (for backward compatibility)
                if let Ok(mut keys) = self.keyboard_state.lock() {
                    let key_code = keyboard_event_to_keycode(event.physical_key, &event.logical_key);
                    
                    if key_code != 0 {
                        match event.state {
                            winit::event::ElementState::Pressed => {
                                keys.insert(key_code);
                                #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                                log::debug!("Key {} pressed, total keys: {}", key_code, keys.len());
                            }
                            winit::event::ElementState::Released => {
                                keys.remove(&key_code);
                                #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                                log::debug!("Key {} released, total keys: {}", key_code, keys.len());
                            }
                        }
                    }
                }
                
                // Queue InputEvent for event-driven system
                if let Some(input_event) = keyboard_event_to_input_event(
                    event.physical_key,
                    &event.logical_key,
                    event.state,
                    event.repeat,
                ) {
                    if let Ok(mut queue) = self.event_queue.lock() {
                        queue.push(input_event);
                        #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                        log::debug!("Queued input event: key_code={}, pressed={}", 
                                   input_event.data.key.key_code, input_event.data.key.pressed);
                    }
                }
            }
            WindowEvent::RedrawRequested => {
                // Request redraw - rendering happens via window_end_frame
            }
            WindowEvent::MouseInput { state, button, .. } => {
                // Handle mouse button clicks
                // eprintln!("[Rust] Received MouseInput event: button={:?}, state={:?}", button, state);
                
                // Get mouse position from tracked position
                let (mouse_x, mouse_y) = if let Ok(pos) = self.mouse_position.lock() {
                    *pos
                } else {
                    (0.0f32, 0.0f32)
                };
                
                let button_id: u32 = match button {
                    winit::event::MouseButton::Left => 0,
                    winit::event::MouseButton::Right => 1,
                    winit::event::MouseButton::Middle => 2,
                    winit::event::MouseButton::Back => 3,
                    winit::event::MouseButton::Forward => 4,
                    winit::event::MouseButton::Other(n) => n as u32,
                };
                
                let pressed = match state {
                    winit::event::ElementState::Pressed => 1,
                    winit::event::ElementState::Released => 0,
                };
                
                // Queue InputEvent for mouse button
                let input_event = InputEvent {
                    event_type: crate::EVENT_MOUSE_BUTTON,
                    data: crate::InputEventData {
                        key: crate::KeyEvent {
                            key_code: 0,
                            scan_code: 0,
                            pressed: 0,
                            repeat: 0,
                            _padding: [0; 2],
                        },
                        mouse_button: crate::MouseButtonEvent {
                            button: button_id,
                            pressed,
                            x: mouse_x,
                            y: mouse_y,
                        },
                        mouse_motion: crate::MouseMotionEvent {
                            x: 0.0,
                            y: 0.0,
                            delta_x: 0.0,
                            delta_y: 0.0,
                        },
                        mouse_wheel: crate::MouseWheelEvent {
                            delta_x: 0.0,
                            delta_y: 0.0,
                        },
                        window: crate::WindowEventData {
                            event_type: 0,
                            width: 0,
                            height: 0,
                            _padding: [0; 4],
                        },
                    },
                };
                
                if let Ok(mut queue) = self.event_queue.lock() {
                    queue.push(input_event);
                    // eprintln!("[Rust] Queued mouse button event: button={}, pressed={}, queue_size={}", button_id, pressed, queue.len());
                }
            }
            WindowEvent::CursorMoved { position, .. } => {
                // Track mouse position for button events
                if let Ok(mut pos) = self.mouse_position.lock() {
                    *pos = (position.x as f32, position.y as f32);
                }
                // eprintln!("[Rust] Cursor moved: x={}, y={}", position.x, position.y);
            }
            WindowEvent::MouseWheel { delta, .. } => {
                // Handle mouse wheel scrolling
                // eprintln!("[Rust] Received MouseWheel event from winit: {:?}", delta);
                use winit::event::MouseScrollDelta;
                let (delta_x, delta_y) = match delta {
                    MouseScrollDelta::LineDelta(x, y) => {
                        // Line-based scrolling (typical for trackpads)
                        // Convert to pixel delta (typically ~15-20 pixels per line)
                        const PIXELS_PER_LINE: f32 = 20.0;
                        (x * PIXELS_PER_LINE, y * PIXELS_PER_LINE)
                    }
                    MouseScrollDelta::PixelDelta(pos) => {
                        // Pixel-based scrolling (typical for mouse wheels)
                        (pos.x as f32, pos.y as f32)
                    }
                };
                // eprintln!("[Rust] Converted to pixel delta: delta_x={}, delta_y={}", delta_x, delta_y);
                
                // Queue InputEvent for mouse wheel
                let input_event = InputEvent {
                    event_type: crate::EVENT_MOUSE_WHEEL,
                    data: crate::InputEventData {
                        key: crate::KeyEvent {
                            key_code: 0,
                            scan_code: 0,
                            pressed: 0,
                            repeat: 0,
                            _padding: [0; 2],
                        },
                        mouse_button: crate::MouseButtonEvent {
                            button: 0,
                            pressed: 0,
                            x: 0.0,
                            y: 0.0,
                        },
                        mouse_motion: crate::MouseMotionEvent {
                            x: 0.0,
                            y: 0.0,
                            delta_x: 0.0,
                            delta_y: 0.0,
                        },
                        mouse_wheel: crate::MouseWheelEvent {
                            delta_x,
                            delta_y,
                        },
                        window: crate::WindowEventData {
                            event_type: 0,
                            width: 0,
                            height: 0,
                            _padding: [0; 4],
                        },
                    },
                };
                
                if let Ok(mut queue) = self.event_queue.lock() {
                    queue.push(input_event);
                    // eprintln!("[Rust] Queued mouse wheel event: delta_x={}, delta_y={}, queue_size={}", delta_x, delta_y, queue.len());
                } else {
                    // eprintln!("[Rust] Failed to lock event queue for mouse wheel event");
                }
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
// WINDOW MANAGEMENT FUNCTIONS
// ============================================================================

/// Create a new window with the specified configuration.
/// 
/// # Safety
/// The config.title pointer must be valid for config.title_len bytes
/// and contain valid UTF-8 encoded text.
/// 
/// # Returns
/// Returns a WindowHandle with a non-zero value on success, or zero on failure.
pub(crate) fn window_create(config: WindowConfig) -> WindowHandle {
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

        #[cfg(any(debug_assertions, feature = "verbose-logging"))]
        log::debug!(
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
        let keyboard_state = Arc::new(Mutex::new(std::collections::HashSet::<u32>::new()));
        let event_queue = Arc::new(Mutex::new(Vec::<InputEvent>::new()));
        
        let entry = WindowEntry {
            window: window_arc.clone(),
            should_close: should_close.clone(),
            render_state: render_state.clone(),
            keyboard_state: keyboard_state.clone(),
            event_queue: event_queue.clone(),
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
            let vsync = config.vsync;
            let keyboard_state_clone = keyboard_state.clone();
            let event_queue_clone = event_queue.clone();
            let mouse_position = Arc::new(Mutex::new((0.0f32, 0.0f32)));
            let mut app_handler = WindowApplicationHandler {
                window: window_clone.clone(),
                should_close: should_close_clone.clone(),
                render_state: render_state.clone(),
                keyboard_state: keyboard_state_clone.clone(),
                event_queue: event_queue_clone.clone(),
                window_id: None,
                window_attrs: Some(window_attributes),
                vsync,
                mouse_position: mouse_position.clone(),
            };

            // Run event loop with application handler
            // The window will be created in resumed() callback
            event_loop.run_app(&mut app_handler).unwrap_or_else(|e| {
                log::error!("Event loop error: {:?}", e);
            });
        });
        
        #[cfg(any(debug_assertions, feature = "verbose-logging"))]
        log::debug!("Window created with ID: {} (event loop running in background)", id);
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
pub(crate) fn window_destroy(handle: WindowHandle) -> i32 {
    if handle.value == 0 {
        return ERROR_INVALID_HANDLE;
    }

    let registry = get_registry();
    let mut reg = registry.lock().unwrap();
    
    if let Some(reg_inner) = reg.as_mut() {
        if reg_inner.windows.remove(&handle.value).is_some() {
            #[cfg(any(debug_assertions, feature = "verbose-logging"))]
            log::debug!("Destroyed window: {}", handle.value);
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
pub(crate) fn window_poll_events(handle: WindowHandle) -> bool {
    if handle.value == 0 {
        log::debug!("window_poll_events: Invalid handle (0), returning false");
        return false;
    }

    let registry = get_registry();
    let reg = registry.lock().unwrap();
    
    if let Some(reg_inner) = reg.as_ref() {
        if let Some(entry) = reg_inner.windows.get(&handle.value) {
            // Check if window should close (set by event loop thread)
            let should_close = entry.should_close.load(Ordering::Relaxed);
            let should_continue = !should_close;
            if should_close {
                log::info!("window_poll_events: Window {} should close (should_close={})", handle.value, should_close);
            }
            should_continue
        } else {
            log::warn!("window_poll_events: Window {} not found in registry, returning false", handle.value);
            false
        }
    } else {
        log::warn!("window_poll_events: Registry not initialized, returning false");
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
pub(crate) fn window_set_title(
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
                #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                log::debug!("Setting window {} title to: {}", handle.value, s);
                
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
pub(crate) fn window_begin_frame(handle: WindowHandle) -> *mut RenderContext {
    if handle.value == 0 {
        return std::ptr::null_mut();
    }
    
    let registry = get_registry();
    let reg = registry.lock().unwrap();
    
    let Some(reg_inner) = reg.as_ref() else {
        return std::ptr::null_mut();
    };
    
    let Some(entry) = reg_inner.windows.get(&handle.value) else {
        return std::ptr::null_mut();
    };
    
    let Ok(mut rs) = entry.render_state.lock() else {
        return std::ptr::null_mut();
    };
    
    let Some(ref mut state) = *rs else {
        return std::ptr::null_mut();
    };
    
    // Create RenderContext pointing to the command buffer
    // C# will write commands and set command_count before calling end_frame
    let context = Box::new(RenderContext {
            command_buffer: state.command_buffer_ptr,
            command_capacity: state.command_capacity,
            command_count: 0, // Will be set by C#
        });
    
    Box::into_raw(context)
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
pub(crate) unsafe fn window_end_frame(handle: WindowHandle, context: *mut RenderContext) -> i32 {
    if handle.value == 0 || context.is_null() {
        return ERROR_INVALID_PARAMETER;
    }
    
    let command_count = (*context).command_count;
    #[cfg(any(debug_assertions, feature = "verbose-logging"))]
    log::debug!("window_end_frame: command_count={}", command_count);
    
    // Free the context box
    let _ = Box::from_raw(context);
    
    let registry = get_registry();
    let reg = registry.lock().unwrap();
    
    let Some(reg_inner) = reg.as_ref() else {
        return ERROR_INVALID_HANDLE;
    };
    
    let Some(entry) = reg_inner.windows.get(&handle.value) else {
        return ERROR_INVALID_HANDLE;
    };
    
    let Ok(mut rs) = entry.render_state.lock() else {
        return ERROR_FAILED;
    };
    
    let Some(ref mut state) = *rs else {
        return ERROR_FAILED;
    };
    
    match state.render(command_count) {
        Ok(_) => ERROR_SUCCESS,
        Err(e) => {
            log::error!("Render error: {}", e);
            ERROR_FAILED
        }
    }
}

/// Check if a key is currently pressed.
/// 
/// # Arguments
/// * `handle` - The window handle
/// * `key_code` - The key code to check (ASCII value, e.g., 87 for 'W')
/// 
/// # Returns
/// Returns true if the key is pressed, false otherwise.
pub(crate) fn window_is_key_pressed(handle: WindowHandle, key_code: u32) -> bool {
    if handle.value == 0 {
        return false;
    }
    
    let registry = get_registry();
    let reg = registry.lock().unwrap();
    
    if let Some(reg_inner) = reg.as_ref() {
        if let Some(entry) = reg_inner.windows.get(&handle.value) {
            if let Ok(keys) = entry.keyboard_state.lock() {
                return keys.contains(&key_code);
            }
        }
    }
    
    false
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
pub(crate) unsafe fn window_get_events(
    handle: WindowHandle,
    events_out: *mut InputEvent,
    capacity: usize,
) -> usize {
    // eprintln!("[Rust] window_get_events called: handle={}, capacity={}", handle.value, capacity);
    if handle.value == 0 || events_out.is_null() || capacity == 0 {
        return 0;
    }
    
    let registry = get_registry();
    let reg = registry.lock().unwrap();
    
    if let Some(reg_inner) = reg.as_ref() {
        if let Some(entry) = reg_inner.windows.get(&handle.value) {
                if let Ok(mut queue) = entry.event_queue.lock() {
                let count = queue.len().min(capacity);
                
                // Debug output disabled
                // if count > 0 {
                //     eprintln!("[Rust] window_get_events: Retrieved {} events from queue", count);
                //     for (i, evt) in queue.iter().take(count).enumerate() {
                //         eprintln!("[Rust] Event[{}]: type={}, wheel_delta=({}, {})", 
                //                   i, evt.event_type, 
                //                   evt.data.mouse_wheel.delta_x, 
                //                   evt.data.mouse_wheel.delta_y);
                //     }
                // }
                
                // Copy events to output buffer
                for i in 0..count {
                    *events_out.add(i) = queue[i];
                }
                
                // Clear the queue after copying
                queue.clear();
                
                return count;
            }
        }
    }
    
    0
}

