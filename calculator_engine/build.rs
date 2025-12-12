use csbindgen::Builder;
use std::env;
use std::path::PathBuf;

fn main() {
    let out_dir = PathBuf::from(env::var("OUT_DIR").unwrap());
    
    Builder::default()
        .input_extern_file("src/lib.rs")
        .csharp_dll_name("calculator_engine")
        .csharp_namespace("CalculatorApp")
        .csharp_class_name("NativeMethods")
        .csharp_class_accessibility("public")
        .generate_csharp_file(out_dir.join("NativeMethods.g.cs"))
        .unwrap();
    
    println!("cargo:rerun-if-changed=src/lib.rs");
}

