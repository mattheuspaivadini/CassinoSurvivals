<#
.SYNOPSIS
    Build script para gerar builds jogáveis (Windows e Linux .zip) de Cassino Survivals.

.DESCRIPTION
    Este script:
    1. Verifica os export templates do Godot 4.7.2 Mono (quando a exportação estiver habilitada)
    2. Reimporta os recursos do projeto ('godot --headless --import') para garantir .godot/imported atualizado
    3. Compila o projeto C# em Release ('dotnet build')
    4. Cria os diretórios de saída e exporta builds Windows e Linux via Godot headless
    5. Verifica integridade self-contained (.NET runtime na pasta data_CassinoSurvivals_*)
    6. Valida a build exportada da plataforma atual executando --selfcheck ANTES de empacotar
    7. Empacota em .zip com pasta raiz, LEIA-ME.txt e permissão POSIX +x preservada no binário Linux

.NOTES
    Requer Godot 4.7.2 Mono e export templates instalados em:
    - Windows: %APPDATA%\Godot\export_templates\4.7.2.stable.mono\
    - Linux:   ~/.local/share/godot/export_templates/4.7.2.stable.mono/
    (ou sobrescrito via variável de ambiente GODOT_EXPORT_TEMPLATES_DIR)

    Resolução de ferramentas:
    - Godot: parâmetro -GodotExe, variável de ambiente GODOT_EXE / GODOT_BIN / GODOT, ou PATH
    - .NET:  parâmetro -DotnetRoot, variável de ambiente DOTNET_ROOT, ou PATH
#>

param(
    [string]$ProjectPath = "",
    [string]$GodotExe = "",
    [string]$DotnetRoot = "",
    [string]$OutputDir = "",
    [switch]$SkipImport,
    [switch]$SkipBuild,
    [switch]$SkipExport,
    [switch]$SkipZip,
    [switch]$OnlySelfCheck,
    [switch]$OnlyWindows,
    [switch]$OnlyLinux
)

$ErrorActionPreference = "Stop"

$IsRunningOnWindows = ($env:OS -eq "Windows_NT") -or ($PSVersionTable.PSEdition -eq "Desktop") -or ($IsWindows -eq $true)
$PathSeparator = [System.IO.Path]::PathSeparator

function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    Write-Host "[$timestamp] [$Level] $Message"
}

function Resolve-ProjectPath {
    param([string]$RequestedPath)

    if ([string]::IsNullOrWhiteSpace($RequestedPath)) {
        $candidate = Join-Path (Join-Path $PSScriptRoot "..") ".."
    } else {
        $candidate = $RequestedPath
    }

    if (-not (Test-Path $candidate)) {
        throw "Diretório do projeto não encontrado: $candidate"
    }

    $resolved = (Resolve-Path $candidate).Path
    $projectGodot = Join-Path $resolved "project.godot"
    if (-not (Test-Path $projectGodot)) {
        throw "Arquivo project.godot não encontrado em: $resolved"
    }

    return $resolved
}

function Resolve-DotnetExe {
    param([string]$RequestedRoot)

    $effectiveRoot = $RequestedRoot
    if ([string]::IsNullOrWhiteSpace($effectiveRoot) -and -not [string]::IsNullOrWhiteSpace($env:DOTNET_ROOT)) {
        $effectiveRoot = $env:DOTNET_ROOT
    }

    $exeName = if ($IsRunningOnWindows) { "dotnet.exe" } else { "dotnet" }

    if (-not [string]::IsNullOrWhiteSpace($effectiveRoot)) {
        if (-not (Test-Path $effectiveRoot)) {
            throw "DOTNET_ROOT informado não existe: $effectiveRoot"
        }

        $dotnetCandidate = Join-Path $effectiveRoot $exeName
        if (-not (Test-Path $dotnetCandidate)) {
            throw "Executável '$exeName' não encontrado em DOTNET_ROOT: $effectiveRoot"
        }

        $env:DOTNET_ROOT = $effectiveRoot
        $env:PATH = "$effectiveRoot$PathSeparator$($env:PATH)"
        return $dotnetCandidate
    }

    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($null -ne $cmd) {
        return $cmd.Source
    }

    throw "Executável 'dotnet' não encontrado. Instale o .NET SDK, adicione-o ao PATH, defina DOTNET_ROOT ou passe -DotnetRoot."
}

