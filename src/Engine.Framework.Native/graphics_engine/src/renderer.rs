//! Rendering backend using wgpu.
//! Handles GPU initialization, command processing, and rendering.

use std::sync::Arc;
use wgpu::*;
use wgpu::util::DeviceExt;
use winit::window::Window;
use bytemuck::{Pod, Zeroable};
use rusttype::{Font, Scale, point};

use crate::{DrawCommand, RectangleData, COMMAND_CLEAR, COMMAND_RECTANGLE, COMMAND_LINE, COMMAND_TEXT};

/// Vertex for rectangle rendering
#[repr(C)]
#[derive(Copy, Clone, Debug, Pod, Zeroable)]
struct Vertex {
    position: [f32; 2],
    color: [f32; 4],
}

/// Rendering state for a window
pub struct RenderState {
    pub surface: Surface<'static>,
    pub device: Arc<Device>,
    pub queue: Arc<Queue>,
    #[allow(dead_code)] // Used in resize() method
    pub config: SurfaceConfiguration,
    #[allow(dead_code)] // Used in resize() method
    pub size: winit::dpi::PhysicalSize<u32>,
    #[allow(dead_code)] // Kept alive to maintain command_buffer_ptr validity
    pub command_buffer: Vec<DrawCommand>,
    pub command_buffer_ptr: *mut DrawCommand, // Safe: points to Vec data, Vec is Send
    pub command_capacity: usize,
    render_pipeline: RenderPipeline,
    // Fonts for text rendering - data is leaked to create 'static lifetime
    #[allow(dead_code)] // Font data is leaked, we don't need to read it
    font_data: Vec<u8>,
    font: Font<'static>,
    #[allow(dead_code)] // Bold font data is leaked, we don't need to read it
    bold_font_data: Vec<u8>,
    bold_font: Option<Font<'static>>, // None if bold font not available
}

// Safety: RenderState is Send because command_buffer_ptr points to Vec data
// and Vec<DrawCommand> is Send (DrawCommand is Copy and contains no non-Send types)
unsafe impl Send for RenderState {}

impl RenderState {
    /// Measure text dimensions without rendering
    /// Returns (width, height, ascent) where:
    /// - width: total text width
    /// - height: total text height (ascent + descent)
    /// - ascent: font's vertical ascent (used for baseline positioning)
    pub fn measure_text_with_ascent(&self, text: &str, size: f32, bold: bool) -> (f32, f32, f32) {
        // Select font based on bold flag
        let font = if bold {
            self.bold_font.as_ref().unwrap_or(&self.font)
        } else {
            &self.font
        };
        
        if text.is_empty() {
            let scale = Scale::uniform(size);
            let v_metrics = font.v_metrics(scale);
            return (0.0, size * 1.2, v_metrics.ascent);
        }
        
        let scale = Scale::uniform(size);
        let v_metrics = font.v_metrics(scale);
        let mut width = 0.0;
        let mut max_ascent = 0.0;
        let mut max_descent = 0.0;
        
        for ch in text.chars() {
            if ch == '\n' {
                // For now, just track width of longest line
                // Multi-line support would need more complex logic
                continue;
            }
            
            let glyph = font.glyph(ch).scaled(scale);
            let h_metrics = glyph.h_metrics();
            width += h_metrics.advance_width;
            
            if let Some(bounding_box) = glyph.exact_bounding_box() {
                let glyph_ascent = -bounding_box.min.y;
                let glyph_descent = bounding_box.max.y;
                max_ascent = if max_ascent > glyph_ascent { max_ascent } else { glyph_ascent };
                max_descent = if max_descent > glyph_descent { max_descent } else { glyph_descent };
            }
        }
        
        // Use actual metrics if available, otherwise use font metrics
        let height = if max_ascent > 0.0 || max_descent > 0.0 {
            max_ascent + max_descent
        } else {
            v_metrics.ascent - v_metrics.descent
        };
        
        let final_height = if height > size * 1.2f32 { height } else { size * 1.2f32 };
        (width, final_height, v_metrics.ascent) // Return width, height, and font ascent
    }
    
    /// Measure text dimensions without rendering
    pub fn measure_text(&self, text: &str, size: f32, bold: bool) -> (f32, f32) {
        let (width, height, _) = self.measure_text_with_ascent(text, size, bold);
        (width, height)
    }
    
