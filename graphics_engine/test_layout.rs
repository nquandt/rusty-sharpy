#![feature(offset_of)]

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
    unsafe {
        let s = std::mem::zeroed::<DrawCommandData>();
        println!("clear_color offset: {}", (std::ptr::addr_of!(s.clear_color) as usize) - (std::ptr::addr_of!(s) as usize));
        println!("rect_x offset: {}", (std::ptr::addr_of!(s.rect_x) as usize) - (std::ptr::addr_of!(s) as usize));
        println!("rect_color offset: {}", (std::ptr::addr_of!(s.rect_color) as usize) - (std::ptr::addr_of!(s) as usize));
        println!("text_color offset: {}", (std::ptr::addr_of!(s.text_color) as usize) - (std::ptr::addr_of!(s) as usize));
        println!("text_ptr offset: {}", (std::ptr::addr_of!(s.text_ptr) as usize) - (std::ptr::addr_of!(s) as usize));
        println!("text_len offset: {}", (std::ptr::addr_of!(s.text_len) as usize) - (std::ptr::addr_of!(s) as usize));
    }
}
