# 8. Cross-Platform Strategy

## 8.1 Target Platforms

| Platform | Architecture | Graphics API | Status |
|----------|-------------|--------------|--------|
| Windows | x64, ARM64 | DirectX 12, Vulkan | Primary |
| macOS | x64, ARM64 | Metal | Primary |
| Linux | x64, ARM64 | Vulkan, OpenGL | Primary |
| iOS | ARM64 | Metal | Secondary |
| Android | ARM64, x64 | Vulkan, OpenGL ES | Secondary |
| WebAssembly | wasm32 | WebGPU, WebGL 2 | Tertiary |

## 8.2 Build Matrix

```toml
# Cargo.toml

[lib]
crate-type = ["cdylib"]

[target.'cfg(target_os = "windows")'.dependencies]
winit = "0.29"
wgpu = "0.18"

[target.'cfg(target_os = "macos")'.dependencies]
winit = "0.29"
wgpu = "0.18"

[target.'cfg(target_os = "linux")'.dependencies]
winit = "0.29"
wgpu = "0.18"

[target.'cfg(target_os = "ios")'.dependencies]
winit = "0.29"
wgpu = "0.18"

[target.'cfg(target_os = "android")'.dependencies]
winit = "0.29"
wgpu = "0.18"
```

## 8.3 Platform Abstraction Layer

```rust
// src/platform/mod.rs

#[cfg(target_os = "windows")]
mod desktop;
#[cfg(target_os = "macos")]
mod desktop;
#[cfg(target_os = "linux")]
mod desktop;

#[cfg(any(target_os = "ios", target_os = "android"))]
mod mobile;

#[cfg(target_arch = "wasm32")]
mod web;

// Common interface
pub trait Platform {
    fn init() -> Result<Self, PlatformError>;
    fn create_window(&self, config: WindowConfig) -> Result<PlatformWindow, PlatformError>;
    fn poll_events(&mut self) -> Vec<InputEvent>;
}

// Platform selection
pub fn create_platform() -> Box<dyn Platform> {
    #[cfg(any(target_os = "windows", target_os = "macos", target_os = "linux"))]
    {
        Box::new(desktop::DesktopPlatform::init().unwrap())
    }
    
    #[cfg(any(target_os = "ios", target_os = "android"))]
    {
        Box::new(mobile::MobilePlatform::init().unwrap())
    }
    
    #[cfg(target_arch = "wasm32")]
    {
        Box::new(web::WebPlatform::init().unwrap())
    }
}
```

## 8.4 NuGet Package Structure

```
Engine.Framework.nupkg
├── lib/
│   ├── net10.0/
│   │   └── Engine.Framework.dll
│   └── net10.0-android/
│       └── Engine.Framework.dll
├── runtimes/
│   ├── win-x64/native/
│   │   └── graphics_engine.dll
│   ├── win-arm64/native/
│   │   └── graphics_engine.dll
│   ├── osx-x64/native/
│   │   └── libgraphics_engine.dylib
│   ├── osx-arm64/native/
│   │   └── libgraphics_engine.dylib
│   ├── linux-x64/native/
│   │   └── libgraphics_engine.so
│   ├── linux-arm64/native/
│   │   └── libgraphics_engine.so
│   ├── android-arm64/native/
│   │   └── libgraphics_engine.so
│   └── ios-arm64/native/
│       └── libgraphics_engine.a
└── Engine.Framework.nuspec
```

## 8.5 Platform-Specific Considerations

### Desktop (Windows/macOS/Linux)
- Full window management (resize, minimize, maximize)
- Multi-window support
- Native file dialogs
- High DPI support

### Mobile (iOS/Android)
- Touch input instead of mouse
- Orientation changes
- App lifecycle (suspend/resume)
- OpenGL ES fallback

### Web (WebAssembly)
- Canvas-based rendering
- Browser event handling
- Async asset loading
- Memory constraints

## 8.6 Graphics API Selection Logic

```rust
fn select_graphics_api(platform: Platform) -> GraphicsApi {
    match platform {
        Platform::Windows => {
            // Prefer DirectX 12, fallback to Vulkan
            if supports_dx12() {
                GraphicsApi::DirectX12
            } else {
                GraphicsApi::Vulkan
            }
        }
        Platform::MacOS | Platform::iOS => {
            // Metal only
            GraphicsApi::Metal
        }
        Platform::Linux => {
            // Prefer Vulkan, fallback to OpenGL
            if supports_vulkan() {
                GraphicsApi::Vulkan
            } else {
                GraphicsApi::OpenGL
            }
        }
        Platform::Android => {
            // Prefer Vulkan, fallback to OpenGL ES
            if supports_vulkan() {
                GraphicsApi::Vulkan
            } else {
                GraphicsApi::OpenGLES
            }
        }
        Platform::Web => {
            // Prefer WebGPU, fallback to WebGL 2
            if supports_webgpu() {
                GraphicsApi::WebGPU
            } else {
                GraphicsApi::WebGL2
            }
        }
    }
}
```

