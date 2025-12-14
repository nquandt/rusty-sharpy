#!/bin/bash
# Build script for Graphics Engine

set -e

echo "Building Rust library..."
cd src/Engine.Framework.Native/graphics_engine
cargo build --release
cd ../../..

echo "Building C# application..."
dotnet build GraphicsEngine.sln --configuration Release

echo "Build complete!"
echo "Run with: dotnet run --project examples/DemoApp/DemoApp.csproj"

