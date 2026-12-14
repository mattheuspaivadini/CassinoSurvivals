#!/usr/bin/env bash
set -euo pipefail

# ==========================================
# Cassino Survivals - Build Script (Linux/macOS)
# Gera CassinoSurvivals-Windows.zip e CassinoSurvivals-Linux.zip
# ==========================================
# Uso:
#   ./scripts/Tools/build_playtest.sh [--only-windows | --only-linux] [--skip-import]
# Variáveis opcionais:
#   GODOT_EXE   - Caminho para o binário do Godot 4.7.2 Mono
#   DOTNET_ROOT - Diretório do .NET SDK (se fora do PATH)

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_PATH="$(cd "$SCRIPT_DIR/../.." && pwd)"
OUTPUT_DIR="$PROJECT_PATH/builds"

ONLY_WINDOWS=0
ONLY_LINUX=0
SKIP_IMPORT=0

for arg in "$@"; do
  case "$arg" in
    --only-windows) ONLY_WINDOWS=1 ;;
    --only-linux)   ONLY_LINUX=1 ;;
    --skip-import)  SKIP_IMPORT=1 ;;
    *) echo "[ERRO] Argumento desconhecido: $arg" >&2; exit 1 ;;
  esac
done

TARGET_WINDOWS=1
TARGET_LINUX=1
if [[ "$ONLY_WINDOWS" -eq 1 && "$ONLY_LINUX" -eq 0 ]]; then TARGET_LINUX=0; fi
if [[ "$ONLY_LINUX" -eq 1 && "$ONLY_WINDOWS" -eq 0 ]]; then TARGET_WINDOWS=0; fi

resolve_godot() {
  if [[ -n "${GODOT_EXE:-}" ]]; then echo "$GODOT_EXE"; return; fi
  for bin in Godot_v4.7.2-stable_mono_linux.x86_64 godot-mono godot4 godot; do
    if command -v "$bin" >/dev/null 2>&1; then command -v "$bin"; return; fi
  done
  echo "[ERRO] Godot 4.7.2 Mono não encontrado. Defina GODOT_EXE ou adicione ao PATH." >&2
  exit 1
}

GODOT_BIN="$(resolve_godot)"
command -v dotnet >/dev/null 2>&1 || { echo "[ERRO] 'dotnet' não encontrado no PATH." >&2; exit 1; }
command -v zip >/dev/null 2>&1 || { echo "[ERRO] 'zip' não encontrado no PATH (instale com: sudo apt install zip)." >&2; exit 1; }

TEMPLATES_DIR="${GODOT_EXPORT_TEMPLATES_DIR:-${XDG_DATA_HOME:-$HOME/.local/share}/godot/export_templates/4.7.2.stable.mono}"
[[ -d "$TEMPLATES_DIR" ]] || { echo "[ERRO] Export templates ausentes em: $TEMPLATES_DIR" >&2; exit 1; }

echo "=== Cassino Survivals - Build ==="
echo "Projeto:   $PROJECT_PATH"
echo "Godot:     $GODOT_BIN"
echo "Templates: $TEMPLATES_DIR"

if [[ "$SKIP_IMPORT" -eq 0 ]]; then
  echo "[1/5] Sincronizando recursos (--import)..."
  "$GODOT_BIN" --headless --path "$PROJECT_PATH" --import
fi

echo "[2/5] Compilando C# em Release..."
dotnet build "$PROJECT_PATH/CassinoSurvivals.csproj" --configuration Release

write_readme() {
  local platform="$1"
  local dest="$2"
  if [[ "$platform" == "Windows" ]]; then
    cat > "$dest" << 'EOF'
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
EOF
  else
    cat > "$dest" << 'EOF'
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
EOF
  fi
}

