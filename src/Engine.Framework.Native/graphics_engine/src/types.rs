//! FFI types, constants, and error codes.
//! 
//! This module contains all types that are exposed across the FFI boundary
//! and must match the C# definitions exactly.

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
// WINDOW TYPES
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