    pub fn new(window: &Window, vsync: bool) -> Result<Self, String> {
        let size = window.inner_size();
        
        // Create wgpu instance
        let instance = Instance::default();
        
        // Create surface (unsafe because window lifetime isn't 'static)
        // Safety: The window will outlive RenderState because it's stored in WindowEntry
        use wgpu::SurfaceTargetUnsafe;
        use raw_window_handle::{HasDisplayHandle, HasWindowHandle};
        let raw_display_handle = window.display_handle()
            .map_err(|e| format!("Failed to get display handle: {:?}", e))?
            .as_raw();
        let raw_window_handle = window.window_handle()
            .map_err(|e| format!("Failed to get window handle: {:?}", e))?
            .as_raw();
        
        let surface = unsafe {
            instance.create_surface_unsafe(SurfaceTargetUnsafe::RawHandle {
                raw_display_handle,
                raw_window_handle,
            })
            .map_err(|e| format!("Failed to create surface: {:?}", e))?
        };
        
        // Request adapter (blocking)
        let adapter = pollster::block_on(
            instance.request_adapter(&RequestAdapterOptions {
                power_preference: PowerPreference::default(),
                compatible_surface: Some(&surface),
                force_fallback_adapter: false,
            })
        )
        .map_err(|e| format!("Failed to find suitable adapter: {:?}", e))?;
        
        // Request device (blocking)
        let (device, queue) = pollster::block_on(
            adapter.request_device(&DeviceDescriptor::default())
        )
        .map_err(|e| format!("Failed to request device: {:?}", e))?;
        
        let device = Arc::new(device);
        let queue = Arc::new(queue);
        
        // Configure surface
        let surface_caps = surface.get_capabilities(&adapter);
        let surface_format = surface_caps
            .formats
            .iter()
            .copied()
            .find(|f| f.is_srgb())
            .unwrap_or(surface_caps.formats[0]);
        
        // Choose present mode based on VSync setting
        let present_mode = if vsync {
            PresentMode::AutoVsync
        } else {
            PresentMode::AutoNoVsync
        };
        
        let config = SurfaceConfiguration {
            usage: TextureUsages::RENDER_ATTACHMENT,
            format: surface_format,
            width: size.width,
            height: size.height,
            present_mode,
            alpha_mode: surface_caps.alpha_modes[0],
            view_formats: vec![],
            desired_maximum_frame_latency: 2,
        };
        
        surface.configure(&device, &config);
        
        // Create render pipeline for rectangles
        let render_pipeline = create_render_pipeline(&device, &config);
        
        // Allocate command buffer (10,000 commands = ~640KB)
        let command_capacity = 10_000;
        let mut command_buffer = Vec::<DrawCommand>::with_capacity(command_capacity);
        // Initialize command buffer with zeroed commands
        command_buffer.clear();
        command_buffer.reserve(command_capacity);
        unsafe {
            command_buffer.set_len(command_capacity);
            std::ptr::write_bytes(command_buffer.as_mut_ptr(), 0, command_capacity);
        }
        
        let command_buffer_ptr = command_buffer.as_mut_ptr();
        
        // Load default fonts for text rendering (regular and bold)
        let (font_data, font_opt) = load_default_font(false)?;
        let font = font_opt.expect("Regular font should always be available");
        let (bold_font_data, bold_font) = load_default_font(true).unwrap_or((Vec::new(), None));
        
        Ok(Self {
            surface,
            device,
            queue,
            config,
            size,
            command_buffer,
            command_buffer_ptr,
            command_capacity,
            render_pipeline,
            font_data,
            font,
            bold_font_data,
            bold_font,
        })
    }
    
    /// Resize the surface when window is resized
    pub fn resize(&mut self, new_size: winit::dpi::PhysicalSize<u32>) {
        if new_size.width > 0 && new_size.height > 0 {
            self.size = new_size;
            self.config.width = new_size.width;
            self.config.height = new_size.height;
            self.surface.configure(&self.device, &self.config);
            // Recreate render pipeline with new size (though it doesn't depend on size)
            self.render_pipeline = create_render_pipeline(&self.device, &self.config);
        }
    }
    
