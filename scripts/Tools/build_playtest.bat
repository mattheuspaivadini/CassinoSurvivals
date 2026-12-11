@echo off
REM ==========================================
REM Cassino Survivors - Build Playtest Script (Batch wrapper)
REM ==========================================
REM Este script chama o PowerShell build_playtest.ps1
REM Requer: Godot 4.7.2 Mono export templates instalados
REM ==========================================

set PROJECT_PATH=D:\My_games\CassinoSurvivals
set GODOT_EXE=D:\Godot\Godot_v4.7.2-stable_mono_win64_console.exe
set DOTNET_ROOT=C:\Users\Junin\.dotnet

echo ==========================================
echo Cassino Survivors - Build Playtest
echo ==========================================
echo Projeto: %PROJECT_PATH%
echo Godot: %GODOT_EXE%
echo.

REM Verificar se export templates existem
set TEMPLATE_DIR=%APPDATA%\Godot\export_templates\4.7.2.stable.mono
if not exist "%TEMPLATE_DIR%\windows_release_x86_64.exe" (
    echo [ERRO] Export templates do Windows NAO encontrados em:
    echo %TEMPLATE_DIR%\windows_release_x86_64.exe
    echo.
    echo Para instalar:
    echo   1. Abra o Godot Editor
    echo   2. Editor ^> Manage Export Templates ^> Download and Install
    echo   3. OU baixe manualmente: https://godotengine.org/download/windows
    echo      ^(procure 'Export Templates ^(Mono^)' versao 4.7.2.stable^)
    echo.
    pause
    exit /b 1
)

echo Export templates encontrados: %TEMPLATE_DIR%
echo.

REM Executar script PowerShell
powershell -ExecutionPolicy Bypass -File "%PROJECT_PATH%\scripts\Tools\build_playtest.ps1" -ProjectPath "%PROJECT_PATH%" -GodotExe "%GODOT_EXE%" -DotnetRoot "%DOTNET_ROOT%"

if errorlevel 1 (
    echo.
    echo [ERRO] Build falhou
    pause
    exit /b 1
)

echo.
echo ==========================================
echo Build Playtest Concluido com Sucesso!
echo ==========================================
echo Outputs:
echo   - %PROJECT_PATH%\builds\CassinoSurvivals-playtest-windows.zip
echo   - %PROJECT_PATH%\builds\CassinoSurvivals-playtest-linux.zip
echo.
pause