#!/bin/bash
# Build script for Calculator Demo

set -e

echo "Building Rust library..."
cd calculator_engine
cargo build --release
cd ..

echo "Building C# application..."
dotnet build CalculatorApp.sln --configuration Release

echo "Build complete!"
echo "Run with: dotnet run --project CalculatorApp/CalculatorApp.csproj"

