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
    println!("Expected if no padding: {}", 4 + 4*4 + 4 + 4*3 + 4 + 8 + 8);
    
    // Check alignment requirements
    println!("u32 align: {}", mem::align_of::<u32>());
    println!("f32 align: {}", mem::align_of::<f32>());
    println!("*const u8 align: {}", mem::align_of::<*const u8>());
    println!("usize align: {}", mem::align_of::<usize>());
    
    // Check if padding is added before text_ptr
    let s = unsafe { std::mem::zeroed::<DrawCommandData>() };
    let base = &s as *const _ as usize;
    let text_color_addr = &s.text_color as *const _ as usize;
    let text_ptr_addr = &s.text_ptr as *const _ as usize;
    
    println!("text_color offset from base: {}", text_color_addr - base);
    println!("text_ptr offset from base: {}", text_ptr_addr - base);
    println!("Gap between text_color and text_ptr: {}", text_ptr_addr - text_color_addr - 4);
}
