use regex::Regex;

fn main() {
    let test_input = r#"[StructLayout(LayoutKind.Sequential)]
    internal unsafe partial struct DrawCommandData
    {
        public uint clear_color;
        public float rect_x;
        public float rect_y;
        public float rect_width;
        public float rect_height;
        public uint rect_color;
        public float text_x;
        public float text_y;
        public float text_size;
        public uint text_color;
        public byte* text_ptr;
        public nuint text_len;
        public fixed byte _padding[1];
    }"#;
    
    let pattern = r#"(?s)\[StructLayout\(LayoutKind\.Sequential\)\]\s+internal unsafe partial struct DrawCommandData\s+\{\s+public uint clear_color;\s+public float rect_x;\s+public float rect_y;\s+public float rect_width;\s+public float rect_height;\s+public uint rect_color;\s+public float text_x;\s+public float text_y;\s+public float text_size;\s+public uint text_color;\s+public byte\* text_ptr;\s+public nuint text_len;\s+public fixed byte _padding\[1\];\s+\}"#;
    
    let regex = Regex::new(pattern).unwrap();
    if regex.is_match(test_input) {
        println!("Pattern matches!");
    } else {
        println!("Pattern does NOT match!");
        println!("Input length: {}", test_input.len());
    }
}