function Resolve-GodotExe {
    param([string]$RequestedExe)

    if (-not [string]::IsNullOrWhiteSpace($RequestedExe)) {
        if (Test-Path $RequestedExe) {
            return (Resolve-Path $RequestedExe).Path
        }
        $explicitCmd = Get-Command $RequestedExe -ErrorAction SilentlyContinue
        if ($null -ne $explicitCmd) {
            return $explicitCmd.Source
        }
        throw "Executável Godot informado em -GodotExe não encontrado: $RequestedExe"
    }

    foreach ($envVarName in @("GODOT_EXE", "GODOT_BIN", "GODOT")) {
        $envVal = [System.Environment]::GetEnvironmentVariable($envVarName)
        if (-not [string]::IsNullOrWhiteSpace($envVal)) {
            if (Test-Path $envVal) {
                return (Resolve-Path $envVal).Path
            }
            $envCmd = Get-Command $envVal -ErrorAction SilentlyContinue
            if ($null -ne $envCmd) {
                return $envCmd.Source
            }
            throw "Executável Godot definido na variável $envVarName não encontrado: $envVal"
        }
    }

    $pathNames = if ($IsRunningOnWindows) {
        @(
            "Godot_v4.7.2-stable_mono_win64_console.exe",
            "Godot_v4.7.2-stable_mono_win64.exe",
            "godot-mono.exe",
            "godot4.exe",
            "godot.exe"
        )
    } else {
        @(
            "Godot_v4.7.2-stable_mono_linux.x86_64",
            "godot-mono",
            "godot4",
            "godot"
        )
    }

    foreach ($name in $pathNames) {
        $cmd = Get-Command $name -ErrorAction SilentlyContinue
        if ($null -ne $cmd) {
            return $cmd.Source
        }
    }

    throw "Executável Godot 4.7.2 Mono não encontrado. Passe -GodotExe, defina a variável de ambiente GODOT_EXE ou adicione o Godot ao PATH."
}

function Get-ExportTemplatesDir {
    if (-not [string]::IsNullOrWhiteSpace($env:GODOT_EXPORT_TEMPLATES_DIR)) {
        return $env:GODOT_EXPORT_TEMPLATES_DIR
    }

    if ($IsRunningOnWindows) {
        return Join-Path (Join-Path (Join-Path $env:APPDATA "Godot") "export_templates") "4.7.2.stable.mono"
    }

    $xdgData = if (-not [string]::IsNullOrWhiteSpace($env:XDG_DATA_HOME)) {
        $env:XDG_DATA_HOME
    } else {
        Join-Path (Join-Path $HOME ".local") "share"
    }
    return Join-Path (Join-Path (Join-Path $xdgData "godot") "export_templates") "4.7.2.stable.mono"
}

function Check-ExportTemplates {
    param([bool]$NeedWindows, [bool]$NeedLinux)

    $templateDir = Get-ExportTemplatesDir
    if (-not (Test-Path $templateDir)) {
        Write-Log "Export templates NÃO encontrados em: $templateDir" "ERROR"
        Write-Log "Para instalar:" "ERROR"
        Write-Log "  1. Abra o Godot Editor" "ERROR"
        Write-Log "  2. Editor > Manage Export Templates > Download and Install" "ERROR"
        Write-Log "  3. OU baixe manualmente de: https://godotengine.org/download/ (versão 4.7.2.stable.mono)" "ERROR"
        return $false
    }

    $requiredFiles = @()
    if ($NeedWindows) {
        $requiredFiles += @("windows_debug_x86_64.exe", "windows_release_x86_64.exe")
    }
    if ($NeedLinux) {
        $requiredFiles += @("linux_debug.x86_64", "linux_release.x86_64")
    }

    $missing = @()
    foreach ($file in $requiredFiles) {
        if (-not (Test-Path (Join-Path $templateDir $file))) {
            $missing += $file
        }
    }

    if ($missing.Count -gt 0) {
        Write-Log "Templates incompletos em $templateDir. Faltando: $($missing -join ', ')" "ERROR"
        return $false
    }

    Write-Log "Export templates 4.7.2.stable.mono encontrados em: $templateDir" "SUCCESS"
    return $true
}