    pub fn render(&mut self, command_count: usize) -> Result<(), String> {
        let output = self
            .surface
            .get_current_texture()
            .map_err(|e| format!("Failed to get current texture: {:?}", e))?;

        let view = output
            .texture
            .create_view(&TextureViewDescriptor::default());

        // Process commands first to determine clear color and collect rectangles
        let commands = unsafe {
            std::slice::from_raw_parts(self.command_buffer_ptr, command_count)
        };

        // Find clear command
        let mut clear_color = [0.0, 0.0, 0.0, 1.0]; // Default to black
        let mut rectangles = Vec::new();
        let mut text_commands: Vec<(f32, f32, f32, u32, *const u8, usize, bool)> = Vec::new();

        for (i, cmd) in commands.iter().enumerate() {
            // Debug logging - only compiled in debug builds or with verbose-logging feature
            #[cfg(any(debug_assertions, feature = "verbose-logging"))]
            {
                if i < 10 {
                    log::debug!("Command[{}]: type={}, rect_x={:.1}, rect_y={:.1}, clear_color=0x{:08X}", 
                        i, cmd.command_type, cmd.data.rect_x, cmd.data.rect_y, cmd.data.clear_color);
                }
            }
            #[cfg(not(any(debug_assertions, feature = "verbose-logging")))]
            let _i = i; // Suppress unused variable warning in release builds
            match cmd.command_type {
                COMMAND_CLEAR => {
                    clear_color = unpack_color(cmd.data.clear_color);
                    #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                    log::debug!("Clear color: R={:.2}, G={:.2}, B={:.2}, A={:.2}", 
                        clear_color[0], clear_color[1], clear_color[2], clear_color[3]);
                }
                COMMAND_RECTANGLE => {
                    let rect = RectangleData {
                        x: cmd.data.rect_x,
                        y: cmd.data.rect_y,
                        width: cmd.data.rect_width,
                        height: cmd.data.rect_height,
                        color: cmd.data.rect_color,
                    };
                    // Debug logging - only compiled in debug builds or with verbose-logging feature
                    #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                    if rectangles.len() < 5 {
                        log::debug!("Rectangle {}: x={:.1}, y={:.1}, w={:.1}, h={:.1}, color=0x{:08X}", 
                            rectangles.len(), rect.x, rect.y, rect.width, rect.height, rect.color);
                    }
                    rectangles.push(rect);
                }
                COMMAND_LINE => {
                    // Convert line to rectangle (thick line)
                    // For simplicity, we'll render lines as axis-aligned rectangles
                    // A proper implementation would use rotation, but this works for most cases
                    let x1 = cmd.data.line_x1;
                    let y1 = cmd.data.line_y1;
                    let x2 = cmd.data.line_x2;
                    let y2 = cmd.data.line_y2;
                    let thickness = cmd.data.line_thickness.max(1.0);
                    let color = cmd.data.line_color;
                    
                    // Calculate line direction
                    let dx = x2 - x1;
                    let dy = y2 - y1;
                    let length = (dx * dx + dy * dy).sqrt();
                    
                    if length > 0.0 {
                        // For simplicity, render as a rectangle that covers the line
                        // This is an approximation - proper line rendering would use rotation
                        let min_x = x1.min(x2) - thickness * 0.5;
                        let min_y = y1.min(y2) - thickness * 0.5;
                        let max_x = x1.max(x2) + thickness * 0.5;
                        let max_y = y1.max(y2) + thickness * 0.5;
                        
                        rectangles.push(RectangleData {
                            x: min_x,
                            y: min_y,
                            width: max_x - min_x,
                            height: max_y - min_y,
                            color,
                        });
                    }
                }
                COMMAND_TEXT => {
                    // Extract bold flag from text_size (using sign bit or a separate field)
                    // For now, we'll use a separate field in the command data
                    // Check if we have a bold flag field, otherwise default to false
                    let is_bold = cmd.data.text_bold != 0;
                    
                    // Log text commands to see what text is being rendered
                    #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                    if text_commands.len() < 10 {
                        unsafe {
                            let text_slice = std::slice::from_raw_parts(cmd.data.text_ptr, cmd.data.text_len);
                            let text_str = String::from_utf8_lossy(text_slice);
                            log::debug!("Text command {}: x={:.1}, y={:.1}, size={:.1}, bold={}, text='{}'",
                                text_commands.len(), cmd.data.text_x, cmd.data.text_y, cmd.data.text_size, is_bold, text_str);
                        }
                    }
                    text_commands.push((cmd.data.text_x, cmd.data.text_y, cmd.data.text_size, cmd.data.text_color, cmd.data.text_ptr, cmd.data.text_len, is_bold));
                }
                _ => {
                    // Unknown command type - silently skip in release builds
                    #[cfg(debug_assertions)]
                    log::warn!("Unknown command type: {}", cmd.command_type);
                }
            }
        }
        
        // Now create encoder and render pass with the correct clear color
            let mut encoder = self
            .device
            .create_command_encoder(&CommandEncoderDescriptor {
                label: None, // No label in release for performance
            });
        
        {
            let mut render_pass = encoder.begin_render_pass(&RenderPassDescriptor {
                label: None, // No label in release for performance
                color_attachments: &[Some(RenderPassColorAttachment {
                    view: &view,
                    resolve_target: None,
                    ops: Operations {
                        load: LoadOp::Clear(Color {
                            r: clear_color[0] as f64,
                            g: clear_color[1] as f64,
                            b: clear_color[2] as f64,
                            a: clear_color[3] as f64,
                        }),
                        store: StoreOp::Store,
                    },
                    depth_slice: None,
                })],
                depth_stencil_attachment: None,
                occlusion_query_set: None,
                timestamp_writes: None,
            });
            
            // Set viewport once (applies to all draws)
            render_pass.set_viewport(0.0, 0.0, self.size.width as f32, self.size.height as f32, 0.0, 1.0);
            render_pass.set_pipeline(&self.render_pipeline);
            
            // Collect all rectangles (including text rectangles) into one batch
            let mut all_rectangles = rectangles;
            
            // Process text commands and convert to rectangles
            if !text_commands.is_empty() {
                for (x, y, size, color, text_ptr, text_len, is_bold) in &text_commands {
                    if text_ptr.is_null() || *text_len == 0 {
                        continue;
                    }
                    
                    // Read UTF-8 string from pointer
                    let text_bytes = unsafe {
                        std::slice::from_raw_parts(*text_ptr, *text_len)
                    };
                    
                    let Ok(text) = std::str::from_utf8(text_bytes) else {
                        continue;
                    };
                    
                    // Select font based on bold flag
                    let font = if *is_bold {
                        self.bold_font.as_ref().unwrap_or(&self.font)
                    } else {
                        &self.font
                    };
                    
                    // Rasterize text using rusttype
                    let scale = Scale::uniform(*size);
                    let v_metrics = font.v_metrics(scale);
                    let mut current_x = *x;
                    let start_y = *y + v_metrics.ascent;
                    
                    for ch in text.chars() {
                        if ch == '\n' {
                            current_x = *x;
                            continue;
                        }
                        
                        // Get glyph and rasterize
                        let glyph = font.glyph(ch).scaled(scale).positioned(point(current_x, start_y));
                        let pixel_rects = rasterize_glyph(&glyph, *color);
                        all_rectangles.extend(pixel_rects);
                        
                        // Advance to next character position
                        current_x += glyph.unpositioned().h_metrics().advance_width;
                    }
                }
            }
            
            // Single draw call for all rectangles (rectangles + text)
            if !all_rectangles.is_empty() {
                // Convert all rectangles to vertices
                // Debug logging - only compiled in debug builds or with verbose-logging feature
                #[cfg(any(debug_assertions, feature = "verbose-logging"))]
                {
                    let num_command_rects = all_rectangles.len() - text_commands.len(); // Approximate: text adds rectangles
                    log::debug!("Rendering {} rectangles (approx {} from commands, {} from text) with window size: {}x{}", 
                        all_rectangles.len(), num_command_rects, text_commands.len(), 
                        self.size.width, self.size.height);
                    if let Some(first_rect) = all_rectangles.first() {
                        log::debug!("First rectangle: x={}, y={}, w={}, h={}", first_rect.x, first_rect.y, first_rect.width, first_rect.height);
                    }
                    // Log a few more rectangles to see variety (especially larger ones)
                    let mut large_rects_logged = 0;
                    for (i, rect) in all_rectangles.iter().enumerate() {
                        if i < 5 || (rect.width > 10.0 && rect.height > 10.0 && large_rects_logged < 5) {
                            log::debug!("Rect[{}]: x={:.1}, y={:.1}, w={:.1}, h={:.1}, color=0x{:08X}", 
                                i, rect.x, rect.y, rect.width, rect.height, rect.color);
                            if rect.width > 10.0 && rect.height > 10.0 {
                                large_rects_logged += 1;
                            }
                        }
                    }
                }
                let vertices = rectangles_to_vertices(&all_rectangles, self.size.width as f32, self.size.height as f32);
                
                // Create vertex buffer
                let vertex_buffer = self.device.create_buffer_init(&util::BufferInitDescriptor {
                    label: None, // No label in release for performance
                    contents: bytemuck::cast_slice(&vertices),
                    usage: BufferUsages::VERTEX,
                });
                
                render_pass.set_vertex_buffer(0, vertex_buffer.slice(..));
                render_pass.draw(0..vertices.len() as u32, 0..1);
            }
            
        }
        
        self.queue.submit(std::iter::once(encoder.finish()));
        output.present();
        
        Ok(())
    }
}

