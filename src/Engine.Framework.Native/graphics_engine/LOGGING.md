# Conditional Logging Guide

This document explains how to control logging in the Rust graphics engine to improve performance in release builds.

## Overview

Logging statements are conditionally compiled based on build configuration:
- **Debug builds** (`cargo build`): Verbose logging enabled
- **Release builds** (`cargo build --release`): Verbose logging disabled (better FPS)
- **Feature flag**: Can enable verbose logging in release builds if needed

## Rust Logging

### Default Behavior

- **Debug builds**: All `log::debug!()` and `log::info!()` calls are compiled in
- **Release builds**: Only `log::error!()` and `log::warn!()` calls are compiled in (important messages)
- **Verbose per-frame logs**: Disabled in release builds to avoid FPS impact

### Enabling Verbose Logging in Release Builds

If you need verbose logging in a release build (for debugging), use the `verbose-logging` feature:

```bash
cargo build --release --features verbose-logging
```

This will:
- Enable all debug/info logs even in release mode
- Initialize `env_logger` for log output
- May impact FPS due to logging overhead

### Log Levels

- `log::error!()` - Always compiled (critical errors)
- `log::warn!()` - Always compiled (warnings)
- `log::info!()` - Only in debug builds or with `verbose-logging` feature
- `log::debug!()` - Only in debug builds or with `verbose-logging` feature

## C# Logging

C# debug logs use `#if DEBUG` preprocessor directives:

- **Debug builds** (`dotnet build`): `Console.WriteLine()` debug statements are compiled in
- **Release builds** (`dotnet build -c Release`): Debug statements are removed at compile time

### Example

```csharp
#if DEBUG
Console.WriteLine($"Debug info: {value}");
#endif
```

## Performance Impact

- **Debug builds**: Slower due to logging overhead, but useful for development
- **Release builds**: Optimized, no logging overhead, maximum FPS
- **With verbose-logging feature**: Slower release builds, but can debug production issues

## Best Practices

1. **Development**: Use debug builds for detailed logging
2. **Testing**: Use release builds to verify performance
3. **Production**: Use release builds without verbose-logging feature
4. **Debugging production issues**: Use release builds with `verbose-logging` feature if needed

## Build Commands

```bash
# Debug build (verbose logging enabled)
cargo build
dotnet build

# Release build (verbose logging disabled, best performance)
cargo build --release
dotnet build -c Release

# Release build with verbose logging (for debugging production issues)
cargo build --release --features verbose-logging
dotnet build -c Release
```

