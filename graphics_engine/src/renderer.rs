//! Rendering backend using wgpu.
//! Handles GPU initialization, command processing, and rendering.

use std::sync::Arc;
use wgpu::*;
use wgpu::util::DeviceExt;
use winit::window::Window;
use bytemuck::{Pod, Zeroable};

use crate::{DrawCommand, RectangleData, COMMAND_CLEAR, COMMAND_RECTANGLE, COMMAND_TEXT};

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
}

// Safety: RenderState is Send because command_buffer_ptr points to Vec data
// and Vec<DrawCommand> is Send (DrawCommand is Copy and contains no non-Send types)
unsafe impl Send for RenderState {}

impl RenderState {
    pub fn new(window: &Window) -> Result<Self, String> {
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
        
        let config = SurfaceConfiguration {
            usage: TextureUsages::RENDER_ATTACHMENT,
            format: surface_format,
            width: size.width,
            height: size.height,
            present_mode: PresentMode::AutoVsync,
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
        log::info!("Render called with command_count: {}", command_count);
        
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
        let mut text_commands = Vec::new();
        
        for (i, cmd) in commands.iter().enumerate() {
            log::info!("Command {}: type={} (expected CLEAR=0, RECT=1, TEXT=2)", i, cmd.command_type);
            match cmd.command_type {
                COMMAND_CLEAR => {
                    log::info!("Clear command: raw color=0x{:08X}", cmd.data.clear_color);
                    clear_color = unpack_color(cmd.data.clear_color);
                    log::info!("Clear command: unpacked color={:?}", clear_color);
                }
                COMMAND_RECTANGLE => {
                    rectangles.push(RectangleData {
                        x: cmd.data.rect_x,
                        y: cmd.data.rect_y,
                        width: cmd.data.rect_width,
                        height: cmd.data.rect_height,
                        color: cmd.data.rect_color,
                    });
                    log::debug!("Rectangle command: x={}, y={}, w={}, h={}, color={}", 
                        cmd.data.rect_x, cmd.data.rect_y, cmd.data.rect_width, cmd.data.rect_height, cmd.data.rect_color);
                }
                COMMAND_TEXT => {
                    // Store text command for processing
                    text_commands.push((cmd.data.text_x, cmd.data.text_y, cmd.data.text_size, cmd.data.text_color, cmd.data.text_ptr, cmd.data.text_len));
                    log::debug!("Text command: x={}, y={}, size={}, color={}, len={}", 
                        cmd.data.text_x, cmd.data.text_y, cmd.data.text_size, cmd.data.text_color, cmd.data.text_len);
                }
                _ => {
                    log::warn!("Unknown command type: {}", cmd.command_type);
                }
            }
        }
        
        log::info!("Processed {} commands: {} rectangles, {} text commands, clear_color={:?}", 
            command_count, rectangles.len(), text_commands.len(), clear_color);
        
        // Now create encoder and render pass with the correct clear color
        let mut encoder = self
            .device
            .create_command_encoder(&CommandEncoderDescriptor {
                label: Some("Render Encoder"),
            });
        
        {
            let mut render_pass = encoder.begin_render_pass(&RenderPassDescriptor {
                label: Some("Render Pass"),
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
            
            // Render rectangles if any
            if !rectangles.is_empty() {
                log::info!("Rendering {} rectangles", rectangles.len());
                render_pass.set_pipeline(&self.render_pipeline);
                
                // Set viewport to match window size (important for proper rendering)
                render_pass.set_viewport(0.0, 0.0, self.size.width as f32, self.size.height as f32, 0.0, 1.0);
                
                // Convert rectangles to vertices
                let vertices = rectangles_to_vertices(&rectangles, self.size.width as f32, self.size.height as f32);
                log::info!("Generated {} vertices for rectangles", vertices.len());
                
                // Log first few vertices for debugging
                if !vertices.is_empty() {
                    log::info!("First vertex: position={:?}, color={:?}", vertices[0].position, vertices[0].color);
                    if vertices.len() >= 3 {
                        log::info!("First 3 vertices: {:?}, {:?}, {:?}", 
                            vertices[0].position, vertices[1].position, vertices[2].position);
                    }
                }
                
                // Create vertex buffer
                let vertex_buffer = self.device.create_buffer_init(&util::BufferInitDescriptor {
                    label: Some("Rectangle Vertex Buffer"),
                    contents: bytemuck::cast_slice(&vertices),
                    usage: BufferUsages::VERTEX,
                });
                
                render_pass.set_vertex_buffer(0, vertex_buffer.slice(..));
                render_pass.draw(0..vertices.len() as u32, 0..1);
                log::info!("Issued draw call for {} vertices", vertices.len());
            }
            
            // Render text (converted to rectangles)
            if !text_commands.is_empty() {
                let mut text_rectangles = Vec::new();
                for (x, y, size, color, text_ptr, text_len) in &text_commands {
                    if text_ptr.is_null() || *text_len == 0 {
                        continue;
                    }
                    
                    // Read UTF-8 string from pointer
                    let text_bytes = unsafe {
                        std::slice::from_raw_parts(*text_ptr, *text_len)
                    };
                    
                    let Ok(text) = std::str::from_utf8(text_bytes) else {
                        log::warn!("Invalid UTF-8 in text command");
                        continue;
                    };
                    
                    // Convert text to rectangles using simple bitmap font
                    let char_width = *size * 0.6; // Character width is 60% of height
                    let mut current_x = *x;
                    
                    for ch in text.chars() {
                        if ch == '\n' {
                            // Newline: move to next line
                            current_x = *x;
                            // Note: We don't track Y position for newlines in this simple implementation
                            continue;
                        }
                        
                        // For now, render each character as a simple rectangle
                        // In a real implementation, you'd use a font atlas
                        text_rectangles.push(RectangleData {
                            x: current_x,
                            y: *y,
                            width: char_width,
                            height: *size,
                            color: *color,
                        });
                        
                        current_x += char_width;
                    }
                }
                
                if !text_rectangles.is_empty() {
                    log::info!("Rendering {} text rectangles", text_rectangles.len());
                    render_pass.set_pipeline(&self.render_pipeline);
                    render_pass.set_viewport(0.0, 0.0, self.size.width as f32, self.size.height as f32, 0.0, 1.0);
                    
                    let text_vertices = rectangles_to_vertices(&text_rectangles, self.size.width as f32, self.size.height as f32);
                    let text_vertex_buffer = self.device.create_buffer_init(&util::BufferInitDescriptor {
                        label: Some("Text Vertex Buffer"),
                        contents: bytemuck::cast_slice(&text_vertices),
                        usage: BufferUsages::VERTEX,
                    });
                    
                    render_pass.set_vertex_buffer(0, text_vertex_buffer.slice(..));
                    render_pass.draw(0..text_vertices.len() as u32, 0..1);
                }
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
                blend: Some(BlendState::REPLACE),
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
        
        log::debug!("Rectangle: screen=({}, {}) size=({}, {}) -> NDC=({}, {}) to ({}, {})", 
            rect.x, rect.y, rect.width, rect.height, x0, y0, x1, y1);
        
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

