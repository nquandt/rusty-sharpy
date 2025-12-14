@echo off
REM Build script for Graphics Engine (Windows)

echo Building Rust library...
cd src\Engine.Framework.Native\graphics_engine
cargo build --release
if %ERRORLEVEL% NEQ 0 (
    echo Rust build failed!
    exit /b %ERRORLEVEL%
)
cd ..\..\..

echo Building C# application...
dotnet build GraphicsEngine.sln --configuration Release
if %ERRORLEVEL% NEQ 0 (
    echo C# build failed!
    exit /b %ERRORLEVEL%
)

echo Build complete!
echo Run with: dotnet run --project examples\DemoApp\DemoApp.csproj