/// Create render pipeline for rectangle rendering
fn create_render_pipeline(device: &Device, config: &SurfaceConfiguration) -> RenderPipeline {
    // Simple shader for solid color rectangles
    let shader = device.create_shader_module(ShaderModuleDescriptor {
        label: Some("Rectangle Shader"),
        source: ShaderSource::Wgsl(include_str!("shaders/rectangle.wgsl").into()),
    });
    
    let render_pipeline_layout = device.create_pipeline_layout(&PipelineLayoutDescriptor {
        label: Some("Render Pipeline Layout"),
        bind_group_layouts: &[],
        push_constant_ranges: &[],
    });
    
    device.create_render_pipeline(&RenderPipelineDescriptor {
        label: Some("Render Pipeline"),
        layout: Some(&render_pipeline_layout),
        vertex: VertexState {
            module: &shader,
            entry_point: Some("vs_main"),
            buffers: &[VertexBufferLayout {
                array_stride: std::mem::size_of::<Vertex>() as u64,
                step_mode: VertexStepMode::Vertex,
                attributes: &[
                    VertexAttribute {
                        offset: 0,
                        shader_location: 0,
                        format: VertexFormat::Float32x2,
                    },
                    VertexAttribute {
                        offset: std::mem::size_of::<[f32; 2]>() as u64,
                        shader_location: 1,
                        format: VertexFormat::Float32x4,
                    },
                ],
            }],
            compilation_options: PipelineCompilationOptions::default(),
        },
        fragment: Some(FragmentState {
            module: &shader,
            entry_point: Some("fs_main"),
            targets: &[Some(ColorTargetState {
                format: config.format,
                // Use alpha blending for proper anti-aliasing and transparency
                blend: Some(BlendState {
                    color: BlendComponent {
                        src_factor: BlendFactor::SrcAlpha,
                        dst_factor: BlendFactor::OneMinusSrcAlpha,
                        operation: BlendOperation::Add,
                    },
                    alpha: BlendComponent {
                        src_factor: BlendFactor::One,
                        dst_factor: BlendFactor::OneMinusSrcAlpha,
                        operation: BlendOperation::Add,
                    },
                }),
                write_mask: ColorWrites::ALL,
            })],
            compilation_options: PipelineCompilationOptions::default(),
        }),
        primitive: PrimitiveState {
            topology: PrimitiveTopology::TriangleList,
            strip_index_format: None,
            front_face: FrontFace::Ccw,
            cull_mode: None, // Disable culling for now to see if that's the issue
            polygon_mode: PolygonMode::Fill,
            unclipped_depth: false,
            conservative: false,
        },
        depth_stencil: None,
        multisample: MultisampleState {
            count: 1,
            mask: !0,
            alpha_to_coverage_enabled: false,
        },
        multiview: None,
        cache: None,
    })
}

