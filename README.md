<div align="center">

# Cassino Survivals

**Sobreviva às hordas, gire os caça-níqueis e derrube os chefes do cassino**

Um *survivor-like* 2D top-down feito em **Godot 4.7.2 Mono (C# / .NET 10)**.

![Godot](https://img.shields.io/badge/Godot-4.7.2%20.NET-478cbf?logo=godotengine&logoColor=white)
![C%23](https://img.shields.io/badge/C%23-.NET%2010-239120?logo=csharp&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-x64-0078D6?logo=windows&logoColor=white)
![Linux](https://img.shields.io/badge/Linux-x64-FCC624?logo=linux&logoColor=black)
[![Itch.io](https://img.shields.io/badge/Download-Itch.io-FA5C5C?logo=itchdotio&logoColor=white)](https://gabrielclaudinop.itch.io/cassino-survivals)
[![GitHub Projects](https://img.shields.io/badge/Quadro%20de%20Tarefas-GitHub%20Projects-8250DF?logo=github)](https://github.com/users/mattheuspaivadini/projects/5)

</div>

---

## Visão Geral

**Cassino Survivals** coloca você no papel de um apostador preso em um cassino neon dominado por hordas.
A campanha atravessa **3 Atos (15 fases)** com ritmo crescente, **Salas de Descanso** entre os combates
para montar sua build com fichas e **3 Chefes** com padrões telegrafados e fases de invulnerabilidade.

- **Mecânica central:** movimentar-se pela arena usando dash e cobertura para sobreviver a hordas crescentes enquanto dispara com até 2 armas equipadas, coletando fichas e dinheiro para evoluir a build entre as fases.
- **Objetivo:** atravessar os 3 Atos do cassino (Salão das Fichas, Mesa High Stakes e Sala VIP), derrotando as hordas e os 3 chefes.
- **Condição de vitória:** derrotar o chefe final na Fase 15 (**Máquina Caça-Níquel**).
- **Condição de derrota:** ter o HP zerado em combate (sem efeito de reviver disponível).

---

## Como Baixar e Jogar (Itch.io)

> **Não é necessário instalar Godot nem .NET** — as builds distribuídas já incluem tudo o que o jogo precisa (*self-contained*).

Baixe a versão para o seu sistema na página oficial do projeto no Itch.io:

- **Download (Windows x64 e Linux x64):** [https://gabrielclaudinop.itch.io/cassino-survivals](https://gabrielclaudinop.itch.io/cassino-survivals)

### Windows x64 *(build principal)*
1. Baixe **`CassinoSurvivals-Windows.zip`** no Itch.io.
2. **Extraia todo o conteúdo do `.zip`** para uma pasta antes de abrir *(não execute o `.exe` diretamente de dentro do `.zip`)*.
3. Mantenha a pasta **`data_CassinoSurvivals_windows_x86_64`** junto ao executável **`CassinoSurvivals.exe`**.
4. Execute **`CassinoSurvivals.exe`**.
   - *Nota sobre o Windows SmartScreen:* por ser um executável independente sem certificado comercial, o Windows pode exibir *"O Windows protegeu o computador"*. Clique em **Mais informações → Executar assim mesmo**.

### Linux x64 *(download alternativo)*
1. Baixe **`CassinoSurvivals-Linux.zip`** no Itch.io.
2. Extraia todo o conteúdo mantendo a pasta **`data_CassinoSurvivals_linuxbsd_x86_64`** junto ao executável **`CassinoSurvivals.x86_64`**.
3. Execute **`./CassinoSurvivals.x86_64`** pelo terminal ou por duplo clique.
   - Se o gerenciador de arquivos remover a permissão de execução ao extrair, rode:
     ```bash
     chmod +x CassinoSurvivals.x86_64
     ./CassinoSurvivals.x86_64
     ```

---

## Controles

A mira é **automática** por padrão (a arma dispara no inimigo mais próximo com linha de tiro livre). Pressione **T** a qualquer momento para alternar entre mira automática e mira manual pelo mouse. O jogador carrega até **2 armas** simultaneamente.

| Tecla / Entrada | Ação |
|---|---|
| **WASD** / **Setas** | Mover pela arena |
| **Espaço** | Dash / rolamento (atravessa inimigos sem travar o movimento) |
| **Botão Esq. do Mouse** | Disparar *(quando em Mira Manual)* / navegar menus |
| **T** | Alternar Mira Automática / Mira Manual |
| **R** | Recarregar a arma manualmente |
| **1** / **2** / **Scroll do mouse** | Trocar entre os 2 slots de arma |
| **Z** / **X** / **C** | Usar bebida guardada no inventário tático (*Cura* / *Dano* / *Velocidade*) |
| **E** | Interagir com as estações na Sala de Descanso |
| **TAB** *(segurar)* | Ver o resumo completo da build atual |
| **ESC** | Pausar / fechar janelas / abrir Configurações (Volume, Tela Cheia, Tremida, Modo Dev) |

---

## Guia Rápido para Avaliadores e Testadores

Para avaliar rapidamente todas as funcionalidades sem depender de uma run completa:

1. **Fluxo de 1º acesso (Onboarding):** clique em **JOGAR** no Menu Principal para ver a **Cutscene de abertura**, passar pela **Fase 0 (Tutorial interativo)** e entrar na **Fase 1** → **Sala de Descanso**. Ao sair para o menu e voltar, o botão **CONTINUAR** valida o sistema de autosave/checkpoint.
2. **Testar inimigos, armas, passivas ou os 3 Chefes diretamente (Modo Sandbox):**
   - No Menu Principal, abra **Opções** (ou pressione **ESC** em jogo) e ative **Modo Desenvolvedor**.
   - Volte ao Menu Principal e clique em **Sandbox** *(oculto por padrão)*.
   - No painel do Sandbox é possível invocar qualquer inimigo (comum ou Dourado), enfrentar os **3 Chefes**, iniciar qualquer fase (**F1–F15**), equipar as 8 armas, testar passivas/bebidas, ligar **God Mode**, **pausar tudo (`[P]`)** ou pausar separadamente **Inimigos** e **Armas** e forçar **Trava de Fase / Fúria**.
3. **Almanaque, Loja Externa e Modo Hardcore:** acessíveis diretamente pelo Menu Principal.

> *Para reiniciar como 1º acesso (perfil limpo), apague a pasta de dados do jogo em `%APPDATA%\Godot\app_userdata\Cassino Survivals\` (Windows) ou `~/.local/share/godot/app_userdata/Cassino Survivals/` (Linux).*

---

## Sistemas de Gameplay

> **Nota:** os valores numéricos exatos de dano, HP, eficiência e escalas podem ser consultados em tempo real dentro do próprio jogo pelo **Almanaque do Cassino** (e no código em `resources/` e `scripts/`).

### Progressão: 3 Atos / 15 Fases

A campanha possui **15 fases** divididas em **3 Atos de 5 fases**. Ao concluir cada fase, o jogador entra na **Sala de Descanso** antes de avançar. As fases **5, 10 e 15** trazem confrontos contra os chefes de Ato.

| Ato | Tema | Fases | Chefe |
|:---:|---|:---:|---|
| 1 | **Salão das Fichas** | 1–5 | **A Rainha** (Fase 5) |
| 2 | **Mesa High Stakes** | 6–10 | **Rei Tigre** (Fase 10) |
| 3 | **Sala VIP** | 11–15 | **Máquina Caça-Níquel** (Fase 15) |

Os tipos de inimigos são desbloqueados em escada ao longo dos Atos. Após a Fase 14, um evento narrativo remove os caça-níqueis de armas e melhorias da Sala de Descanso antes do confronto final.

### Sala de Descanso

Entre combates, o jogador investe as **Fichas** conquistadas (vindas de inimigos Dourados, Chefes e marcos de pontuação) em **4 estações** usando **E**. O jogo pausa enquanto os modais estão abertos, e sair antes de confirmar o giro não cobra fichas.

| Estação | Custo Base | O que faz |
|---|:---:|---|
| **Balcão do Bar** | 1 ficha | Compra e guarda até 1 bebida de cada tipo (**Cura**, **Dano** ou **Velocidade**) no inventário tático (`[Z/X/C]`). |
| **Caça-níquel de Melhorias** | 1 ficha | Sorteia 3 rolos (*Quem · O quê · Quanto*) para Jogador, Arma Slot 1 ou Arma Slot 2 (removendo stats no teto). |
| **Caça-níquel de Armas** | 2 fichas | Sorteia 3 rolos entre as 8 armas (`1×/2×/3× Jackpot`), com prévia de evolução e herança parcial ao substituir arma. |
| **Mesa de Roleta** | 4 fichas | Sorteia **3 Passivas Únicas** sem repetição para você escolher 1 (máx. 1 por sala, até 4 por run). |

### Armas (8 armas, evolução até Nv 10)

Todas as armas evoluem até o **Nível 10 (Arma Dourada)**, ganhando mais dano, pente maior, recarga reduzida e marco permanente de cadência no Nível 5.

| Arma | Perfil |
|---|---|
| **Pistola** | Inicial equilibrada, ágil e com recarga muito rápida. |
| **Revólver** | Alto impacto em curto/médio alcance e recarga rápida. |
| **Escopeta** | Disparo em leque de curto alcance para controle de enxames. |
| **M4** | Automática precisa e constante com alta cadência. |
| **AK-47** | Automática pesada, leve dispersão e alto poder de parada. |
| **Machine Gun** | Cadência altíssima e pente gigante para supressão contínua; recarga longa. |
| **Rifle de Caça** | Precisão pesada de médio-longo alcance com perfuração nativa (atinge até 2 alvos). |
| **Sniper** | Dano altíssimo com perfuração nativa de 3 inimigos (atinge até 4 em linha — ou 5 com Calibre Pesado). |

### Bebidas e Passivas da Roleta

- **Bebidas (Bar com inventário `[Z/X/C]` e drops de combate):** **Cura** (recupera fração do HP máximo com teto), **Dano** (bônus temporário de dano + chance de crítico) e **Velocidade** (bônus temporário de movimento, cadência e redução de recarga). No Bar você guarda até 1 bebida de cada tipo para ativar em combate quando quiser; drops no chão são consumidos ao coletar. A eficiência escala com **Barman** (Loja Externa) e **Open Bar** (Roleta).
- **12 Passivas Únicas (Mesa de Roleta):** cada uma modifica uma regra central do combate durante toda a run.

<details>
<summary><strong>Ver lista completa das 12 Passivas Únicas</strong></summary>

| Passiva | Efeito |
|---|---|
| **Calibre Pesado** | Todas as armas ganham perfuração adicional. |
| **Efeito Dominó** | Inimigos abatidos por você explodem causando dano em área curta. |
| **Gelo no Copo** | Projéteis aplicam lentidão temporária nos inimigos atingidos. |
| **Mão Quente** | Projéteis aplicam queimadura acumulável ao longo do tempo. |
| **All-In** | Todos os disparos aplicam empurrão nos inimigos comuns. |
| **Saque Rápido** | A arma guardada recarrega automaticamente no coldre e trocar de arma concede bônus temporário de dano. |
| **Virar a Mesa** | Ao sofrer dano, libera um pulso que empurra inimigos próximos, destrói projéteis inimigos e dá invulnerabilidade extra. |
| **Blefe Perfeito** | Periodicamente, o dash ganha imunidade total e bônus temporário de velocidade ao atravessar ataques. |
| **Open Bar** | Amplia a eficiência das bebidas, dobra drops de bebida no chão e concede +1 bebida aleatória ao entrar em cada nova fase. |
| **Troco em Sangue** | Recupera HP periodicamente ao abater inimigos comuns e ao eliminar Dourados. |
| **777 Crítico** | Concede chance de acerto crítico com multiplicador de dano dobrado. |
| **Sangue Frio** | Quanto menor o HP atual, maior o bônus progressivo de cadência e movimento, além de reduzir dano recebido em HP crítico. |

</details>

### Inimigos e Chefes

Versões **Douradas (VIP)** de qualquer inimigo comum surgem como elites mais fortes e garantem drop de **Ficha** e dinheiro (**$**).

| Inimigo | Comportamento |
|---|---|
| **Ficha** | Enxame ágil; flanqueia o jogador em vez de marchar em linha reta. |
| **Fichona** | Tanque resistente que, ao morrer, se divide em Fichas comuns menores (*Troco*). |
| **Garrafa de Champanhe** | Corre até o jogador e explode após aviso visual, deixando uma poça ácida temporária. |
| **Carta de Espadas (♠)** | Trava mira com aviso em linha e executa investida rápida. |
| **Carta de Ouros (♦)** | Mantém média distância e dispara projéteis em linha com aviso prévio. |
| **Carta de Paus (♣)** | Tanque pesado resistente a empurrão; realiza investida telegrafada e esmagamento em área. |
| **Carta de Copas (♥)** | Mantém distância e invoca **Coraçõezinhos** que morrem junto com ela. |

**Chefes de Ato:** **A Rainha** (Fase 5 — leques de cartas, espirais e guarda), **Rei Tigre** (Fase 10 — saltos/impacto de cetro, investidas pesadas e decretos) e **Máquina Caça-Níquel** (Fase 15 — giros de rajadas, chuva explosiva, reforços e modo *Jackpot 777*). Todos possuem **armadura de teto de DPS**, **Trava de Fase** e estado de **Fúria**.

### Loja Externa e Almanaque do Cassino

- **Loja Externa:** o dinheiro (**$**) coletado nas partidas (incluindo *Cash Out* das fichas restantes, conversão de pontuação e bônus de `+30%` no Hardcore) é permanente e financia 5 upgrades de até 5 níveis: **Vigor** (HP máximo), **Arsenal** (dano), **Imortalidade** (revive 1× garantido com pulso limpa-projéteis e invulnerabilidade), **Barman** (eficiência das bebidas) e **Sorte** (melhora probabilidades nos caça-níqueis e chance de drops de cura/bebida no chão). Além disso, atingir marcos de pontuação durante a run concede **`+1 Ficha`** bônus.
- **Almanaque do Cassino:** enciclopédia com **7 abas** (Inimigos & Bosses, Armas, Passivas, Bebidas, Loja Externa, Estações e Combos de melhoria — **79 itens** no total), palco de demonstração animado em tempo real e recompensas em **$** por descoberta.

---

## Modos de Jogo e Persistência

- **Tutorial (Fase 0):** missão guiada interativa (combate, fichas, Bar, uso de bebida `[Z/X/C]`, Caça-níquel de Armas e Roleta) executada no 1º acesso e rejogável pelo menu; isolada de `$`, checkpoints e Almanaque.
- **Modo Normal:** campanha completa de 15 fases com Loja Externa ativa e progresso persistente.
- **Modo Hardcore:** desafio raiz sem upgrades da Loja Externa (status base, Sorte travada no Nv 0, sem Imortalidade), entrada direta na Fase 1 e bônus de **`+30% $`** ao final da run.
- **Modo Sandbox:** ambiente de testes isolado da campanha, liberado ativando **Modo Desenvolvedor** nas Opções.
- **Autosave (`CONTINUAR`):** salvo automaticamente ao entrar em cada fase e ao usar estações da Sala de Descanso.

---

## Desenvolvimento (Código-Fonte e Builds)

### Requisitos para rodar pelo código-fonte
- **Godot 4.7.2 — versão .NET/Mono** *(não a versão padrão)*
- **.NET SDK 10.0**
- *(Para gerar builds)* **Export Templates `4.7.2.stable.mono`** instalados no Godot

### Executar pelo Editor ou CLI
```bash
# 1. Reimportar assets (recomendado após git pull)
godot --headless --path . --import

# 2. Compilar C# e abrir o jogo
dotnet build
godot --path .

# 3. Rodar validação automatizada headless (saída esperada: selfcheck OK)
godot --headless --path . -- --selfcheck
```

### Gerar os pacotes `.zip` (Windows e Linux)
Os scripts abaixo compilam em Release, exportam builds *self-contained*, validam com `--selfcheck` e geram `CassinoSurvivals-Windows.zip` e `CassinoSurvivals-Linux.zip` na pasta `builds/`:

```bash
# Windows
scripts\Tools\build_playtest.bat

# Linux
./scripts/Tools/build_playtest.sh
```

---

## Ficha Técnica e Estrutura

| Item | Valor |
|---|---|
| Engine | Godot 4.7.2 (Mono / .NET) |
| Linguagem | C# (.NET 10.0) |
| Renderer | `gl_compatibility` (OpenGL 3.3 + fallback ANGLE no Windows) |
| Resolução base | 1920×1080 (`canvas_items`, meta 60 FPS) |
| Cena inicial | `scenes/MainMenu.tscn` |

```text
autoloads/     Singletons globais (GameManager, AudioManager, PauseMenu)
scenes/        Cenas principais e arenas dos 3 Atos, Boss, Sala de Descanso e Tutorial
scripts/       Código-fonte C# (Player, Weapons, Enemies, Casino, Level, Meta, UI e Tools)
resources/     Dados .tres das 8 armas, inimigos e chefes
assets/        Sprites, molduras, tilesets, cutscene, SFX e músicas
docs/          Especificações e planos de design
```

---

## Arte e Assets

- **Arte e áudio próprios da equipe:**
  - **Inimigos e Chefes:** spritesheets e animações das 4 Cartas de Naipe (Espadas, Ouros, Paus, Copas e Coraçõezinhos) e dos 3 Chefes (**A Rainha**, **Rei Tigre** e **Máquina Caça-Níquel**), incluindo ataques especiais, projéteis e invocações.
  - **Bebidas e combate:** sprites e animações de todas as bebidas (Cura, Dano e Velocidade), além dos sprites das balas e splash de tiro das armas.
  - **Interface, drops e narrativa:** 60 molduras de UI (8 armas, 3 bebidas, 25 níveis da Loja Externa, 12 passivas da Roleta e elementos dos caça-níqueis), barras de vida customizadas (jogador e chefes), drops de Ficha Dourada e Pontos Azul, cutscene de abertura em quadrinhos (3 páginas) e identidade visual neon.
  - **Áudio:** trilhas musicais (tema principal, tema de chefe e trilha dedicada da Rainha) e efeitos sonoros de armas, combate, bebidas, estações, telégrafos, chefes e transições produzidos pela equipe.
- **Assets de terceiros utilizados:**
  - [*Dicehead and Casino Asset Pack*](https://hungrygator.itch.io/dicehead-and-casino-asset-pack) (**HungryGator**, itch.io) — protagonista (*Dicehead*), Ficha, Fichona, Garrafa de Champanhe e mobílias/ambiente base.
  - [*2D Top-Down Pixel Art Tileset: Casino*](https://gamebetweenthelines.itch.io/2d-top-down-pixel-art-tileset-casino) (**Jephed / Game Between The Lines**, itch.io) — tileset do cassino, portas/caça-níqueis/luzes animadas e base da paleta vibrante utilizada no design dos mapas.
  - [*Pixelart Guns* (`GunsAssetPack`)](https://scrython.itch.io/pixelart-guns) (**Scrython**, itch.io) — sprites base das 8 armas e folhas de disparo.

---

## Equipe

| Integrante | Função | Colaboração |
|---|---|---|
| **Enzo Wanderley Tomazoni** ([@Enzuuuuu](https://github.com/Enzuuuuu)) | Arte e Animação | Arte e animação dos Naipes, Chefes e Bebidas · Balas e splash de tiro · Design visual dos mapas |
| **Gabriel Claudino Pimentel** ([@gabrielclaudinop](https://github.com/gabrielclaudinop)) | Programação e Produção | Bestiário e sistema de armas · 12 Passivas · Tutorial e Almanaque · Modo Sandbox · Builds, README e gestão |
| **José Carlos Abreu Júnior** ([@Jose-Carlos-Abreu](https://github.com/Jose-Carlos-Abreu)) | Programação | Movimentação e armas orbitantes · Modo Hardcore · Autosave/Checkpoint · Game feel · Estabilidade e testes |
| **José Henrique Costa Santos** ([@jhenriquecs](https://github.com/jhenriquecs)) | Programação | Campanha (15 fases) e hordas · HUD e Loja Externa · Estações do cassino · IA de Naipes/Chefes · Cutscene |
| **Lemuel Duarte Pinheiro** ([@lduarte-dev](https://github.com/lduarte-dev)) | Design de Níveis | Game design · Level design das arenas · Molduras, barras de HP e drops · Playtest · Balanceamento final |
| **Matheus de Paiva Fernandes Diniz** ([@mattheuspaivadini](https://github.com/mattheuspaivadini)) | Áudio | Protótipo inicial · Migração para Godot · Áudio, trilhas e SFX · Coordenação do repositório |
