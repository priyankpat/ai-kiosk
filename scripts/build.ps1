#!/usr/bin/env pwsh
# Build script for AI Girl kiosk — builds C++ DLL and C# app

param(
    [switch]$Clean,
    [switch]$Test
)

$ErrorActionPreference = "Stop"

Write-Host "AI Girl Build Script" -ForegroundColor Cyan

# Check for Visual Studio
$VSPath = & "C:\Program Files\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property installationPath 2>$null
if (-not $VSPath) {
    Write-Error "Visual Studio 2022 not found. Please install Visual Studio with C++ workload."
    exit 1
}

# Check for CUDA
$CudaPath = "C:\Program Files\NVIDIA GPU Computing Toolkit\CUDA\v12.4"
if (-not (Test-Path $CudaPath)) {
    Write-Error "CUDA Toolkit 12.4 not found at $CudaPath"
    Write-Host "Download: https://developer.nvidia.com/cuda-downloads"
    exit 1
}

# Check for TensorRT
$TRTPath = $Env:TENSORRT_PATH
if (-not $TRTPath) {
    Write-Warning "TENSORRT_PATH not set. Inference will be limited."
    Write-Host "Set environment variable: `$env:TENSORRT_PATH='C:\TensorRT\TensorRT-10.0.1'"
}

# Check for CMake
if (-not (Get-Command cmake -ErrorAction SilentlyContinue)) {
    Write-Error "CMake not found. Please install CMake 3.22+."
    exit 1
}

# Build C++ InferenceEngine DLL
Write-Host "`nBuilding C++ InferenceEngine DLL..." -ForegroundColor Green

$DllSourceDir = "src\InferenceEngine"
$DllBuildDir = "$DllSourceDir\build"

if ($Clean -and (Test-Path $DllBuildDir)) {
    Write-Host "Cleaning build directory..."
    Remove-Item -Recurse -Force $DllBuildDir
}

# Configure with CMake
Write-Host "Configuring CMake..."
cmake -B $DllBuildDir -G "Visual Studio 17 2022" -A x64 `
    -DCMAKE_BUILD_TYPE=Release `
    -DCUDA_TOOLKIT_ROOT_DIR="$CudaPath" `
    -DTENSORRT_PATH="$TRTPath" `
    -S $DllSourceDir

if ($LASTEXITCODE -ne 0) {
    Write-Error "CMake configuration failed"
    exit 1
}

# Build
Write-Host "Building solution..."
cmake --build $DllBuildDir --config Release

if ($LASTEXITCODE -ne 0) {
    Write-Error "CMake build failed"
    exit 1
}

Write-Host "DLL built successfully: $DllBuildDir\bin\InferenceEngine.dll" -ForegroundColor Green

# Run tests if requested
if ($Test) {
    Write-Host "`nRunning C++ tests..." -ForegroundColor Green
    & "$DllBuildDir\bin\InferenceTest.exe"
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Tests failed"
        exit 1
    }
}

# Build C# WinUI app (Phase 2 — TODO)
# dotnet build Kiosk.sln -c Release

Write-Host "`nBuild completed successfully!" -ForegroundColor Green
Write-Host "Next steps:"
Write-Host "  1. Copy DLL to C# app output directory"
Write-Host "  2. Build C# WinUI app: dotnet build Kiosk.sln"
