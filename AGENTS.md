# AGENTS.md

## Regras de encoding (UTF-8 sem BOM)

Todos os arquivos versionados do repositório (`.cs`, `.tres`, `.tscn`, `.md`) devem ser salvos em **UTF-8 sem BOM**.

### Motivo

No commit `58ceccc` (merge do PR #167), o uso de `Get-Content` (default CP1252 no Windows PowerShell 5.1) combinado com `WriteAllLines` sem encoding explícito causou **double-mojibake** (`ÃƒÂ`, 485 ocorrências) em `scripts/SelfCheck.cs`. O problema foi documentado no PR #174 e corrigido na `develop` pelo PR #172 / commit `775ad09`.

### Proibição explícita

Não use `Get-Content`, `Set-Content`, `Add-Content` nem `Out-File` do PowerShell 5.1 para ler/gravar arquivos versionados sem encoding explícito:
- Sem flag: lê/grava usando CP1252 (Windows-1252), corrompendo caracteres Unicode.
- Com `-Encoding UTF8`: o PowerShell 5.1 **grava BOM** (UTF-8 with BOM), o que não é desejado neste repositório.

### Alternativas seguras obrigatórias

**Python 3** (preservando fim de linha):

```python
with open("caminho/do/arquivo.cs", "r", encoding="utf-8") as f:
    texto = f.read()
with open("caminho/do/arquivo.cs", "w", encoding="utf-8", newline="") as f:
    f.write(texto)
```

**.NET** (`[System.IO.File]::ReadAllText/WriteAllText` com `UTF8Encoding` sem BOM):

```powershell
$texto = [System.IO.File]::ReadAllText($caminho, [System.Text.UTF8Encoding]::new($false))
[System.IO.File]::WriteAllText($caminho, $texto, [System.Text.UTF8Encoding]::new($false))
```

### Exceções

- Não remover BOM de `CassinoSurvivals.sln`.
- Não mexer em `.godot/`.

### Checagem obrigatória antes de commitar

- `0` ocorrências de mojibake (`Ãƒ`, `Ã‚`, `Ã¢`, `ï¿½`, `\uFFFD`) em `.cs`, `.tres`, `.tscn`, `.md`.
- `0` arquivos com UTF-8 BOM em `.cs`, `.tres`, `.tscn`, `.md`.
