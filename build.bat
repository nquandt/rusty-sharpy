@echo off
REM Build script for Calculator Demo (Windows)

echo Building Rust library...
cd calculator_engine
cargo build --release
if %ERRORLEVEL% NEQ 0 (
    echo Rust build failed!
    exit /b %ERRORLEVEL%
)
cd ..

echo Building C# application...
dotnet build CalculatorApp.sln --configuration Release
if %ERRORLEVEL% NEQ 0 (
    echo C# build failed!
    exit /b %ERRORLEVEL%
)

echo Build complete!
echo Run with: dotnet run --project CalculatorApp\CalculatorApp.csproj