verify_self_contained() {
  local dir="$1"
  local platform="$2"
  local marker="$3"
  local data_dir
  data_dir="$(find "$dir" -maxdepth 1 -type d -name 'data_*' | head -n 1)"
  [[ -n "$data_dir" ]] || { echo "[ERRO] [$platform] Pasta data_* ausente em $dir" >&2; exit 1; }
  [[ -f "$data_dir/CassinoSurvivals.dll" ]] || { echo "[ERRO] [$platform] CassinoSurvivals.dll ausente em $data_dir" >&2; exit 1; }
  if ! find "$data_dir" -name "$marker" | grep -q .; then
    echo "[AVISO] [$platform] '$marker' não encontrado em $data_dir — máquina destino pode precisar do .NET 10 Runtime."
  else
    echo "[OK] [$platform] Runtime .NET self-contained verificado ($(basename "$data_dir"))"
  fi
}

package_zip() {
  local src_dir="$1"
  local folder_name="$2"
  local zip_name="$3"
  local platform="$4"

  local stage_root="$OUTPUT_DIR/.stage_$folder_name"
  rm -rf "$stage_root"
  mkdir -p "$stage_root/$folder_name"
  cp -a "$src_dir/." "$stage_root/$folder_name/"
  find "$stage_root/$folder_name" -type f \( -name '*.console.exe' -o -name '*.pdb' \) -delete
  write_readme "$platform" "$stage_root/$folder_name/LEIA-ME.txt"
  if [[ "$platform" == "Linux" ]]; then
    chmod +x "$stage_root/$folder_name/CassinoSurvivals.x86_64"
  fi

  rm -f "$OUTPUT_DIR/$zip_name"
  (cd "$stage_root" && zip -r -q "$OUTPUT_DIR/$zip_name" "$folder_name")
  rm -rf "$stage_root"
  echo "[OK] Criado: $OUTPUT_DIR/$zip_name ($(du -h "$OUTPUT_DIR/$zip_name" | cut -f1))"
}

echo "[3/5] Exportando plataformas..."
if [[ "$TARGET_WINDOWS" -eq 1 ]]; then
  rm -rf "$OUTPUT_DIR/windows"
  mkdir -p "$OUTPUT_DIR/windows"
  "$GODOT_BIN" --headless --path "$PROJECT_PATH" --export-release "Windows Desktop" "$OUTPUT_DIR/windows/CassinoSurvivals.exe"
  verify_self_contained "$OUTPUT_DIR/windows" "Windows" "coreclr.dll"
fi

if [[ "$TARGET_LINUX" -eq 1 ]]; then
  rm -rf "$OUTPUT_DIR/linux"
  mkdir -p "$OUTPUT_DIR/linux"
  "$GODOT_BIN" --headless --path "$PROJECT_PATH" --export-release "Linux" "$OUTPUT_DIR/linux/CassinoSurvivals.x86_64"
  chmod +x "$OUTPUT_DIR/linux/CassinoSurvivals.x86_64"
  verify_self_contained "$OUTPUT_DIR/linux" "Linux" "libcoreclr.so"
fi

echo "[4/5] Validando --selfcheck..."
if [[ "$TARGET_LINUX" -eq 1 ]]; then
  (cd "$OUTPUT_DIR/linux" && ./CassinoSurvivals.x86_64 --headless -- --selfcheck)
  echo "[OK] Self-check passou na build Linux exportada!"
else
  echo "[AVISO] Valide o .exe do Windows executando-o em uma máquina Windows limpa."
fi

echo "[5/5] Empacotando arquivos .zip..."
if [[ "$TARGET_WINDOWS" -eq 1 ]]; then
  package_zip "$OUTPUT_DIR/windows" "CassinoSurvivals-Windows" "CassinoSurvivals-Windows.zip" "Windows"
fi
if [[ "$TARGET_LINUX" -eq 1 ]]; then
  package_zip "$OUTPUT_DIR/linux" "CassinoSurvivals-Linux" "CassinoSurvivals-Linux.zip" "Linux"
fi

echo "=== Build concluído com sucesso! ==="