/// Convert rectangles to vertices (2 triangles per rectangle)
fn rectangles_to_vertices(rects: &[RectangleData], window_width: f32, window_height: f32) -> Vec<Vertex> {
    let mut vertices = Vec::with_capacity(rects.len() * 6);
    
        for rect in rects {
        let color = unpack_color(rect.color);
        
        // Convert from screen coordinates (top-left origin) to NDC (bottom-left origin, -1 to 1)
        // Convert to NDC coordinates (-1 to 1, with origin at center)
        // Screen: (0,0) at top-left, (width, height) at bottom-right
        // NDC: (-1,-1) at bottom-left, (1,1) at top-right
        let x0 = (rect.x / window_width) * 2.0 - 1.0;
        let y0 = 1.0 - (rect.y / window_height) * 2.0; // Flip Y: screen top=0 -> NDC top=1
        let x1 = ((rect.x + rect.width) / window_width) * 2.0 - 1.0;
        let y1 = 1.0 - ((rect.y + rect.height) / window_height) * 2.0; // Flip Y
        
        // Triangle 1: top-left, top-right, bottom-left
        vertices.push(Vertex {
            position: [x0, y0],
            color,
        });
        vertices.push(Vertex {
            position: [x1, y0],
            color,
        });
        vertices.push(Vertex {
            position: [x0, y1],
            color,
        });
        
        // Triangle 2: top-right, bottom-right, bottom-left
        vertices.push(Vertex {
            position: [x1, y0],
            color,
        });
        vertices.push(Vertex {
            position: [x1, y1],
            color,
        });
        vertices.push(Vertex {
            position: [x0, y1],
            color,
        });
    }
    
    vertices
}

/// Unpack RGBA color from u32 (0xAABBGGRR format)
fn unpack_color(color: u32) -> [f32; 4] {
    let r = ((color >> 0) & 0xFF) as f32 / 255.0;
    let g = ((color >> 8) & 0xFF) as f32 / 255.0;
    let b = ((color >> 16) & 0xFF) as f32 / 255.0;
    let a = ((color >> 24) & 0xFF) as f32 / 255.0;
    [r, g, b, a]
}

