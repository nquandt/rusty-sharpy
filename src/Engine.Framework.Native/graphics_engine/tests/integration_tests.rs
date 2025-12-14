//! Integration tests for graphics engine FFI.
//! 
//! These tests verify the public FFI API works correctly from an external perspective.
//! Integration tests are compiled as separate binaries and test the library as a user would.
//! 
//! For FFI libraries, integration tests verify:
//! - The exported functions work correctly
//! - Struct layouts match C# definitions
//! - Error handling works as expected
//! - Memory layout compatibility

use graphics_engine::{WindowHandle, WindowConfig, ERROR_SUCCESS, ERROR_INVALID_HANDLE};

// Import the FFI functions - they're exported with #[no_mangle] so we can call them
// Note: These are extern "C" functions, so we declare them here
extern "C" {
    pub fn engine_initialize() -> i32;
    pub fn engine_shutdown();
    pub fn window_create(config: WindowConfig) -> WindowHandle;
    pub fn window_destroy(handle: WindowHandle) -> i32;
    pub fn window_poll_events(handle: WindowHandle) -> bool;
}

#[test]
fn test_engine_initialize() {
    let result = unsafe { engine_initialize() };
    assert_eq!(result, ERROR_SUCCESS);
    
    // Cleanup
    unsafe {
        engine_shutdown();
    }
}

#[test]
fn test_window_create() {
    unsafe {
        let init_result = engine_initialize();
        assert_eq!(init_result, ERROR_SUCCESS);
        
        let title = b"Test Window\0";
        let config = WindowConfig {
            title: title.as_ptr(),
            title_len: title.len() - 1, // Exclude null terminator
            width: 800,
            height: 600,
            resizable: true,
            vsync: true,
        };
        
        let handle = window_create(config);
        assert_ne!(handle.value, 0, "Window handle should be non-zero");
        
        // Cleanup
        let destroy_result = window_destroy(handle);
        assert_eq!(destroy_result, ERROR_SUCCESS);
        
        engine_shutdown();
    }
}

#[test]
fn test_window_destroy_invalid_handle() {
    unsafe {
        let init_result = engine_initialize();
        assert_eq!(init_result, ERROR_SUCCESS);
        
        let invalid_handle = WindowHandle { value: 0 };
        let result = window_destroy(invalid_handle);
        assert_eq!(result, ERROR_INVALID_HANDLE);
        
        engine_shutdown();
    }
}

#[test]
fn test_window_poll_events() {
    unsafe {
        let init_result = engine_initialize();
        assert_eq!(init_result, ERROR_SUCCESS);
        
        let title = b"Test Window\0";
        let config = WindowConfig {
            title: title.as_ptr(),
            title_len: title.len() - 1,
            width: 800,
            height: 600,
            resizable: true,
            vsync: true,
        };
        
        let handle = window_create(config);
        assert_ne!(handle.value, 0);
        
        // Poll events - should return true (window is open)
        let should_continue = window_poll_events(handle);
        assert!(should_continue, "Window should still be open");
        
        // Cleanup
        window_destroy(handle);
        engine_shutdown();
    }
}

#[test]
fn test_struct_size() {
    // Verify struct sizes match C# definitions
    use std::mem;
    
    assert_eq!(mem::size_of::<WindowHandle>(), 4, "WindowHandle should be 4 bytes (u32)");
    assert_eq!(mem::size_of::<WindowConfig>(), 32, "WindowConfig should be 32 bytes");
}
