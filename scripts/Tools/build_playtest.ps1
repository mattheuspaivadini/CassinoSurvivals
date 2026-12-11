<# 
.SYNOPSIS
    Build script para gerar builds de playtest (Windows e Linux .zip) para Cassino Survivors.

.DESCRIPTION
    Este script:
    1. Compila o projeto com 'dotnet build'
    2. Exporta builds Windows e Linux via Godot headless
    3. Empacota em .zip prontos para upload no Itch.io
    4. Valida a build Windows executando --selfcheck

.NOTES
    Requer Godot 4.7.2 Mono export templates instalados em:
    %APPDATA%\Godot\export_templates\4.7.2.stable.mono\

    Para instalar os templates:
    1. Baixe em: https://godotengine.org/download/windows (seção "Export Templates")
    2. Ou via Godot Editor: Editor > Manage Export Templates > Download and Install
    3. Versão EXATA necessária: 4.7.2.stable.mono

    O script usa o executável console da Godot:
    D:\Godot\Godot_v4.7.2-stable_mono_win64_console.exe
#>

param(
    [string]$ProjectPath = "D:\My_games\CassinoSurvivals",
    [string]$GodotExe = "D:\Godot\Godot_v4.7.2-stable_mono_win64_console.exe",
    [string]$DotnetRoot = "C:\Users\Junin\.dotnet",
    [string]$OutputDir = "D:\My_games\CassinoSurvivals\builds",
    [switch]$SkipBuild,
    [switch]$SkipExport,
    [switch]$SkipZip,
    [switch]$OnlySelfCheck
)

$ErrorActionPreference = "Stop"

function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    Write-Host "[$timestamp] [$Level] $Message"
}

function Check-ExportTemplates {
    $templateDir = "$env:APPDATA\Godot\export_templates\4.7.2.stable.mono"
    if (-not (Test-Path $templateDir)) {
        Write-Log "Export templates NÃO encontrados em: $templateDir" "ERROR"
        Write-Log "Para instalar:" "ERROR"
        Write-Log "  1. Abra o Godot Editor" "ERROR"
        Write-Log "  2. Editor > Manage Export Templates > Download and Install" "ERROR"
        Write-Log "  3. OU baixe manualmente de: https://godotengine.org/download/windows" "ERROR"
        Write-Log "     (procure 'Export Templates (Mono)' versão 4.7.2.stable)" "ERROR"
        return $false
    }
    
    $requiredFiles = @(
        "windows_debug_x86_64.exe",
        "windows_release_x86_64.exe",
        "linux_debug.x86_64",
        "linux_release.x86_64"
    )
    
    $missing = @()
    foreach ($file in $requiredFiles) {
        if (-not (Test-Path "$templateDir\$file")) {
            $missing += $file
        }
    }
    
    if ($missing.Count -gt 0) {
        Write-Log "Templates incompletos. Faltando: $($missing -join ', ')" "WARN"
        return $false
    }
    
    Write-Log "Export templates 4.7.2.stable.mono encontrados e completos" "SUCCESS"
    return $true
}

function Run-DotnetBuild {
    Write-Log "Executando dotnet build..."
    $env:DOTNET_ROOT = $DotnetRoot
    $env:PATH = "$DotnetRoot;" + $env:PATH
    
    $result = dotnet build --configuration Release 2>&1
    $exitCode = $LASTEXITCODE
    
    if ($exitCode -ne 0) {
        Write-Log "dotnet build FALHOU (exit code: $exitCode)" "ERROR"
        Write-Host $result
        throw "Build falhou"
    }
    
    Write-Log "dotnet build concluído com sucesso" "SUCCESS"
}

function Export-Platform {
    param([string]$PresetName, [string]$OutputPath, [string]$Platform)
    
    Write-Log "Exportando $Platform ($PresetName)..."
    
    $args = @(
        "--headless",
        "--path", $ProjectPath,
        "--export-release", $PresetName,
        $OutputPath
    )
    
    $result = & $GodotExe $args 2>&1
    $exitCode = $LASTEXITCODE
    
    if ($exitCode -ne 0) {
        Write-Log "Export $Platform FALHOU (exit code: $exitCode)" "ERROR"
        Write-Host $result
        throw "Export $Platform falhou"
    }
    
    Write-Log "Export $Platform concluído: $OutputPath" "SUCCESS"
}

function Create-Zip {
    param([string]$SourceDir, [string]$ZipName, [string]$Platform)
    
    Write-Log "Criando $Platform .zip..."
    
    if (-not (Test-Path $SourceDir)) {
        Write-Log "Diretório fonte não encontrado: $SourceDir" "ERROR"
        throw "Diretório $SourceDir não existe"
    }
    
    $zipPath = "$OutputDir\$ZipName"
    if (Test-Path $zipPath) {
        Remove-Item $zipPath -Force
    }
    
    # Usar Compress-Archive para criar zip
    Compress-Archive -Path "$SourceDir\*" -DestinationPath $zipPath -Force
    
    Write-Log "$Platform .zip criado: $zipPath" "SUCCESS"
    return $zipPath
}

