use std::mem;

#[repr(C)]
struct DrawCommandData {
    clear_color: u32,
    rect_x: f32,
    rect_y: f32,
    rect_width: f32,
    rect_height: f32,
    rect_color: u32,
    text_x: f32,
    text_y: f32,
    text_size: f32,
    text_color: u32,
    text_ptr: *const u8,
    text_len: usize,
    _padding: [u8; 0],
}

#[repr(C)]
struct DrawCommand {
    command_type: u32,
    data: DrawCommandData,
}

fn main() {
    println!("DrawCommandData size: {}", mem::size_of::<DrawCommandData>());
    println!("DrawCommand size: {}", mem::size_of::<DrawCommand>());
    println!("u32 size: {}", mem::size_of::<u32>());
    println!("f32 size: {}", mem::size_of::<f32>());
    println!("*const u8 size: {}", mem::size_of::<*const u8>());
    println!("usize size: {}", mem::size_of::<usize>());
}
