// Calculate offsets for DrawCommandData fields
// u32 = 4 bytes, f32 = 4 bytes, *const u8 = 8 bytes, usize = 8 bytes
let mut offset = 0;
println!("clear_color: {}", offset); offset += 4; // u32
println!("rect_x: {}", offset); offset += 4; // f32
println!("rect_y: {}", offset); offset += 4; // f32
println!("rect_width: {}", offset); offset += 4; // f32
println!("rect_height: {}", offset); offset += 4; // f32
println!("rect_color: {}", offset); offset += 4; // u32
println!("line_x1: {}", offset); offset += 4; // f32
println!("line_y1: {}", offset); offset += 4; // f32
println!("line_x2: {}", offset); offset += 4; // f32
println!("line_y2: {}", offset); offset += 4; // f32
println!("line_thickness: {}", offset); offset += 4; // f32
println!("line_color: {}", offset); offset += 4; // u32
println!("sprite_x: {}", offset); offset += 4; // f32
println!("sprite_y: {}", offset); offset += 4; // f32
println!("sprite_width: {}", offset); offset += 4; // f32
println!("sprite_height: {}", offset); offset += 4; // f32
println!("sprite_texture_id: {}", offset); offset += 4; // u32
println!("sprite_source_x: {}", offset); offset += 4; // f32
println!("sprite_source_y: {}", offset); offset += 4; // f32
println!("sprite_source_width: {}", offset); offset += 4; // f32
println!("sprite_source_height: {}", offset); offset += 4; // f32
println!("text_x: {}", offset); offset += 4; // f32
println!("text_y: {}", offset); offset += 4; // f32
println!("text_size: {}", offset); offset += 4; // f32
println!("text_color: {}", offset); offset += 4; // u32
// text_ptr needs 8-byte alignment
let align_to_8 = (offset + 7) & !7;
println!("text_ptr: {} (aligned from {})", align_to_8, offset); offset = align_to_8 + 8; // *const u8
println!("text_len: {}", offset); offset += 8; // usize
println!("Total size: {}", offset);
