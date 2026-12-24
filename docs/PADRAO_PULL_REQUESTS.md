# Padrão de Pull Requests — Cassino Survivals

Este documento define o padrão oficial para abertura e descrição de **Pull Requests (PRs)** no repositório `CassinoSurvivals` a partir da **Trilha 3**.

> O template da Seção 5 está configurado em [`.github/PULL_REQUEST_TEMPLATE.md`](../.github/PULL_REQUEST_TEMPLATE.md) para pré-preencher automaticamente novos PRs abertos no GitHub.

---

## 1. Princípios Gerais

1. **Toda alteração entra via Pull Request:** nenhuma mudança de código, cena, arte, áudio, balanceamento ou documentação deve ir por push direto em `develop` ou `main`.
2. **Rastreabilidade individual (avaliação da Trilha 3):** como cada integrante é avaliado individualmente, cada PR deve conter trabalho claro, coeso e atribuível ao seu autor — servindo diretamente como evidência na Ficha de Submissão e na apresentação.
3. **Escopo focado e entregas parciais seguras (preferencialmente `1 issue = 1 PR`):** evite misturar features ou áreas não relacionadas no mesmo PR. Se uma entrega ficar muito grande ou precisar ser iniciada agora e concluída depois, divida em PRs menores e encadeados apontando para a mesma issue com `Refs #NNN` e fechando no último com `Closes #NNN`. **Qualquer PR parcial mergeado na `develop` com `Refs #NNN` não pode quebrar o build (`dotnet build` / `--selfcheck`) nem deixar o jogo em estado quebrado** enquanto a parte restante não for entregue.
4. **Autonomia com transparência:** se você implementou algo que ainda não tem issue no GitHub Projects `#5` ou decidiu alterar/reduzir parte do escopo de uma issue atribuída a você, **deixe isso explícito na seção `Issue(s) Relacionada(s)`** para que a gestão consiga atualizar o board sem adivinhação.

---

## 2. Fluxo de Branches e Branch Alvo (`base`)

| Tipo de PR | Branch alvo (`base`) | Prefixo da branch (`head`) | Exemplos |
| :--- | :---: | :--- | :--- |
| Nova funcionalidade de código / Sandbox | `develop` | `feat/` | `feat/armas-explosivas`, `feat/sandbox-qol` |
| Correção de bug | `develop` | `fix/` | `fix/colisao-bolsa-vip`, `fix/hud-escala` |
| Refatoração técnica / melhoria interna | `develop` | `refactor/` | `refactor/loja-duas-camadas` |
| Arte, sprites, animações, molduras, UI visual | `develop` | `art/` | `art/sprites-personagens`, `art/arenas-boss` |
| Design de níveis, cenas `.tscn`, colisões | `develop` | `level/` | `level/colisao-unica-arenas`, `level/sala-desafio` |
| Balanceamento numérico / tabelas / Lore | `develop` | `balance/` | `balance/checkpoint-7`, `balance/economia-loja` |
| Trilhas, SFX, mixagem e `AudioManager` | `develop` | `audio/` | `audio/trilhas-checkpoint-7`, `audio/dinamico` |
| Documentação, README, planejamento | `develop` | `docs/` | `docs/padrao-prs`, `docs/readme-trilha-3` |
| Manutenção, tooling, export presets, limpeza | `develop` | `chore/` | `chore/docs-trilha-3`, `chore/export-presets` |
| Entrega de versão / publicação (`develop` → `main`) | `main` | `develop` ou `release/` | `release/trilha-3` |

**Antes de abrir o PR:**
- Atualize sua branch a partir da `develop` mais recente (`git fetch origin && git merge origin/develop` ou `rebase`) e resolva eventuais conflitos localmente.
- Verifique no diff que não subiram arquivos indesejados (saves pessoais, `.godot/`, `bin/`, `obj/`, cenas de teste temporárias).

---

## 3. Padrão de Título do PR

Siga o formato de **Conventional Commits** em português, curto e no imperativo:

```text
<tipo>(<escopo>): <descrição objetiva>
```

- **Tipos aceitos:** `feat`, `fix`, `refactor`, `art`, `level`, `balance`, `audio`, `docs`, `chore`, `test`, `release`.
- **Escopo (opcional quando for global):** área ou módulo principal (`weapons`, `evolutions`, `sandbox`, `hud`, `roleta`, `characters`, `shop`, `achievements`, `codex`, `arenas`, `bosses`, `infinite`, `ranking`, `audio`, `docs`, `repo`).

