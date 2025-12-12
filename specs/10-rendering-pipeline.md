# 10. Rendering Pipeline

## 10.1 Rendering Flow

```
window_begin_frame()
      ↓
Clear Previous Frame
      ↓
Return Command Buffer Pointer
      ↓
[C# populates commands]
      ↓
window_end_frame()
      ↓
Process Commands:
  ├─ Sort by type
  ├─ Sort by depth (if needed)
  └─ Batch same type/texture
      ↓
For Each Batch:
  ├─ Bind shader/texture
  ├─ Upload vertex data
  └─ Issue draw call
      ↓
Present Frame
```

## 10.2 Command Processing

```rust
fn process_commands(commands: &[DrawCommand]) -> RenderBatches {
    // Phase 1: Categorize
    let mut batches = RenderBatches::new();
    
    for cmd in commands {
        match cmd.command_type {
            COMMAND_CLEAR => {
                batches.clear = Some(cmd.data.clear);
            }
            COMMAND_RECTANGLE => {
                batches.rectangles.push(cmd.data.rectangle);
            }
            COMMAND_SPRITE => {
                let sprite = cmd.data.sprite;
                batches.sprites
                    .entry(sprite.texture_id)
                    .or_insert_with(Vec::new)
                    .push(sprite);
            }
            COMMAND_TEXT => {
                batches.text.push(cmd.data.text);
            }
            _ => {}
        }
    }
    
    // Phase 2: Sort for efficiency
    // Sprites are already grouped by texture
    // Rectangles can be drawn in any order
    
    batches
}

fn render_batches(batches: RenderBatches, gpu: &mut GPU) {
    // Clear
    if let Some(clear) = batches.clear {
        gpu.clear(clear.color);
    }
    
    // Rectangles (single draw call)
    if !batches.rectangles.is_empty() {
        gpu.bind_shader(ShaderType::SolidColor);
        let vertices = rectangles_to_vertices(&batches.rectangles);
        gpu.draw_vertices(&vertices);
    }
    
    // Sprites (one draw call per texture)
    for (texture_id, sprites) in batches.sprites {
        gpu.bind_texture(texture_id);
        gpu.bind_shader(ShaderType::Textured);
        let vertices = sprites_to_vertices(&sprites);
        gpu.draw_vertices(&vertices);
    }
    
    // Text (separate batching logic)
    if !batches.text.is_empty() {
        render_text(&batches.text, gpu);
    }
}
```

## 10.3 Vertex Generation

```rust
// Convert high-level commands to GPU vertices
fn rectangles_to_vertices(rects: &[RectangleData]) -> Vec<Vertex> {
    let mut vertices = Vec::with_capacity(rects.len() * 6);
    
    for rect in rects {
        // Two triangles per rectangle
        let color = unpack_color(rect.color);
        
        // Triangle 1
        vertices.push(Vertex { pos: [rect.x, rect.y], color });
        vertices.push(Vertex { pos: [rect.x + rect.width, rect.y], color });
        vertices.push(Vertex { pos: [rect.x, rect.y + rect.height], color });
        
        // Triangle 2
        vertices.push(Vertex { pos: [rect.x + rect.width, rect.y], color });
        vertices.push(Vertex { pos: [rect.x + rect.width, rect.y + rect.height], color });
        vertices.push(Vertex { pos: [rect.x, rect.y + rect.height], color });
    }
    
    vertices
}
```

## 10.4 GPU Resource Management

```rust
struct ResourceManager {
    textures: HashMap<u32, GpuTexture>,
    fonts: HashMap<u32, GpuFont>,
    next_texture_id: AtomicU32,
    next_font_id: AtomicU32,
}

impl ResourceManager {
    fn load_texture(&mut self, path: &Path) -> Result<u32, Error> {
        // Load image file
        let image = image::open(path)?;
        
        // Upload to GPU
        let gpu_texture = self.gpu.create_texture(&image);
        
        // Store and return handle
        let id = self.next_texture_id.fetch_add(1, Ordering::Relaxed);
        self.textures.insert(id, gpu_texture);
        Ok(id)
    }
    
    fn unload_texture(&mut self, id: u32) {
        if let Some(texture) = self.textures.remove(&id) {
            self.gpu.destroy_texture(texture);
        }
    }
}
```