function Run-GodotImport {
    param([string]$ResolvedGodotExe, [string]$ResolvedProjectPath)

    Write-Log "Sincronizando recursos importados (godot --headless --import)..."
    $prevErrorAction = $ErrorActionPreference
    try {
        $ErrorActionPreference = "Continue"
        $result = & $ResolvedGodotExe --headless --path $ResolvedProjectPath --import 2>&1
        $exitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $prevErrorAction
    }

    if ($exitCode -ne 0) {
        Write-Log "godot --import FALHOU (exit code: $exitCode)" "ERROR"
        Write-Host ($result -join "`n")
        throw "godot --import falhou com exit code $exitCode"
    }

    Write-Log "Importação de recursos concluída" "SUCCESS"
}

function Run-DotnetBuild {
    param([string]$DotnetExe, [string]$ResolvedProjectPath)

    $csprojPath = Join-Path $ResolvedProjectPath "CassinoSurvivals.csproj"
    if (-not (Test-Path $csprojPath)) {
        Write-Log "Arquivo .csproj não encontrado: $csprojPath" "ERROR"
        throw "Arquivo CassinoSurvivals.csproj não encontrado"
    }

    Write-Log "Executando dotnet build ($csprojPath)..."

    Push-Location $ResolvedProjectPath
    $prevErrorAction = $ErrorActionPreference
    try {
        $ErrorActionPreference = "Continue"
        $result = & $DotnetExe build $csprojPath --configuration Release 2>&1
        $exitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $prevErrorAction
        Pop-Location
    }

    if ($exitCode -ne 0) {
        Write-Log "dotnet build FALHOU (exit code: $exitCode)" "ERROR"
        Write-Host ($result -join "`n")
        throw "dotnet build falhou com exit code $exitCode"
    }

    Write-Log "dotnet build concluído com sucesso" "SUCCESS"
}

function Ensure-CleanDirectory {
    param([string]$DirPath)

    if (Test-Path $DirPath) {
        Remove-Item -Path $DirPath -Recurse -Force
    }
    New-Item -ItemType Directory -Path $DirPath -Force | Out-Null
}

function Ensure-Directory {
    param([string]$DirPath)

    if (-not (Test-Path $DirPath)) {
        New-Item -ItemType Directory -Path $DirPath -Force | Out-Null
    }
}

function Export-Platform {
    param(
        [string]$ResolvedGodotExe,
        [string]$ResolvedProjectPath,
        [string]$PresetName,
        [string]$OutputPath,
        [string]$Platform
    )

    Write-Log "Exportando $Platform ($PresetName)..."

    $outputParent = Split-Path -Parent $OutputPath
    Ensure-CleanDirectory -DirPath $outputParent

    $exportArgs = @(
        "--headless",
        "--path", $ResolvedProjectPath,
        "--export-release", $PresetName,
        $OutputPath
    )

    $prevErrorAction = $ErrorActionPreference
    try {
        $ErrorActionPreference = "Continue"
        $result = & $ResolvedGodotExe $exportArgs 2>&1
        $exitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $prevErrorAction
    }

    if ($exitCode -ne 0) {
        Write-Log "Export $Platform FALHOU (exit code: $exitCode)" "ERROR"
        Write-Host ($result -join "`n")
        throw "Export $Platform falhou com exit code $exitCode"
    }

    if (-not (Test-Path $OutputPath)) {
        Write-Log "Export $Platform terminou com exit code 0, mas o executável não foi gerado: $OutputPath" "ERROR"
        Write-Host ($result -join "`n")
        throw "Executável de $Platform não foi gerado em $OutputPath"
    }

    Write-Log "Export $Platform concluído: $OutputPath" "SUCCESS"
}