function Validate-WindowsBuild {
    param([string]$ExePath)
    
    Write-Log "Validando build Windows..."
    
    if (-not (Test-Path $ExePath)) {
        Write-Log "Executável não encontrado: $ExePath" "ERROR"
        return $false
    }
    
    # Testar --selfcheck no executável exportado.
    # O binário exportado é GUI-subsystem e rejeita --path; por isso rodamos
    # diretamente com o diretório de trabalho na pasta da build.
    Write-Log "Executando --selfcheck na build exportada..."
    $buildDir = Split-Path -Parent $ExePath
    $exeName = Split-Path -Leaf $ExePath
    $stdoutLog = Join-Path $env:TEMP "cassino_selfcheck_stdout.log"
    $stderrLog = Join-Path $env:TEMP "cassino_selfcheck_stderr.log"
    Remove-Item $stdoutLog, $stderrLog -Force -ErrorAction SilentlyContinue

    Push-Location $buildDir
    try {
        $proc = Start-Process -FilePath ".\$exeName" -ArgumentList "--", "--selfcheck" `
            -WorkingDirectory $buildDir -NoNewWindow -Wait -PassThru `
            -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
        $exitCode = $proc.ExitCode
        $result = @()
        if (Test-Path $stdoutLog) { $result += Get-Content $stdoutLog }
        if (Test-Path $stderrLog) { $result += Get-Content $stderrLog }
    } finally {
        Pop-Location
    }
    
    # Exit code 0 = sucesso; exit code diferente de zero ou falha reportada reprova
    if ($exitCode -ne 0 -or ($result -join "`n") -match "Self-check.*falhou") {
        Write-Log "Self-check FALHOU na build exportada (exit code: $exitCode)" "WARN"
        Write-Host ($result -join "`n")
        return $false
    }

    Write-Log "Self-check passou na build exportada" "SUCCESS"
    return $true
}

# ==========================================
# MAIN
# ==========================================

Write-Log "=== Cassino Survivors - Build Playtest ==="
Write-Log "Projeto: $ProjectPath"
Write-Log "Godot: $GodotExe"
Write-Log "Output: $OutputDir"

# Verificar templates de exportação
if (-not $OnlySelfCheck) {
    if (-not (Check-ExportTemplates)) {
        if (-not $SkipExport) {
            Write-Log "Pulando exportação (use -SkipExport para confirmar ou instale os templates)" "WARN"
        }
    }
}

if (-not $OnlySelfCheck -and -not $SkipBuild) {
    Run-DotnetBuild
}

$windowsExe = "$OutputDir\windows\CassinoSurvivals.exe"
$linuxExe = "$OutputDir\linux\CassinoSurvivals.x86_64"

if (-not $OnlySelfCheck -and -not $SkipExport -and (Check-ExportTemplates)) {
    # Exportar Windows
    Export-Platform -PresetName "Windows Desktop" -OutputPath $windowsExe -Platform "Windows"
    
    # Exportar Linux
    Export-Platform -PresetName "Linux" -OutputPath $linuxExe -Platform "Linux"
}

if (-not $OnlySelfCheck -and -not $SkipZip) {
    # Criar .zip Windows
    $windowsDir = "$OutputDir\windows"
    if (Test-Path $windowsDir) {
        Create-Zip -SourceDir $windowsDir -ZipName "CassinoSurvivals-playtest-windows.zip" -Platform "Windows"
    } else {
        Write-Log "Diretório Windows build não encontrado, pulando zip" "WARN"
    }
    
    # Criar .zip Linux
    $linuxDir = "$OutputDir\linux"
    if (Test-Path $linuxDir) {
        Create-Zip -SourceDir $linuxDir -ZipName "CassinoSurvivals-playtest-linux.zip" -Platform "Linux"
    } else {
        Write-Log "Diretório Linux build não encontrado, pulando zip" "WARN"
    }
}

# Validar build Windows
if (Test-Path $windowsExe) {
    Validate-WindowsBuild -ExePath $windowsExe
}

# Limpar .import CRLF noise se houver
if (Test-Path "$ProjectPath\*.import") {
    Write-Log "Restaurando .import files (limpeza CRLF)..."
    git -C $ProjectPath restore --source=HEAD --worktree -- "*.import" 2>$null
}

Write-Log "=== Build Playtest Concluído ==="
Write-Log "Outputs esperados:"
Write-Log "  - $OutputDir\CassinoSurvivals-playtest-windows.zip"
Write-Log "  - $OutputDir\CassinoSurvivals-playtest-linux.zip"