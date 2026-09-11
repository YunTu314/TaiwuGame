@echo off
setlocal

set "TAIWU_ROOT=%~dp0"
set "TAIWU_PROJECT=%TAIWU_ROOT%game"
set "TAIWU_GODOT=%TAIWU_ROOT%.tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
set "TAIWU_DOTNET=%TAIWU_ROOT%.tools\dotnet"

if exist "%TAIWU_DOTNET%\dotnet.exe" set "DOTNET_ROOT=%TAIWU_DOTNET%"

if exist "%TAIWU_GODOT%" (
    start "TaiwuGame" "%TAIWU_GODOT%" --path "%TAIWU_PROJECT%"
    exit /b 0
)

where godot >nul 2>nul
if not errorlevel 1 (
    start "TaiwuGame" godot --path "%TAIWU_PROJECT%"
    exit /b 0
)

where godot4 >nul 2>nul
if not errorlevel 1 (
    start "TaiwuGame" godot4 --path "%TAIWU_PROJECT%"
    exit /b 0
)

echo.
echo [Launch failed] Godot 4.7.2 .NET was not found.
echo Keep the workspace .tools folder or install Godot .NET and try again.
echo.
pause
exit /b 1