function Verify-SelfContainedOutput {
    param(
        [string]$BuildDir,
        [string]$ExpectedBinaryName,
        [string]$Platform
    )

    $binaryPath = Join-Path $BuildDir $ExpectedBinaryName
    if (-not (Test-Path $binaryPath)) {
        throw "[$Platform] Executável não encontrado: $binaryPath"
    }

    $dataDir = Get-ChildItem -Path $BuildDir -Directory -Filter "data_*" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $dataDir) {
        throw "[$Platform] Pasta 'data_*' com assemblies .NET não foi gerada em $BuildDir."
    }

    $gameDll = Join-Path $dataDir.FullName "CassinoSurvivals.dll"
    if (-not (Test-Path $gameDll)) {
        throw "[$Platform] CassinoSurvivals.dll não encontrado em $($dataDir.FullName)."
    }

    $runtimeMarker = if ($Platform -eq "Windows") { "coreclr.dll" } else { "libcoreclr.so" }
    $runtimeFile = Get-ChildItem -Path $dataDir.FullName -Filter $runtimeMarker -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $runtimeFile) {
        Write-Log "[$Platform] AVISO: '$runtimeMarker' não encontrado em $($dataDir.FullName) — a máquina destino pode precisar do .NET 10 Runtime instalado." "WARN"
    } else {
        Write-Log "[$Platform] Runtime .NET self-contained verificado ($($dataDir.Name))" "SUCCESS"
    }
}

function Validate-WindowsBuild {
    param([string]$ExePath)

    Write-Log "Validando build Windows..."

    if (-not (Test-Path $ExePath)) {
        Write-Log "Executável não encontrado: $ExePath" "ERROR"
        return $false
    }

    if (-not $IsRunningOnWindows) {
        Write-Log "Não é possível executar binário Windows (.exe) fora do Windows para --selfcheck." "WARN"
        return $true
    }

    Write-Log "Executando --selfcheck na build Windows exportada..."
    $resolvedExe = (Resolve-Path $ExePath).Path
    $buildDir = Split-Path -Parent $resolvedExe
    $tempRoot = if (-not [string]::IsNullOrWhiteSpace($env:TEMP)) { $env:TEMP } else { [System.IO.Path]::GetTempPath() }
    $stdoutLog = Join-Path $tempRoot "cassino_selfcheck_stdout.log"
    $stderrLog = Join-Path $tempRoot "cassino_selfcheck_stderr.log"
    Remove-Item $stdoutLog, $stderrLog -Force -ErrorAction SilentlyContinue

    Push-Location $buildDir
    try {
        $proc = Start-Process -FilePath $resolvedExe -ArgumentList "--headless", "--", "--selfcheck" `
            -WorkingDirectory $buildDir -NoNewWindow -Wait -PassThru `
            -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
        $exitCode = if ($null -ne $proc) { $proc.ExitCode } else { $null }
        $result = @()
        if (Test-Path $stdoutLog) { $result += Get-Content $stdoutLog }
        if (Test-Path $stderrLog) { $result += Get-Content $stderrLog }
    } catch {
        Write-Log "Erro ao iniciar executável para --selfcheck: $($_.Exception.Message)" "ERROR"
        return $false
    } finally {
        Remove-Item $stdoutLog, $stderrLog -Force -ErrorAction SilentlyContinue
        Pop-Location
    }

    $outputText = ($result -join "`n")

    if ($null -eq $exitCode -or $exitCode -ne 0 -or $outputText -match "Self-check.*falhou") {
        Write-Log "Self-check FALHOU na build Windows exportada (exit code: $exitCode)" "ERROR"
        if (-not [string]::IsNullOrWhiteSpace($outputText)) {
            Write-Host $outputText
        }
        return $false
    }

    Write-Log "Self-check passou na build Windows exportada" "SUCCESS"
    return $true
}

