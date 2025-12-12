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

fn main() {
    println!("DrawCommandData size: {}", mem::size_of::<DrawCommandData>());
    println!("clear_color offset: {}", offset_of!(DrawCommandData, clear_color));
    println!("rect_x offset: {}", offset_of!(DrawCommandData, rect_x));
    println!("rect_y offset: {}", offset_of!(DrawCommandData, rect_y));
    println!("rect_width offset: {}", offset_of!(DrawCommandData, rect_width));
    println!("rect_height offset: {}", offset_of!(DrawCommandData, rect_height));
    println!("rect_color offset: {}", offset_of!(DrawCommandData, rect_color));
    println!("text_x offset: {}", offset_of!(DrawCommandData, text_x));
    println!("text_y offset: {}", offset_of!(DrawCommandData, text_y));
    println!("text_size offset: {}", offset_of!(DrawCommandData, text_size));
    println!("text_color offset: {}", offset_of!(DrawCommandData, text_color));
    println!("text_ptr offset: {}", offset_of!(DrawCommandData, text_ptr));
    println!("text_len offset: {}", offset_of!(DrawCommandData, text_len));
}
