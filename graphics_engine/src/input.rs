//! Input handling for keyboard events.
//! 
//! This module handles keyboard input processing and key state management.

use winit::keyboard::{KeyCode, PhysicalKey, Key::Named, NamedKey};
use crate::{InputEvent, KeyEvent, EVENT_KEY};

/// Convert winit KeyCode to u32 using a scalable approach.
/// Uses ASCII codes for letter/number keys, standard codes for special keys.
/// Returns 0 for unmapped keys (C# can handle mapping if needed).
pub fn keycode_to_u32(code: KeyCode) -> u32 {
    match code {
        // Letter keys (A-Z) - use ASCII
        KeyCode::KeyA => 65,
        KeyCode::KeyB => 66,
        KeyCode::KeyC => 67,
        KeyCode::KeyD => 68,
        KeyCode::KeyE => 69,
        KeyCode::KeyF => 70,
        KeyCode::KeyG => 71,
        KeyCode::KeyH => 72,
        KeyCode::KeyI => 73,
        KeyCode::KeyJ => 74,
        KeyCode::KeyK => 75,
        KeyCode::KeyL => 76,
        KeyCode::KeyM => 77,
        KeyCode::KeyN => 78,
        KeyCode::KeyO => 79,
        KeyCode::KeyP => 80,
        KeyCode::KeyQ => 81,
        KeyCode::KeyR => 82,
        KeyCode::KeyS => 83,
        KeyCode::KeyT => 84,
        KeyCode::KeyU => 85,
        KeyCode::KeyV => 86,
        KeyCode::KeyW => 87,
        KeyCode::KeyX => 88,
        KeyCode::KeyY => 89,
        KeyCode::KeyZ => 90,
        
        // Number keys (0-9) - use ASCII
        KeyCode::Digit0 => 48,
        KeyCode::Digit1 => 49,
        KeyCode::Digit2 => 50,
        KeyCode::Digit3 => 51,
        KeyCode::Digit4 => 52,
        KeyCode::Digit5 => 53,
        KeyCode::Digit6 => 54,
        KeyCode::Digit7 => 55,
        KeyCode::Digit8 => 56,
        KeyCode::Digit9 => 57,
        
        // Special keys - standard key codes
        KeyCode::Space => 32,
        KeyCode::Enter => 13,
        KeyCode::Escape => 27,
        KeyCode::Backspace => 8,
        KeyCode::Tab => 9,
        KeyCode::Delete => 127,
        
        // Arrow keys
        KeyCode::ArrowUp => 38,
        KeyCode::ArrowDown => 40,
        KeyCode::ArrowLeft => 37,
        KeyCode::ArrowRight => 39,
        
        // Function keys
        KeyCode::F1 => 112,
        KeyCode::F2 => 113,
        KeyCode::F3 => 114,
        KeyCode::F4 => 115,
        KeyCode::F5 => 116,
        KeyCode::F6 => 117,
        KeyCode::F7 => 118,
        KeyCode::F8 => 119,
        KeyCode::F9 => 120,
        KeyCode::F10 => 121,
        KeyCode::F11 => 122,
        KeyCode::F12 => 123,
        
        // Modifier keys (use standard scan codes)
        KeyCode::ShiftLeft => 160,
        KeyCode::ShiftRight => 161,
        KeyCode::ControlLeft => 162,
        KeyCode::ControlRight => 163,
        KeyCode::AltLeft => 164,
        KeyCode::AltRight => 165,
        
        // For unmapped keys, return 0 - C# can handle mapping
        _ => {
            #[cfg(any(debug_assertions, feature = "verbose-logging"))]
            log::debug!("Unmapped key code: {:?}", code);
            0
        }
    }
}

/// Convert winit keyboard event to InputEvent KeyEvent
/// Uses physical key code when available, falls back to logical key
pub fn keyboard_event_to_input_event(
    physical_key: PhysicalKey,
    logical_key: &winit::keyboard::Key,
    state: winit::event::ElementState,
    repeat: bool,
) -> Option<InputEvent> {
    let (key_code, scan_code) = match physical_key {
        PhysicalKey::Code(code) => {
            let code_u32 = keycode_to_u32(code);
            if code_u32 != 0 {
                (code_u32, code_u32) // Use same value for both (can be improved with actual scan codes)
            } else {
                // Try logical key fallback
                let logical_code = match logical_key {
                    Named(NamedKey::ArrowUp) => 38,
                    Named(NamedKey::ArrowDown) => 40,
                    Named(NamedKey::ArrowLeft) => 37,
                    Named(NamedKey::ArrowRight) => 39,
                    Named(NamedKey::Enter) => 13,
                    Named(NamedKey::Space) => 32,
                    Named(NamedKey::Tab) => 9,
                    Named(NamedKey::Backspace) => 8,
                    Named(NamedKey::Escape) => 27,
                    Named(NamedKey::Delete) => 127,
                    _ => 0,
                };
                if logical_code != 0 {
                    (logical_code, logical_code)
                } else {
                    return None; // Skip unmapped keys
                }
            }
        }
        PhysicalKey::Unidentified(_) => {
            // Try logical key for unidentified physical keys
            let logical_code = match logical_key {
                Named(NamedKey::ArrowUp) => 38,
                Named(NamedKey::ArrowDown) => 40,
                Named(NamedKey::ArrowLeft) => 37,
                Named(NamedKey::ArrowRight) => 39,
                Named(NamedKey::Enter) => 13,
                Named(NamedKey::Space) => 32,
                Named(NamedKey::Tab) => 9,
                Named(NamedKey::Backspace) => 8,
                Named(NamedKey::Escape) => 27,
                Named(NamedKey::Delete) => 127,
                _ => return None,
            };
            (logical_code, logical_code)
        }
    };
    
    let pressed = match state {
        winit::event::ElementState::Pressed => 1,
        winit::event::ElementState::Released => 0,
    };
    
    Some(InputEvent {
        event_type: EVENT_KEY,
        data: crate::InputEventData {
            key: KeyEvent {
                key_code,
                scan_code,
                pressed,
                repeat: if repeat { 1 } else { 0 },
                _padding: [0; 2],
            },
            // Initialize other union members (they'll be ignored based on event_type)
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
    })
}

/// Legacy function for backward compatibility - converts to key code u32
/// This is deprecated in favor of InputEvent system
pub fn keyboard_event_to_keycode(physical_key: PhysicalKey, logical_key: &winit::keyboard::Key) -> u32 {
    match physical_key {
        PhysicalKey::Code(code) => {
            let code_u32 = keycode_to_u32(code);
            if code_u32 != 0 {
                code_u32
            } else {
                // Fallback to logical key
                match logical_key {
                    Named(NamedKey::ArrowUp) => 38,
                    Named(NamedKey::ArrowDown) => 40,
                    Named(NamedKey::ArrowLeft) => 37,
                    Named(NamedKey::ArrowRight) => 39,
                    _ => 0
                }
            }
        }
        PhysicalKey::Unidentified(_) => {
            match logical_key {
                Named(NamedKey::ArrowUp) => 38,
                Named(NamedKey::ArrowDown) => 40,
                Named(NamedKey::ArrowLeft) => 37,
                Named(NamedKey::ArrowRight) => 39,
                _ => 0
            }
        }
    }
}