/// Load default font for text rendering
/// Returns (font_data, font) tuple where font_data keeps the font alive
/// Tries common system font paths
/// If bold is true, tries to load a bold variant
fn load_default_font(bold: bool) -> Result<(Vec<u8>, Option<Font<'static>>), String> {
    // Try common system font paths
    // Prefer Arial/Helvetica for better readability, fall back to Consola if needed
    let font_paths: Vec<&str> = if bold {
        vec![
            #[cfg(target_os = "windows")]
            "C:\\Windows\\Fonts\\arialbd.ttf",  // Arial Bold
            #[cfg(target_os = "windows")]
            "C:\\Windows\\Fonts\\calibrib.ttf",  // Calibri Bold
            #[cfg(target_os = "windows")]
            "C:\\Windows\\Fonts\\segoeuib.ttf",  // Segoe UI Bold
            #[cfg(target_os = "windows")]
            "C:\\Windows\\Fonts\\arial.ttf",  // Fallback to regular if bold not found
            #[cfg(target_os = "macos")]
            "/System/Library/Fonts/Supplemental/Arial Bold.ttf",
            #[cfg(target_os = "macos")]
            "/System/Library/Fonts/Helvetica-Bold.ttf",
            #[cfg(target_os = "macos")]
            "/System/Library/Fonts/Helvetica.ttc",  // Fallback
            #[cfg(target_os = "linux")]
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
            #[cfg(target_os = "linux")]
            "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
            #[cfg(target_os = "linux")]
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",  // Fallback
        ]
    } else {
        vec![
            #[cfg(target_os = "windows")]
            "C:\\Windows\\Fonts\\arial.ttf",  // Arial - better for UI text
            #[cfg(target_os = "windows")]
            "C:\\Windows\\Fonts\\calibri.ttf",  // Calibri - modern, readable
            #[cfg(target_os = "windows")]
            "C:\\Windows\\Fonts\\consola.ttf",  // Consola - monospace fallback
            #[cfg(target_os = "windows")]
            "C:\\Windows\\Fonts\\segoeui.ttf",  // Segoe UI - Windows default
            #[cfg(target_os = "macos")]
            "/System/Library/Fonts/Helvetica.ttc",
            #[cfg(target_os = "macos")]
            "/System/Library/Fonts/SFNSDisplay.ttf",
            #[cfg(target_os = "macos")]
            "/System/Library/Fonts/Supplemental/Arial.ttf",
            #[cfg(target_os = "linux")]
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            #[cfg(target_os = "linux")]
            "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
            #[cfg(target_os = "linux")]
            "/usr/share/fonts/truetype/liberation/LiberationMono-Regular.ttf",
        ]
    };
    
    for path in font_paths.iter() {
        if let Ok(font_data) = std::fs::read(path) {
            // Leak the font data to create a 'static lifetime
            // This is acceptable for a default font that lives for the application lifetime
            let leaked_data = Box::leak(font_data.into_boxed_slice());
            if let Some(font) = Font::try_from_bytes(leaked_data) {
                log::info!("Loaded {} font from: {}", if bold { "bold" } else { "regular" }, path);
                // Return empty vec since we leaked the data (it's now 'static)
                return Ok((Vec::new(), Some(font)));
            }
        }
    }
    
    if bold {
        // For bold, it's okay to return None if not found - we'll fall back to regular
        Ok((Vec::new(), None))
    } else {
        Err("No suitable font found. Please ensure a system font is available.".to_string())
    }
}

/// Rasterize a glyph to pixel rectangles
fn rasterize_glyph(glyph: &rusttype::PositionedGlyph, color: u32) -> Vec<RectangleData> {
    let mut rects = Vec::new();
    
    // Get the pixel bounding box
    if let Some(bb) = glyph.pixel_bounding_box() {
        // Rasterize the glyph with sub-pixel anti-aliasing
        // Use a reasonable threshold to balance quality and sharpness
        glyph.draw(|x, y, v| {
            // Use a threshold of 0.3 to get good anti-aliasing without making text look blurry
            // Lower values (like 0.1) make text look bulky and blurry
            // Higher values (like 0.5) make text look jagged
            if v > 0.3 {
                let pixel_x = bb.min.x as f32 + x as f32;
                let pixel_y = bb.min.y as f32 + y as f32;
                
                // Apply alpha blending based on coverage value
                // For now, we'll use the color as-is, but we could blend with background
                // The coverage value (v) ranges from 0.0 to 1.0
                let alpha = (v * 255.0) as u8;
                let blended_color = blend_alpha(color, alpha);
                
                rects.push(RectangleData {
                    x: pixel_x,
                    y: pixel_y,
                    width: 1.0,
                    height: 1.0,
                    color: blended_color,
                });
            }
        });
    }
    
    rects
}

