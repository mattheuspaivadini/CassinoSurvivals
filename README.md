<div align="center">

# Cassino Survivals

**Sobreviva às hordas, gire os caça-níqueis e derrube os chefes do cassino.**

Um *survivor-like* 2D top-down feito em **Godot 4.7.2 Mono (C# / .NET 10)**: a frenesi de hordas de
*Vampire Survivors*, o combate direto de *Hotline Miami* e o neon de um cassino de Vice City.

![Godot](https://img.shields.io/badge/Godot-4.7.2%20.NET-478cbf?logo=godotengine&logoColor=white)
![C%23](https://img.shields.io/badge/C%23-.NET%2010-239120?logo=csharp&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-x64-0078D6?logo=windows&logoColor=white)
![Linux](https://img.shields.io/badge/Linux-x64-FCC624?logo=linux&logoColor=black)
[![GitHub Projects](https://img.shields.io/badge/Quadro%20de%20Tarefas-GitHub%20Projects-8250DF?logo=github)](https://github.com/users/mattheuspaivadini/projects/5)

</div>

---

## Visão Geral e Tema

Cassino Survivals coloca o jogador no papel de um apostador que precisa atravessar **3 Atos** de um
cassino neon tomado por hordas. Cada fase é uma arena com portas que se abrem, hordas que crescem em
ritmo e potência, e uma **Sala de Descanso** entre os combates onde você investe as fichas conquistadas
em melhorias, armas, bebidas e passivas da roleta. A cada 5 fases surge um **chefe** — vencer o chefe do
Ato 3 encerra a campanha.

| Ficha técnica | Valor |
|---|---|
| Engine | Godot 4.7.2 (Mono / .NET) |
| Linguagem | C# (.NET 10.0) |
| Renderer | `gl_compatibility` (pensado para GPU integrada) |
| Resolução base | 1920×1080 (janela padrão 1280×720, `canvas_items`) |
| Meta de FPS | 60 |
| Cena inicial | `scenes/MainMenu.tscn` |

---

## Controles

A mira é **automática** por padrão (a arma dispara no inimigo mais próximo). A tecla **T** alterna entre
mira automática e mira pelo mouse. O jogador carrega **2 slots de arma** simultâneos.

| Tecla / Entrada | Ação |
|---|---|
| **WASD** / **Setas** | Mover pela arena |
| **Espaço** | Dash (atravessa inimigos sem travar o movimento) |
| **T** | Alternar mira automática / mira pelo mouse |
| **R** | Recarregar a arma manualmente |
| **1** / **2** / **Scroll do mouse** | Trocar entre os 2 slots de arma |
| **E** | Usar a estação da Sala de Descanso (perto dela) |
| **TAB** (segurar) | Ver o resumo da build atual |
| **ESC** | Pausa / fechar telas (com volume Geral, Música e Efeitos) |
| **Mouse** | Navegar menus e escolher opções |

---

## Sistemas de Gameplay

### Progressão: 3 Atos / 15 Fases

A campanha tem **15 fases** divididas em **3 Atos de 5 fases**. Ao fim de cada fase normal o jogador passa
pela Sala de Descanso. As fases **5, 10 e 15** são arenas de chefe.

| Ato | Tema | Fases | Arena | Chefe |
|:---:|---|:---:|---|---|
| 1 | **Salão das Fichas** | 1–5 | `scenes/levels/Fase1.tscn` | **Rainha** (Fase 5) |
| 2 | **Mesa High Stakes** | 6–10 | `scenes/levels/ArenaAto2.tscn` | **Rei de Paus** (Fase 10) |
| 3 | **Sala VIP** | 11–15 | `scenes/levels/ArenaAto3.tscn` | **Máquina Caça-Níquel** (Fase 15) |

Cada fase tem uma duração-alvo, um total de inimigos e escalas crescentes de **HP** e **dano**. Os tipos de
inimigo são liberados em escada conforme a fase avança. As arenas de chefe usam `scenes/levels/ArenaBoss.tscn`.
Após a Fase 14, os caça-níqueis de armas e melhorias deixam de aparecer na Sala de Descanso.

### Sala de Descanso

Entre fases o jogador entra na `scenes/levels/SalaDescanso.tscn` e gasta as **Fichas** da run em 4 estações
(apertando **E** perto delas). O jogo pausa enquanto o modal está aberto, e sair antes de girar não cobra nada.

| Estação | Custo | O que faz |
|---|:---:|---|
| **Balcão do Bar** | 1 ficha | Escolhe 1 bebida: **Cura**, **Dano** ou **Velocidade**. |
| **Caça-níquel de Melhorias** | 1 ficha | 3 rolos: Jogador ou Arma, 1 de 3 atributos, bônus de 5% a 30% (permanente na run). |
| **Caça-níquel de Armas** | 2 fichas | 3 rolos entre as 8 armas. Escolhe 1 slot (ou recusa o giro — a ficha não volta). |
| **Mesa de Roleta** | 4–5 fichas | Sorteia 2 **Passivas Únicas** que você ainda não tem e escolhe 1. Máx. 1 por sala, 3–4 por run. |

**Caça-níquel de Armas** — o prêmio depende de quantas vezes a arma apareceu nos 3 rolos:

| Aparições | Já possui a arma | Arma nova |
|:---:|:---:|:---:|
| 1× | +1 nível | Desbloqueia no nível 1 |
| 2× | +2 níveis | Desbloqueia no nível 2 |
| 3× (Jackpot) | +3 níveis | Desbloqueia no nível 3 |

A **Sorte** (Loja Externa, Nv 0–5) melhora as chances de 2×/3× no Caça-níquel de Armas e das faixas altas
no de Melhorias.

### Armas (8, evolução até Nv 10)

A arma dispara automaticamente no alvo mais próximo (ou na mira do mouse, com **T**), com cadência,
pente e recarga próprios. Todas as 8 armas evoluem até o **Nível 10**.

| Arma | Perfil |
|---|---|
| **Pistola** | Inicial, equilibrada, ágil e com recarga muito rápida. |
| **Revólver** | Alto impacto em curto/médio alcance e recarga rápida. |
| **Escopeta** | Cone de 5 projéteis em curto alcance; limpa enxames. |
| **M4** | Automática precisa e constante, ótima cadência. |
| **AK-47** | Automática pesada, leve dispersão e alto dano por projétil. |
| **Machine Gun** | Cadência altíssima e pente gigante; recarga longa. |
| **Sniper** | Dano altíssimo com perfuração nativa (até 3–4 inimigos em linha). |
| **Rifle de Caça** | Precisão pesada de longo alcance. |

**Escala por nível (PDF, seção 4):**
- **+15% de dano por nível** e **+25% adicional no Nv 10** (arma **Dourada**);
- **−5% de tempo de recarga por nível** (teto de −45% no Nv 10);
- **Nv 5**: marco de **+15% de cadência de tiro**;
- O nível também aumenta o tamanho do pente.

### Passivas da Roleta (12)

Sorteio sem repetição na Mesa de Roleta. Cada passiva altera uma regra de combate para o resto da run.

| Passiva | Efeito |
|---|---|
| **Calibre Pesado** | Todas as armas ganham +1 de perfuração. |
| **Efeito Dominó** | Inimigos abatidos por você explodem em área curta. |
| **Gelo no Copo** | Projéteis aplicam −30% de velocidade por 1,5 s. |
| **Mão Quente** | Projéteis queimam: +30% do dano ao longo de 1,5 s. |
| **All-In** | Todas as balas aplicam empurrão. |
| **Saque Rápido** | Arma guardada recarrega em 0,8 s e troca concede +25% de dano por 1,5 s. |
| **Virar a Mesa** | Ao sofrer dano, libera um pulso que empurra inimigos. |
| **Blefe Perfeito** | A cada 15 s, o próximo dash atravessa sem sofrer dano. |
| **Open Bar** | Bebidas ficam 50% mais eficientes. |
| **Troco em Sangue** | Cura 5% a cada 20 abates e 3% por Dourado. |
| **777 Crítico** | 20% de chance de crítico (2× de dano). |
| **Sangue Frio** | Menos HP, mais velocidade e cadência (até +35%). |

### Bebidas

Compradas no Balcão do Bar (1 ficha). Efeitos de tipos diferentes acumulam; repetir o mesmo tipo apenas
reinicia o tempo.

| Bebida | Efeito |
|---|---|
| **Cura** | Recupera 35% do HP máximo na hora. |
| **Dano** | +40% de dano por 30 s. |
| **Velocidade** | +25% de movimento e +30% de cadência por 30 s. |

A eficiência é ampliada pelo upgrade **Barman** (+8% por nível) e pela passiva **Open Bar** (+50%). As
bebidas ativas aparecem no HUD com o tempo restante.

### Inimigos e Chefes

Os inimigos comuns formam o bestiário dos **4 Naipes**, além dos arquétipos base do cassino. Versões
**Douradas** são elites mais resistentes e soltam fichas ao morrer.

| Arquétipo | Papel |
|---|---|
| **Ficha** (Crupiê Veloz) | Inimigo padrão ágil; flanqueia em vez de marchar em fila. |
| **Fichona** (Capanga) | Tanque resistente a empurrão; investidas e golpes em área telegrafados. |
| **Champanhe** (Garrafa) | Corre no jogador e explode, deixando poça de dano contínuo. |
| **Carta de Espadas / Ouros / Paus / Copas** | Cartas dos 4 Naipes com comportamentos próprios, liberadas ao longo dos Atos. |

| Chefe | Fase | HP | Observações |
|---|:---:|---:|---|
| **Rainha** | 5 | 3.200 | Chefe do Ato 1 (Salão das Fichas). |
| **Rei de Paus** | 10 | 6.800 | Chefe do Ato 2 (Mesa High Stakes). |
| **Máquina Caça-Níquel** | 15 | 14.000 | Chefe final do Ato 3 (Sala VIP). |

Cada chefe tem um **teto de DPS** (`BossDpsCap`) para garantir lutas com fases e telegrafia, e concede
fichas e dinheiro ao ser derrotado.

### Loja Externa e Almanaque

O dinheiro (**$**) é **permanente**, salvo entre partidas, e gasto na **Loja Externa** (5 níveis por upgrade):

| Upgrade | Efeito por nível |
|---|---|
| **Vigor** | +6% de HP máximo por nível (até +30%). |
| **Arsenal** | +5% de dano aditivo por nível (até +25%). |
| **Imortalidade** | +10% de chance por nível de reviver 1× ao zerar o HP (até 50%). |
| **Barman** | +8% de eficiência nas bebidas por nível (até +40%). |
| **Sorte** | Eleva a linha das Tabelas A e B de Sorte (Nv 0 → Nv 5). |

O **Almanaque do Cassino** (menu **ALMANAQUE**) é uma enciclopédia com **7 abas** — Inimigos & Bosses,
Armas, Passivas, Bebidas, Loja Externa, Estações e Combos de upgrade — totalizando **43 entradas + 36 combos
(79 itens)**. Cada ficha revelada paga um bônus em **$**, incentivando a exploração.

---

## Modos de Jogo e Persistência

### Modo Normal
Campanha completa de 15 fases com todas as mecânicas e a Loja Externa ativa. Iniciado pelo botão **JOGAR**.

### Modo Hardcore
Desafio puro, iniciado pelo botão **MODO HARDCORE** (com tela de confirmação). Regras:
- **Status 100% base**: os upgrades Vigor, Arsenal e Barman da Loja Externa são desativados;
- **Sorte travada no Nv 0**: tabelas dos caça-níqueis no padrão base;
- **Sem Imortalidade**: zerar o HP encerra a run, sem chance de reviver.

A flag de Hardcore fica gravada no checkpoint e é exibida no botão **CONTINUAR**.

### Modo Sandbox / Debug
Arena de testes isolada, **100% ausente da campanha normal**. Aberta pelo botão **SANDBOX** do menu ou pela
flag de linha de comando `--enemy-sandbox`. Permite testar os **7 arquétipos** de inimigos (comuns e
Dourados) e os **3 chefes** com os parâmetros oficiais da campanha (HP, HP fixo e teto de DPS).

### Autosave / Checkpoint (`Continuar`)
A run salva um checkpoint a cada entrada de fase e na Sala de Descanso, em `user://run_save.cfg`. **Nada do
combate em andamento é salvo** — apenas o último ponto seguro (fase, fichas, dinheiro, score, armas e níveis,
passivas, HP, modo Hardcore). Se houver um save válido, o menu exibe o botão **CONTINUAR** com a fase/Sala de
Descanso e a indicação de Hardcore. Saves ausentes, de versão antiga ou corrompidos são descartados com
*fallback* seguro, sem derrubar o jogo.

---

## Como Executar

### Requisitos
- **Godot 4.7.2 — versão .NET/Mono** (não a versão padrão);
- **.NET SDK 10.0**;
- (Opcional, para gerar builds) **export templates** `4.7.2.stable.mono` instalados no Godot.

### Pelo editor
1. Clone o repositório e importe `project.godot` pelo gerenciador de projetos do Godot.
2. Aguarde a restauração dos pacotes .NET.
3. Pressione **F5**. A cena inicial é `scenes/MainMenu.tscn`.

### Pela linha de comando
```bash
dotnet build
godot --path .                    # abre o jogo
```

### Validação automatizada
O `--selfcheck` roda as regras puras (caça-níqueis, armas, campanha, passivas, Almanaque, checkpoint, game
feel e telegrafia) sem abrir janela e encerra com código 0 quando tudo passa:
```bash
godot --headless --path . -- --selfcheck
# saída esperada: selfcheck OK
```

---

## Como Gerar Builds (Playtest)

O script `scripts/Tools/build_playtest.bat` (wrapper do `build_playtest.ps1`) automatiza o processo:

1. Confere os **export templates** `4.7.2.stable.mono`;
2. Compila em **Release** (`dotnet build --configuration Release`);
3. Exporta as builds **Windows** e **Linux** via Godot headless;
4. Empacota em `.zip` prontos para upload;
5. Valida a build Windows executando `--selfcheck`.

```bat
scripts\Tools\build_playtest.bat
```

Saídas em `builds\` (ignoradas pelo Git):

| Arquivo | Plataforma |
|---|---|
| `builds\CassinoSurvivals-playtest-windows.zip` | Windows x64 |
| `builds\CassinoSurvivals-playtest-linux.zip` | Linux x64 |

> O wrapper `.bat` contém caminhos absolutos de desenvolvimento (`PROJECT_PATH`, `GODOT_EXE`, `DOTNET_ROOT`).
> Ajuste-os para a sua máquina antes de rodar. O `build_playtest.ps1` aceita parâmetros como `-ProjectPath`,
> `-GodotExe`, `-DotnetRoot`, `-SkipExport`, `-SkipZip` e `-OnlySelfCheck`.

---

## Arquitetura de Pastas

```
autoloads/          Singletons globais: GameManager, AudioManager, PauseMenu
scenes/             Cenas base: MainMenu, Cutscene, Player, Enemy, Projectile, Drop, Helper, SlotMachine
  levels/           Arenas: Fase1, ArenaAto2, ArenaAto3, ArenaBoss, SalaDescanso, Tutorial
scripts/
  Casino/           Regras e UI do cassino: SlotRules, SlotMachine(UI), LoungeRules/Station, DrinkRules,
                    PassiveCatalog/Rules, LuckTables, UpgradeRoll, WeaponSlotRoll, RunState, Wayfinder
  Enemies/          Enemy, EnemySpawner, EnemyRules, EnemyCatalog, projéteis, telegrafia e Brains (comuns/bosses)
  Helpers/          Drop, DropManager, DropType, Helper
  Level/            CampaignRules, Arena, ArenaGrid, FlowField, HordeDirector/Plan, RoundRules, SpawnDoor, ExitDoor
  Meta/             MetaProgress (Loja Externa), RunCheckpoint (autosave), CodexCatalog/Progress (Almanaque)
  Player/           PlayerController, OrbitingWeapon
  Resources/        WeaponData, EnemyData (Resources)
  Tools/            build_playtest.bat / build_playtest.ps1
  UI/               MainMenu, HUD, ControlsGuideUI, BuildSummaryPanel, EndScreenUI, ShopPanel, CodexUI,
                    EnemySandboxUI, OnboardingGuide, DisplaySettings, GameFeel, OffscreenPointers
  Weapons/          WeaponInstance, WeaponSystem, Projectile, AimSettings
resources/
  weapons/          .tres das 8 armas oficiais
  enemies/          .tres de inimigos e chefes
assets/             Sprites, tilesets, SFX e músicas
builds/             Saída dos pacotes de playtest (ignorado pelo Git)
docs/               Especificações e planos de design
```

**Pontos de arquitetura:**
- Regras puras (sem nós de cena) concentradas em `CampaignRules`, `SlotRules`, `LoungeRules`, `DrinkRules`,
  `PassiveRules`, `EnemyRules`, `RoundRules` e `RunCheckpoint` — todas cobertas pelo `--selfcheck`.
- UI desacoplada da lógica por *signals* (`HpChanged`, `ScoreChanged`, etc.); HUD só atualiza quando muda.
- Sem consultas de física no loop principal: mira, acertos e coleta usam `LengthSquared`; o spawner mantém a
  lista de inimigos ativos com remoção O(1).
- Renderer `gl_compatibility` para rodar bem em GPU integrada.

---

## Créditos da Equipe

Projeto desenvolvido em equipe para a disciplina (Godot 4.7.2 Mono / C#):

| Membro | Colaboração |
|---|---|
| **mattheuspaivadini** | Coordenação do repositório, arenas, campanha e integrações. |
| **jhenriquecs** | Game feel, HUD/pausa, menu principal, estações do cassino, sandbox e exportação/builds. |
| **gabrielclaudinop** | Inimigos, chefes e balanceamento de combate. |
| **Jose-Carlos-Abreu** | Estabilidade, testes finais (`--selfcheck`) e documentação. |
| **lduarte-dev** | Design de níveis e conteúdo. |
| **Enzuuuuu** | Arte, sprites e polimento visual. |

Acompanhe o andamento em [GitHub Projects #5](https://github.com/users/mattheuspaivadini/projects/5).

---

## Links

- **Repositório:** https://github.com/mattheuspaivadini/CassinoSurvivals
- **Quadro de tarefas:** https://github.com/users/mattheuspaivadini/projects/5
- **Plano de migração (Unity → Godot):** [MIGRATION_PLAN.md](MIGRATION_PLAN.md)

> A versão original em Unity permanece no histórico do Git, antes do merge `feat/godot-migration`.
