use std::mem;

#[repr(C)]
struct DrawCommandData {
    clear_color: u32,
    rect_x: f32,
    rect_y: f32,
    rect_width: f32,
    rect_height: f32,
    rect_color: u32,
    line_x1: f32,
    line_y1: f32,
    line_x2: f32,
    line_y2: f32,
    line_thickness: f32,
    line_color: u32,
    sprite_x: f32,
    sprite_y: f32,
    sprite_width: f32,
    sprite_height: f32,
    sprite_texture_id: u32,
    sprite_source_x: f32,
    sprite_source_y: f32,
    sprite_source_width: f32,
    sprite_source_height: f32,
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
    println!("Expected data offset: {}", mem::size_of::<u32>());
    
    let cmd = unsafe { std::mem::zeroed::<DrawCommand>() };
    let base = &cmd as *const _ as usize;
    let command_type_addr = &cmd.command_type as *const _ as usize;
    let data_addr = &cmd.data as *const _ as usize;
    
    println!("command_type offset: {}", command_type_addr - base);
    println!("data offset: {}", data_addr - base);
    println!("Difference: {}", data_addr - command_type_addr);
}