**Exemplos:**
- `fix: correções iniciais pós-playtest`
- `feat(weapons): implementa Bomba de Pavio, Ficha-Mina e Coquetel Molotov`
- `art(characters): adiciona spritesheets de Barman, Valentina e Segurança`
- `level(arenas): audita Colisão Única e posiciona pontos de Hazards`
- `audio(checkpoint-7): adiciona trilhas Lounge e Rei Tigre e preenche slots vazios`
- `balance(checkpoint-7): calibra dano das novas armas, evoluções e hazards`
- `docs(repo): reorganiza pasta docs e define padrão de Pull Requests`

---

## 4. Estrutura do Corpo do PR

As seções devem seguir exatamente a ordem e o formato abaixo:

| Ordem | Seção | Obrigatoriedade | O que colocar |
| :---: | :--- | :---: | :--- |
| 1 | **`## Resumo`** | **Obrigatória** | 1 parágrafo curto explicando o objetivo do PR, a qual Milestone/Checkpoint pertence (ex.: *Checkpoint 7 — Seção 4*) e se houve qualquer ajuste de escopo em relação à especificação. |
| 2 | **`## Issue(s) Relacionada(s)`** | **Obrigatória** | Use `Closes #NNN` (fecha a issue ao mergear) ou `Refs #NNN` (entrega parcial ou alteração de escopo — explique em 1 linha o que falta/mudou). Se não houver issue prévia, escreva: `Sem issue prévia — abrir issue retroativa para documentação no Project #5.` |
| 3 | **`## O que foi feito`** | **Obrigatória** | Estruturada obrigatoriamente em **seções numeradas (`### 1. ...`, `### 2. ...`) com subtópicos (`- ...`)** dentro de cada seção, detalhando arquivos, cenas, scripts, assets ou parâmetros numéricos alterados. |
| 4 | **`## Modo Sandbox / Como Testar`** | **Obrigatória** *(exceto `docs`/`chore` puro)* | Passo a passo rápido (2–5 linhas) para qualquer colega ou avaliador reproduzir e ver a entrega funcionando na Godot — indicando os botões/atalhos no **Modo Sandbox** quando aplicável. |
| 5 | **`## Impacto em Outras Áreas / Dependências`** | **Recomendada** *(obrigatória se houver)* | Informe se o PR usa **placeholders temporários** (ex.: sprite/som provisório aguardando Arte/Áudio), se alterou contrato/interface que afeta outro integrante, se requer `godot --headless --path . --import` ou qual issue de colega foi desbloqueada. |
| 6 | **`## Evidências Visuais / Áudio`** | **Obrigatória** *(nas áreas onde fizer sentido: Arte, Áudio, Level Design/UI e Programação com funcionalidade visualmente registrável)* | **Prints e vídeos** demonstrando o resultado, junto com declaração de autoria (**Arte/Áudio próprio** vs. **Terceiros + crédito/licença**). |
| 7 | **`## Testes / Verificação`** | **Opcional** | Espaço opcional para registrar comandos executados (`dotnet build`, `--selfcheck`) ou notas extras de verificação (os critérios detalhados de teste permanecem na própria issue vinculada). |

---

## 5. Template Padrão de Pull Request (`.github/PULL_REQUEST_TEMPLATE.md`)

```markdown
## Resumo
<!-- 1 parágrafo curto: o que este PR entrega, a qual Checkpoint/Milestone (e seção da especificação) pertence e se houve ajuste de escopo. -->

## Issue(s) Relacionada(s)
- Closes #<!-- número da issue (ou use "Refs #" se for parcial / "Sem issue prévia — abrir issue retroativa para documentação no Project #5") -->
<!-- Se houve mudança ou redução de escopo por autonomia, explique em 1 linha aqui. -->

## O que foi feito
### 1. <!-- Nome do componente / entrega -->
- ...
- ...

### 2. <!-- Segundo componente / entrega (remova se houver apenas 1) -->
- ...

## Modo Sandbox / Como Testar
<!-- Remova apenas em PRs puramente de docs/chore -->
1. Abra o jogo (ou rode `godot --path . -- --enemy-sandbox`).
2. ...
3. Resultado esperado: ...

## Impacto em Outras Áreas / Dependências
- **Placeholders / pendências:** <!-- Nenhum / Usa sprite ou som temporário aguardando #NNN -->
- **Desbloqueia / impacta:** <!-- Ex.: Desbloqueia #NNN; requer `godot --headless --path . --import` -->

## Evidências Visuais / Áudio
<!-- Obrigatória para Arte, Áudio, Level Design/UI e Programação com resultado visualmente registrável. Anexe prints e vídeos e informe a autoria (próprio vs. terceiros + crédito/licença). -->

## Testes / Verificação
<!-- Seção opcional: registre aqui comandos executados (ex.: dotnet build, --selfcheck) ou observações adicionais de teste. -->
```
