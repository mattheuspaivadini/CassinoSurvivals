@echo off
setlocal EnableExtensions

REM ==========================================
REM Cassino Survivals - Build Playtest Script (Batch wrapper)
REM ==========================================
REM Este script chama o PowerShell build_playtest.ps1
REM Requer: Godot 4.7.2 Mono + export templates 4.7.2.stable.mono + .NET SDK
REM Variaveis de ambiente opcionais:
REM   GODOT_EXE   - Caminho para o executavel console da Godot 4.7.2 Mono
REM   DOTNET_ROOT - Diretorio de instalacao do .NET SDK (se fora do PATH)
REM ==========================================

for %%I in ("%~dp0..\..") do set "PROJECT_PATH=%%~fI"
set "PS_SCRIPT=%PROJECT_PATH%\scripts\Tools\build_playtest.ps1"

if not exist "%PS_SCRIPT%" (
    echo [ERRO] Script PowerShell nao encontrado: "%PS_SCRIPT%"
    if not defined CI if not defined NO_PAUSE pause
    exit /b 1
)

REM Resolver executavel PowerShell (pwsh ou powershell)
set "PS_EXE="
where pwsh >nul 2>&1
if not errorlevel 1 (
    set "PS_EXE=pwsh"
) else (
    where powershell >nul 2>&1
    if not errorlevel 1 (
        set "PS_EXE=powershell"
    )
)

if not defined PS_EXE (
    echo [ERRO] PowerShell ^(powershell ou pwsh^) nao encontrado no PATH.
    if not defined CI if not defined NO_PAUSE pause
    exit /b 1
)

REM Resolver GODOT_EXE via variavel de ambiente ou PATH (sem caminhos hardcoded)
if not defined GODOT_EXE (
    for %%G in (Godot_v4.7.2-stable_mono_win64_console.exe Godot_v4.7.2-stable_mono_win64.exe godot-mono.exe godot4.exe godot.exe) do (
        if not defined GODOT_EXE (
            for /f "delims=" %%P in ('where %%G 2^>nul') do (
                if not defined GODOT_EXE set "GODOT_EXE=%%P"
            )
        )
    )
)

echo ==========================================
echo Cassino Survivals - Build Playtest
echo ==========================================
echo Projeto: %PROJECT_PATH%
if defined GODOT_EXE (
    echo Godot: %GODOT_EXE%
) else (
    echo Godot: ^(nao encontrado no PATH/GODOT_EXE; sera validado pelo build_playtest.ps1^)
)
if defined DOTNET_ROOT (
    echo DOTNET_ROOT: %DOTNET_ROOT%
)
echo.

REM Verificar se o usuario ja informou -ProjectPath nos argumentos
set "HAS_PROJECT_ARG=0"
for %%A in (%*) do (
    if /i "%%~A"=="-ProjectPath" set "HAS_PROJECT_ARG=1"
)

REM Executar script PowerShell propagando ambiente (GODOT_EXE, DOTNET_ROOT) e argumentos extras
if "%HAS_PROJECT_ARG%"=="0" (
    "%PS_EXE%" -NoProfile -ExecutionPolicy Bypass -File "%PS_SCRIPT%" -ProjectPath "%PROJECT_PATH%" %*
) else (
    "%PS_EXE%" -NoProfile -ExecutionPolicy Bypass -File "%PS_SCRIPT%" %*
)

set "BUILD_EXIT=%ERRORLEVEL%"

if not "%BUILD_EXIT%"=="0" (
    echo.
    echo [ERRO] Build falhou ^(exit code: %BUILD_EXIT%^)
    if not defined CI if not defined NO_PAUSE pause
    exit /b %BUILD_EXIT%
)

echo.
echo ==========================================
echo Build Playtest Concluido com Sucesso!
echo ==========================================
echo Outputs:
echo   - %PROJECT_PATH%\builds\CassinoSurvivals-Windows.zip
echo   - %PROJECT_PATH%\builds\CassinoSurvivals-Linux.zip
echo.
if not defined CI if not defined NO_PAUSE pause
exit /b 0
