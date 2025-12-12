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
    println!("DrawCommand size: {}", mem::size_of::<DrawCommand>());
    println!("DrawCommandData size: {}", mem::size_of::<DrawCommandData>());
    println!("u32 size: {}", mem::size_of::<u32>());
    
    let s = unsafe { std::mem::zeroed::<DrawCommand>() };
    let base = &s as *const _ as usize;
    let command_type_addr = &s.command_type as *const _ as usize;
    let data_addr = &s.data as *const _ as usize;
    let clear_color_addr = &s.data.clear_color as *const _ as usize;
    
    println!("command_type offset: {}", command_type_addr - base);
    println!("data offset: {}", data_addr - base);
    println!("data.clear_color offset: {}", clear_color_addr - base);
    println!("Gap between command_type and data: {}", data_addr - command_type_addr - 4);
}