/// Blend color with alpha value
/// color is in 0xAABBGGRR format, alpha is 0-255
fn blend_alpha(color: u32, alpha: u8) -> u32 {
    // Extract RGB components (0xAABBGGRR format)
    // Format: AABBGGRR where:
    //   Bits 0-7:   R (red)
    //   Bits 8-15:  G (green)
    //   Bits 16-23: B (blue)
    //   Bits 24-31: A (alpha)
    let r = ((color >> 0) & 0xFF) as u32;   // Bits 0-7
    let g = ((color >> 8) & 0xFF) as u32;    // Bits 8-15
    let b = ((color >> 16) & 0xFF) as u32;   // Bits 16-23
    let a = alpha as u32;
    
    // Pack back with new alpha (0xAABBGGRR format)
    (a << 24) | (b << 16) | (g << 8) | r
}

/// Simple 5x7 bitmap font - each character is represented as 7 rows of 5 bits
/// Returns rectangles representing the pixels that should be drawn for a character
/// DEPRECATED: Use rusttype rasterization instead
#[allow(dead_code)]
fn char_to_glyph_rectangles(ch: char, x: f32, y: f32, pixel_size: f32, color: u32) -> Vec<RectangleData> {
    // Simple bitmap font data - 5x7 pixels per character
    // Each character is 7 u8 values, each representing a row (5 bits per row)
    let font_data: &[u8] = match ch {
        '0'..='9' => &FONT_DIGITS[(ch as usize - '0' as usize) * 7..][..7],
        'A'..='Z' => &FONT_UPPERCASE[(ch as usize - 'A' as usize) * 7..][..7],
        'a'..='z' => &FONT_LOWERCASE[(ch as usize - 'a' as usize) * 7..][..7],
        ' ' => &[0, 0, 0, 0, 0, 0, 0], // Space
        ':' => &[0, 0b00100, 0, 0, 0, 0b00100, 0], // Colon
        '.' => &[0, 0, 0, 0, 0, 0, 0b00100], // Period
        '-' => &[0, 0, 0, 0b11111, 0, 0, 0], // Minus
        _ => &[0, 0, 0, 0, 0, 0, 0], // Unknown character
    };
    
    let mut rects = Vec::new();
    
    // Render each row
    for (row_idx, row_data) in font_data.iter().enumerate() {
        let row_y = y + (row_idx as f32 * pixel_size);
        
        // Render each column (5 columns)
        for col_idx in 0..5 {
            if (row_data >> (4 - col_idx)) & 1 != 0 {
                // This pixel should be drawn
                rects.push(RectangleData {
                    x: x + (col_idx as f32 * pixel_size),
                    y: row_y,
                    width: pixel_size,
                    height: pixel_size,
                    color,
                });
            }
        }
    }
    
    rects
}

// Simple 5x7 bitmap font data
// Each character is 7 bytes (one per row), each byte has 5 bits representing columns
const FONT_DIGITS: &[u8] = &[
    // 0
    0b01110, 0b10001, 0b10011, 0b10101, 0b11001, 0b10001, 0b01110,
    // 1
    0b00100, 0b01100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110,
    // 2
    0b01110, 0b10001, 0b00001, 0b00110, 0b01000, 0b10000, 0b11111,
    // 3
    0b01110, 0b10001, 0b00001, 0b00110, 0b00001, 0b10001, 0b01110,
    // 4
    0b00010, 0b00110, 0b01010, 0b10010, 0b11111, 0b00010, 0b00010,
    // 5
    0b11111, 0b10000, 0b11110, 0b00001, 0b00001, 0b10001, 0b01110,
    // 6
    0b00110, 0b01000, 0b10000, 0b11110, 0b10001, 0b10001, 0b01110,
    // 7
    0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b01000, 0b01000,
    // 8
    0b01110, 0b10001, 0b10001, 0b01110, 0b10001, 0b10001, 0b01110,
    // 9
    0b01110, 0b10001, 0b10001, 0b01111, 0b00001, 0b00010, 0b01100,
];

