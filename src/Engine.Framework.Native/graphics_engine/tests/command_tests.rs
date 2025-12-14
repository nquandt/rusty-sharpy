//! Integration tests for draw commands

use graphics_engine::{
    DrawCommand, DrawCommandData, COMMAND_CLEAR, COMMAND_RECTANGLE, COMMAND_LINE, COMMAND_TEXT,
};

#[test]
fn test_command_type_constants() {
    assert_eq!(COMMAND_CLEAR, 0);
    assert_eq!(COMMAND_RECTANGLE, 1);
    assert_eq!(COMMAND_LINE, 2);
    assert_eq!(COMMAND_TEXT, 3);
}

#[test]
fn test_draw_command_size() {
    // Verify DrawCommand size is reasonable (should be small for cache efficiency)
    let size = std::mem::size_of::<DrawCommand>();
    assert!(size <= 128, "DrawCommand should be <= 128 bytes, got {}", size);
}

#[test]
fn test_draw_command_data_size() {
    // Verify DrawCommandData size matches expectations
    let size = std::mem::size_of::<DrawCommandData>();
    // Should accommodate all command types
    assert!(size >= 48, "DrawCommandData should be at least 48 bytes, got {}", size);
}

#[test]
fn test_clear_command() {
    let cmd = DrawCommand {
        command_type: COMMAND_CLEAR,
        data: DrawCommandData {
            clear_color: 0xFF0000FF, // Red
            ..Default::default()
        },
    };
    
    assert_eq!(cmd.command_type, COMMAND_CLEAR);
    assert_eq!(cmd.data.clear_color, 0xFF0000FF);
}

#[test]
fn test_rectangle_command() {
    let cmd = DrawCommand {
        command_type: COMMAND_RECTANGLE,
        data: DrawCommandData {
            rect_x: 10.0,
            rect_y: 20.0,
            rect_width: 100.0,
            rect_height: 50.0,
            rect_color: 0x00FF00FF, // Green
            ..Default::default()
        },
    };
    
    assert_eq!(cmd.command_type, COMMAND_RECTANGLE);
    assert_eq!(cmd.data.rect_x, 10.0);
    assert_eq!(cmd.data.rect_y, 20.0);
    assert_eq!(cmd.data.rect_width, 100.0);
    assert_eq!(cmd.data.rect_height, 50.0);
    assert_eq!(cmd.data.rect_color, 0x00FF00FF);
}

#[test]
fn test_line_command() {
    let cmd = DrawCommand {
        command_type: COMMAND_LINE,
        data: DrawCommandData {
            line_x1: 0.0,
            line_y1: 0.0,
            line_x2: 100.0,
            line_y2: 100.0,
            line_thickness: 2.0,
            line_color: 0x0000FFFF, // Blue
            ..Default::default()
        },
    };
    
    assert_eq!(cmd.command_type, COMMAND_LINE);
    assert_eq!(cmd.data.line_x1, 0.0);
    assert_eq!(cmd.data.line_y1, 0.0);
    assert_eq!(cmd.data.line_x2, 100.0);
    assert_eq!(cmd.data.line_y2, 100.0);
    assert_eq!(cmd.data.line_thickness, 2.0);
    assert_eq!(cmd.data.line_color, 0x0000FFFF);
}

#[test]
fn test_text_command() {
    let text = "Hello, World!";
    let text_bytes = text.as_bytes();
    
    let cmd = DrawCommand {
        command_type: COMMAND_TEXT,
        data: DrawCommandData {
            text_x: 50.0,
            text_y: 50.0,
            text_size: 24.0,
            text_color: 0xFFFFFFFF, // White
            text_ptr: text_bytes.as_ptr(),
            text_len: text_bytes.len(),
            ..Default::default()
        },
    };
    
    assert_eq!(cmd.command_type, COMMAND_TEXT);
    assert_eq!(cmd.data.text_x, 50.0);
    assert_eq!(cmd.data.text_y, 50.0);
    assert_eq!(cmd.data.text_size, 24.0);
    assert_eq!(cmd.data.text_color, 0xFFFFFFFF);
    assert_eq!(cmd.data.text_len, text_bytes.len());
}

