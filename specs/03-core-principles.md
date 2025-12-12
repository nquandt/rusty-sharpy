# 3. Core Principles

## 3.1 Separation of Concerns

**Rust Owns:**
- Graphics API interfacing
- Window lifecycle
- GPU resource management
- Command buffer execution
- Platform abstraction

**C# Owns:**
- Application lifecycle
- Game loop structure
- High-level rendering API
- Scene management
- Developer-facing abstractions

## 3.2 Performance Guidelines

1. **Minimize FFI Crossings**: Batch operations via command buffers
2. **Zero-Copy Design**: Share memory buffers between C# and Rust
3. **Blittable Types**: Use repr(C) structs that map directly to C# structs
4. **Command Buffering**: Submit all draw calls in a single batch per frame

## 3.3 Developer Experience Priorities

1. **Progressive Disclosure**: Simple games use simple APIs, complex games can go deeper
2. **Idiomatic C#**: APIs feel natural to C# developers
3. **Flexibility**: Allow overriding any part of the game loop
4. **Safety**: Hide unsafe code behind safe abstractions
5. **Debuggability**: Clear error messages, no mysterious FFI crashes