function Validate-LinuxBuild {
    param([string]$ExePath)

    Write-Log "Validando build Linux..."

    if (-not (Test-Path $ExePath)) {
        Write-Log "Executável Linux não encontrado: $ExePath" "ERROR"
        return $false
    }

    if ($IsRunningOnWindows) {
        Write-Log "Não é possível executar binário Linux (.x86_64) no Windows para --selfcheck." "WARN"
        return $true
    }

    $buildDir = Split-Path -Parent $ExePath
    Push-Location $buildDir
    $prevErrorAction = $ErrorActionPreference
    try {
        $ErrorActionPreference = "Continue"
        chmod +x $ExePath 2>$null
        $result = & $ExePath --headless -- --selfcheck 2>&1
        $exitCode = $LASTEXITCODE
    } catch {
        Write-Log "Erro ao executar build Linux para --selfcheck: $($_.Exception.Message)" "ERROR"
        return $false
    } finally {
        $ErrorActionPreference = $prevErrorAction
        Pop-Location
    }

    $outputText = ($result -join "`n")
    if ($exitCode -ne 0 -or $outputText -match "Self-check.*falhou") {
        Write-Log "Self-check FALHOU na build Linux exportada (exit code: $exitCode)" "ERROR"
        if (-not [string]::IsNullOrWhiteSpace($outputText)) {
            Write-Host $outputText
        }
        return $false
    }

    Write-Log "Self-check passou na build Linux exportada" "SUCCESS"
    return $true
}

function Get-DistributionReadme {
    param([string]$Platform)

    if ($Platform -eq "Windows") {
        return @"
============================================================
  CASSINO SURVIVALS — BUILD JOGAVEL (WINDOWS x64)
============================================================

COMO JOGAR:
1. EXTRAIA TODO O CONTEUDO deste arquivo .zip para uma pasta
   (nao abra o .exe diretamente de dentro do .zip).
2. Mantenha a pasta "data_CassinoSurvivals_windows_x86_64"
   junto ao executavel "CassinoSurvivals.exe".
3. Execute "CassinoSurvivals.exe".

AVISO DO WINDOWS (SMARTSCREEN):
Por ser um executavel independente sem certificado comercial,
o Windows pode exibir "O Windows protegeu o computador".
Clique em "Mais informacoes" -> "Executar assim mesmo".

CONTROLES BASICOS:
- WASD / Setas : Mover
- Espaco       : Dash (rolamento)
- Mouse / Esq. : Mirar e atirar (modo manual)
- T            : Alternar Mira Automatica / Manual
- 1 / 2 / Scroll : Trocar arma
- R            : Recarregar manualmente
- E            : Interagir na Sala de Descanso
- Tab          : Resumo da build
- Esc          : Pausar / Configuracoes (Tela Cheia, Volume)
"@
    }

    return @"
============================================================
  CASSINO SURVIVALS — BUILD JOGAVEL (LINUX x86_64)
============================================================

COMO JOGAR:
1. Extraia todo o conteudo deste arquivo .zip para uma pasta,
   mantendo "data_CassinoSurvivals_linuxbsd_x86_64" junto ao
   executavel "CassinoSurvivals.x86_64".
2. Execute "./CassinoSurvivals.x86_64" no terminal ou por
   duplo clique.
   (Se o sistema remover a permissao de execucao ao extrair,
    rode: chmod +x CassinoSurvivals.x86_64)

CONTROLES BASICOS:
- WASD / Setas : Mover
- Espaco       : Dash (rolamento)
- Mouse / Esq. : Mirar e atirar (modo manual)
- T            : Alternar Mira Automatica / Manual
- 1 / 2 / Scroll : Trocar arma
- R            : Recarregar manualmente
- E            : Interagir na Sala de Descanso
- Tab          : Resumo da build
- Esc          : Pausar / Configuracoes (Tela Cheia, Volume)
"@
}

