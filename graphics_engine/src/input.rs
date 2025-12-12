//! Input handling for keyboard events.
//! 
//! This module handles keyboard input processing and key state management.

use winit::keyboard::{KeyCode, PhysicalKey, Key::Named, NamedKey};

/// Convert winit KeyCode to u32 for FFI
/// Note: winit 0.30 uses different key code names
pub fn keycode_to_u32(code: KeyCode) -> u32 {
    match code {
        KeyCode::Space => 32,
        KeyCode::KeyW => 87,
        KeyCode::KeyS => 83,
        KeyCode::Escape => 27,
        KeyCode::ArrowUp => 38,
        KeyCode::ArrowDown => 40,
        _ => {
            // Log unknown keys for debugging
            #[cfg(any(debug_assertions, feature = "verbose-logging"))]
            log::debug!("Unknown key code: {:?}", code);
            0
        }
    }
}

/// Convert winit keyboard event to key code u32
/// Handles both physical and logical keys for compatibility
pub fn keyboard_event_to_keycode(physical_key: PhysicalKey, logical_key: &winit::keyboard::Key) -> u32 {
    match physical_key {
        PhysicalKey::Code(code) => {
            let code_u32 = keycode_to_u32(code);
            if code_u32 != 0 {
                #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                log::debug!("Keyboard event: {:?} -> code {}", code, code_u32);
                code_u32
            } else {
                // If physical key not mapped, try logical key as fallback (for arrow keys)
                let logical_code = match logical_key {
                    Named(NamedKey::ArrowUp) => 38,
                    Named(NamedKey::ArrowDown) => 40,
                    _ => 0
                };
                if logical_code != 0 {
                    #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                    log::debug!("Keyboard event (logical fallback): {:?} -> code {}", logical_key, logical_code);
                    logical_code
                } else {
                    #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                    log::debug!("Unmapped key: {:?}", code);
                    0
                }
            }
        }
        PhysicalKey::Unidentified(_) => {
            // Fallback to logical key for unidentifiable physical keys (e.g., arrow keys on some systems)
            let code_u32 = match logical_key {
                Named(NamedKey::ArrowUp) => 38,
                Named(NamedKey::ArrowDown) => 40,
                _ => {
                    #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                    log::debug!("Unmapped logical key: {:?}", logical_key);
                    0
                }
            };
            if code_u32 != 0 {
                #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                log::debug!("Keyboard event (logical): {:?} -> code {}", logical_key, code_u32);
            }
            code_u32
        }
    }
}