const FONT_UPPERCASE: &[u8] = &[
    // A
    0b00100, 0b01010, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001,
    // B
    0b11110, 0b10001, 0b10001, 0b11110, 0b10001, 0b10001, 0b11110,
    // C
    0b01110, 0b10001, 0b10000, 0b10000, 0b10000, 0b10001, 0b01110,
    // D
    0b11100, 0b10010, 0b10001, 0b10001, 0b10001, 0b10010, 0b11100,
    // E
    0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b11111,
    // F
    0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b10000,
    // G
    0b01110, 0b10001, 0b10000, 0b10111, 0b10001, 0b10001, 0b01110,
    // H
    0b10001, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001, 0b10001,
    // I
    0b01110, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110,
    // J
    0b00111, 0b00010, 0b00010, 0b00010, 0b00010, 0b10010, 0b01100,
    // K
    0b10001, 0b10010, 0b10100, 0b11000, 0b10100, 0b10010, 0b10001,
    // L
    0b10000, 0b10000, 0b10000, 0b10000, 0b10000, 0b10000, 0b11111,
    // M
    0b10001, 0b11011, 0b10101, 0b10101, 0b10001, 0b10001, 0b10001,
    // N
    0b10001, 0b10001, 0b11001, 0b10101, 0b10011, 0b10001, 0b10001,
    // O
    0b01110, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110,
    // P
    0b11110, 0b10001, 0b10001, 0b11110, 0b10000, 0b10000, 0b10000,
    // Q
    0b01110, 0b10001, 0b10001, 0b10001, 0b10101, 0b10010, 0b01101,
    // R
    0b11110, 0b10001, 0b10001, 0b11110, 0b10100, 0b10010, 0b10001,
    // S
    0b01111, 0b10000, 0b10000, 0b01110, 0b00001, 0b00001, 0b11110,
    // T
    0b11111, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100,
    // U
    0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110,
    // V
    0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01010, 0b00100,
    // W
    0b10001, 0b10001, 0b10001, 0b10101, 0b10101, 0b11011, 0b10001,
    // X
    0b10001, 0b10001, 0b01010, 0b00100, 0b01010, 0b10001, 0b10001,
    // Y
    0b10001, 0b10001, 0b10001, 0b01010, 0b00100, 0b00100, 0b00100,
    // Z
    0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b10000, 0b11111,
];

const FONT_LOWERCASE: &[u8] = &[
    // a
    0b00000, 0b00000, 0b01110, 0b00001, 0b01111, 0b10001, 0b01111,
    // b
    0b10000, 0b10000, 0b11110, 0b10001, 0b10001, 0b10001, 0b11110,
    // c
    0b00000, 0b00000, 0b01110, 0b10001, 0b10000, 0b10001, 0b01110,
    // d
    0b00001, 0b00001, 0b01111, 0b10001, 0b10001, 0b10001, 0b01111,
    // e
    0b00000, 0b00000, 0b01110, 0b10001, 0b11111, 0b10000, 0b01110,
    // f
    0b00110, 0b01001, 0b01000, 0b11100, 0b01000, 0b01000, 0b01000,
    // g
    0b00000, 0b01111, 0b10001, 0b10001, 0b01111, 0b00001, 0b01110,
    // h
    0b10000, 0b10000, 0b11110, 0b10001, 0b10001, 0b10001, 0b10001,
    // i
    0b00100, 0b00000, 0b01100, 0b00100, 0b00100, 0b00100, 0b01110,
    // j
    0b00010, 0b00000, 0b00110, 0b00010, 0b00010, 0b10010, 0b01100,
    // k
    0b10000, 0b10000, 0b10010, 0b10100, 0b11000, 0b10100, 0b10010,
    // l
    0b01100, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110,
    // m
    0b00000, 0b00000, 0b11010, 0b10101, 0b10101, 0b10001, 0b10001,
    // n
    0b00000, 0b00000, 0b11110, 0b10001, 0b10001, 0b10001, 0b10001,
    // o
    0b00000, 0b00000, 0b01110, 0b10001, 0b10001, 0b10001, 0b01110,
    // p
    0b00000, 0b11110, 0b10001, 0b10001, 0b11110, 0b10000, 0b10000,
    // q
    0b00000, 0b01111, 0b10001, 0b10001, 0b01111, 0b00001, 0b00001,
    // r
    0b00000, 0b00000, 0b10110, 0b11001, 0b10000, 0b10000, 0b10000,
    // s
    0b00000, 0b00000, 0b01111, 0b10000, 0b01110, 0b00001, 0b11110,
    // t
    0b01000, 0b01000, 0b11100, 0b01000, 0b01000, 0b01001, 0b00110,
    // u
    0b00000, 0b00000, 0b10001, 0b10001, 0b10001, 0b10001, 0b01111,
    // v
    0b00000, 0b00000, 0b10001, 0b10001, 0b10001, 0b01010, 0b00100,
    // w
    0b00000, 0b00000, 0b10001, 0b10101, 0b10101, 0b11011, 0b10001,
    // x
    0b00000, 0b00000, 0b10001, 0b01010, 0b00100, 0b01010, 0b10001,
    // y
    0b00000, 0b10001, 0b10001, 0b10001, 0b01111, 0b00001, 0b01110,
    // z
    0b00000, 0b00000, 0b11111, 0b00010, 0b00100, 0b01000, 0b11111,
];