function Create-Zip {
    param(
        [string]$SourceDir,
        [string]$ExpectedBinaryName,
        [string]$DestinationDir,
        [string]$ZipName,
        [string]$RootFolderName,
        [string]$Platform
    )

    Write-Log "Criando $Platform .zip ($ZipName)..."

    if (-not (Test-Path $SourceDir)) {
        throw "Diretório fonte não encontrado: $SourceDir"
    }

    $expectedBinary = Join-Path $SourceDir $ExpectedBinaryName
    if (-not (Test-Path $expectedBinary)) {
        throw "Executável $ExpectedBinaryName não encontrado em $SourceDir"
    }

    Ensure-Directory -DirPath $DestinationDir

    $zipPath = Join-Path $DestinationDir $ZipName
    if (Test-Path $zipPath) {
        Remove-Item $zipPath -Force
    }

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    $resolvedSource = (Resolve-Path $SourceDir).Path.TrimEnd('\', '/')
    $archive = [System.IO.Compression.ZipFile]::Open($zipPath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        # Adiciona LEIA-ME.txt na raiz da pasta distribuível
        $readmeEntry = $archive.CreateEntry("$RootFolderName/LEIA-ME.txt", [System.IO.Compression.CompressionLevel]::Optimal)
        $readmeBytes = [System.Text.Encoding]::UTF8.GetBytes((Get-DistributionReadme -Platform $Platform))
        $readmeStream = $readmeEntry.Open()
        try {
            $readmeStream.Write($readmeBytes, 0, $readmeBytes.Length)
        } finally {
            $readmeStream.Dispose()
        }

        $files = Get-ChildItem -Path $resolvedSource -File -Recurse -Force
        foreach ($file in $files) {
            # Exclui console wrapper auxiliar e símbolos de debug do pacote distribuível
            if ($file.Name -like "*.console.exe" -or $file.Extension -eq ".pdb") {
                continue
            }

            $relPath = $file.FullName.Substring($resolvedSource.Length + 1).Replace('\', '/')
            $entryName = "$RootFolderName/$relPath"
            $entry = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive,
                $file.FullName,
                $entryName,
                [System.IO.Compression.CompressionLevel]::Optimal
            )

            # Preserva permissão POSIX executável (0755) no binário Linux mesmo quando empacotado no Windows
            if ($Platform -eq "Linux") {
                $isExec = ($relPath -eq $ExpectedBinaryName) -or ($file.Extension -eq ".so")
                $unixMode = if ($isExec) { 0x81ED } else { 0x81A4 } # 0100755 vs 0100644
                $entry.ExternalAttributes = ($unixMode -shl 16)
            }
        }
    } finally {
        $archive.Dispose()
    }

    if (-not (Test-Path $zipPath)) {
        throw "Arquivo $zipPath não foi criado"
    }

    $sizeMb = [Math]::Round((Get-Item $zipPath).Length / 1MB, 1)
    Write-Log "$Platform .zip criado: $zipPath ($sizeMb MB)" "SUCCESS"
    return $zipPath
}

# ==========================================
# MAIN
# ==========================================

try {
    $ResolvedProjectPath = Resolve-ProjectPath -RequestedPath $ProjectPath
    $ResolvedOutputDir = if ([string]::IsNullOrWhiteSpace($OutputDir)) {
        Join-Path $ResolvedProjectPath "builds"
    } else {
        $OutputDir
    }

    $targetWindows = (-not $OnlyLinux) -or $OnlyWindows
    $targetLinux = (-not $OnlyWindows) -or $OnlyLinux

    $windowsDir = Join-Path $ResolvedOutputDir "windows"
    $linuxDir = Join-Path $ResolvedOutputDir "linux"
    $windowsExe = Join-Path $windowsDir "CassinoSurvivals.exe"
    $linuxExe = Join-Path $linuxDir "CassinoSurvivals.x86_64"

    $needsBuild = (-not $OnlySelfCheck -and -not $SkipBuild)
    $needsExport = (-not $OnlySelfCheck -and -not $SkipExport)
    $needsImport = ($needsExport -and -not $SkipImport)
    $needsZip = (-not $OnlySelfCheck -and -not $SkipZip)
    $needsSelfCheck = ($OnlySelfCheck -or $needsExport -or $needsZip)

    $ResolvedDotnetExe = $null
    if ($needsBuild) {
        $ResolvedDotnetExe = Resolve-DotnetExe -RequestedRoot $DotnetRoot
    }

    $ResolvedGodotExe = $null
    if ($needsExport -or $needsImport) {
        $ResolvedGodotExe = Resolve-GodotExe -RequestedExe $GodotExe
    }

    Write-Log "=== Cassino Survivals - Build Playtest ==="
    Write-Log "Projeto: $ResolvedProjectPath"
    if ($null -ne $ResolvedDotnetExe) { Write-Log "Dotnet:  $ResolvedDotnetExe" }
    if ($null -ne $ResolvedGodotExe) { Write-Log "Godot:   $ResolvedGodotExe" }
    Write-Log "Output:  $ResolvedOutputDir"
    Write-Log "Alvos:   Windows=$targetWindows | Linux=$targetLinux"

    # 1. Verificar export templates antes de compilar/exportar
    if ($needsExport) {
        if (-not (Check-ExportTemplates -NeedWindows $targetWindows -NeedLinux $targetLinux)) {
            throw "Export templates 4.7.2.stable.mono ausentes ou incompletos."
        }
    }

    # 2. Sincronizar recursos importados (.godot/imported)
    if ($needsImport) {
        Run-GodotImport -ResolvedGodotExe $ResolvedGodotExe -ResolvedProjectPath $ResolvedProjectPath
    }

    # 3. Compilar C# em Release
    if ($needsBuild) {
        Run-DotnetBuild -DotnetExe $ResolvedDotnetExe -ResolvedProjectPath $ResolvedProjectPath
    }

    # 4. Exportar Windows e/ou Linux
    if ($needsExport) {
        if ($targetWindows) {
            Export-Platform -ResolvedGodotExe $ResolvedGodotExe -ResolvedProjectPath $ResolvedProjectPath `
                -PresetName "Windows Desktop" -OutputPath $windowsExe -Platform "Windows"
            Verify-SelfContainedOutput -BuildDir $windowsDir -ExpectedBinaryName "CassinoSurvivals.exe" -Platform "Windows"
        }

        if ($targetLinux) {
            Export-Platform -ResolvedGodotExe $ResolvedGodotExe -ResolvedProjectPath $ResolvedProjectPath `
                -PresetName "Linux" -OutputPath $linuxExe -Platform "Linux"
            Verify-SelfContainedOutput -BuildDir $linuxDir -ExpectedBinaryName "CassinoSurvivals.x86_64" -Platform "Linux"
        }
    }

    # 5. Validar --selfcheck ANTES de empacotar os .zip
    if ($needsSelfCheck) {
        if ($targetWindows -and $IsRunningOnWindows) {
            if (-not (Validate-WindowsBuild -ExePath $windowsExe)) {
                throw "Validação --selfcheck falhou na build Windows. Empacotamento cancelado."
            }
        } elseif ($targetLinux -and -not $IsRunningOnWindows) {
            if (-not (Validate-LinuxBuild -ExePath $linuxExe)) {
                throw "Validação --selfcheck falhou na build Linux. Empacotamento cancelado."
            }
        } else {
            Write-Log "Pulando execução local de --selfcheck (SO atual não executa o binário alvo diretamente)." "WARN"
        }
    }

    # 6. Criar .zip somente após aprovação do --selfcheck
    if ($needsZip) {
        if ($targetWindows) {
            Create-Zip -SourceDir $windowsDir -ExpectedBinaryName "CassinoSurvivals.exe" `
                -DestinationDir $ResolvedOutputDir -ZipName "CassinoSurvivals-Windows.zip" `
                -RootFolderName "CassinoSurvivals-Windows" -Platform "Windows" | Out-Null
        }

        if ($targetLinux) {
            Create-Zip -SourceDir $linuxDir -ExpectedBinaryName "CassinoSurvivals.x86_64" `
                -DestinationDir $ResolvedOutputDir -ZipName "CassinoSurvivals-Linux.zip" `
                -RootFolderName "CassinoSurvivals-Linux" -Platform "Linux" | Out-Null
        }
    }

    Write-Log "=== Build Concluído com Sucesso ===" "SUCCESS"
    if ($needsZip) {
        Write-Log "Outputs gerados:"
        if ($targetWindows) { Write-Log "  - $(Join-Path $ResolvedOutputDir 'CassinoSurvivals-Windows.zip')" }
        if ($targetLinux) { Write-Log "  - $(Join-Path $ResolvedOutputDir 'CassinoSurvivals-Linux.zip')" }
    }

    exit 0
} catch {
    Write-Log "Build FALHOU: $($_.Exception.Message)" "ERROR"
    exit 1
}
