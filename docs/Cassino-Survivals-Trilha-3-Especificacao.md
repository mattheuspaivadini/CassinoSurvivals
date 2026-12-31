# Cassino Survivals (Trilha 3 — Especificação de Expansão & Roadmap)

Documento oficial de planejamento e alinhamento de escopo para os próximos checkpoints de desenvolvimento (**Programação**, **Level Design**, **Arte**, **Áudio** e **QA**). Esta especificação consolida a próxima grande evolução do **Cassino Survivals**, abrindo com o **Roadmap de Checkpoints** e detalhando cada entrega na **ordem exata em que aparece no cronograma**, com isolamento estrito por Checkpoint e áudio distribuído em cada etapa.

---

## 1. Roadmap de Checkpoints (Cronograma Geral de Produção)

Divisão em **3 Checkpoints paralelos (Checkpoints 7, 8 e 9)** para otimizar o trabalho simultâneo de **QA/Bugfix**, **Level Design**, **Programação**, **Arte** e **Áudio**. Cada seção cita apenas os recursos que chegam naquele Checkpoint.

| Checkpoint | Foco Principal | Correções / QA & Level Design | Programação | Arte | Áudio |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Checkpoint 7** *(Seções 2–6)* | Correções, Colisões, 5 Armas Novas, Roleta Livre & Evoluções | Triagem de bugs pós-playtest; validação do nerf de `CartaCopas` / `Coracaozinho`, enxugamento do `HUD` e curva `ScoreChipMilestones`; auditoria de colisões em `Fase1.tscn`, `ArenaAto2.tscn`, `ArenaAto3.tscn` e `ArenaBoss.tscn` (dados sem colisão, sombra só em sólidos, hitbox nos pés); limpeza de `Tigrinho`; Hazards dos 3 Atos; **atualização do `Tutorial.tscn` / `TutorialController.cs`** (Reroll, Reciclar Giro, substituição na Roleta, Evoluções e leitura de Colisão/Hazards). | Correção de `CopasBrain` / `Coracaozinho.tres`, limpeza do `HUD.cs` e recalibração de `ScoreChipMilestones` (8 marcos + extensão exponencial pós-campanha); `WeaponBehavior` (`ExplosiveLob`, `Mine` de proximidade, `HazardLob`, `Boomerang`, `MeleeArc` respeitando Colisão Única); Peso `2,2×`, *Reciclar Giro*, Reroll `+1` Ficha, Piso por Ato e Herança `70%`; **Roleta com giros ilimitados e substituição livre** (`4` slots); **13 Evoluções** registradas na aba **Evoluções** do Almanaque. | Sprites da Bomba de Pavio, Ficha-Mina, Coquetel (+ poça verde-esmeralda/ciano), Bolsa VIP, Cassetete Tático e visuais das 13 formas evoluídas. | Preencher `3` slots vazios (`BossSpawn`, `GameOver`, `Victory`); trilha calma *Jazz/Lounge* (Menu + Sala de Descanso) + `PlayLoungeMusic()`; **trilha própria do Rei Tigre** + **revisão/polimento da trilha da Rainha (`queen_music.mp3`)** + início de `PlayBossMusic(BossKind)`; SFX das **5 armas novas**, **13 Evoluções**, **Reroll (`+1` Ficha)**, **Reciclar Giro** e Hazards dos Atos. |
| **Checkpoint 8** *(Seções 7–9)* | Personagens, Nova Loja, Conquistas & Lore | Redação dos 16 capítulos de Lore (4 × 4 personagens); calibração da nova economia em `$` da Loja de Personagens; validação e testes das **21 Conquistas do Checkpoint 8**; **onboarding no Tutorial/Loja** (Loja de Personagens, liberação da arma no pool e Almanaque/Conquistas). | `CharacterData` (frames configuráveis); refatoração de `MetaProgress` e `ShopPanel` para **Loja de Personagens em 2 Camadas**; remoção completa do antigo upgrade global `Barman`; arma do personagem passa a entrar no pool global do Caça-Níquel ao desbloquear o personagem; sistema de **Conquistas**, Vouchers e abas **Conquistas** e **Personagens & Lore** no `CodexUI`. | Novo **Quadrinho Inicial Único** (salão cheio + momento da sirene); spritesheets (`Idle`, `Walk`, `Roll`) de Barman, Patricinha *(Valentina)* e Segurança; molduras das Conquistas e da Loja. | Trilha/atmosfera curta do **Quadrinho Inicial Único** (ambiente de cassino + alavanca/moeda + **sirene de transformação**); SFX do **Escudo do Segurança** e **Loja de Personagens**; jingle de **Conquista Desbloqueada** e resgate de **Voucher / Lore**. |
| **Checkpoint 9** *(Seções 10–14)* | Sala de Desafio, Mesa Clandestina, Arenas de Boss, Infinito, Perfil & Ranking | Construção das cenas da **Sala de Desafio** e **Sala VIP Clandestina**; definição e montagem das **4 Arenas Dedicadas de Boss** (layout visual final definido pelo **Enzo**); validação das **6 Conquistas do Checkpoint 9**; **etapas no `Tutorial.tscn` / `TutorialController.cs`** (Porta Vermelha / Sala de Desafio, Mesa Clandestina, Sinergias de Passivas, Modo Infinito/Overclock e *Streak*). | **Porta Vermelha**, **Roleta de Risco**, **Mesa Clandestina** (`5` Passivas Clandestinas + **5 Sinergias de Passivas**); Roleta expandida (`4 → 5` slots no Infinito); escala `stage > 15`, **Regras da Casa** pós-boss, **Overclock com memória**, **O Coringa**, **A Roleta Viva**, **Boss Tiers** e **Mesa Cheia**; **Perfil (Nickname/UUID)** + **Títulos nas Conquistas**, **Multiplicador de *Streak*** (com bônus nos Holofotes VIP do Ato 3) e **Ranking Supabase** com fallback offline. | Visual da **Porta Vermelha**, **Mesa Clandestina** e **Roleta de Risco**; sprites e animações dos 2 novos Bosses (**O Coringa** e **A Roleta Viva**); arte das **4 Arenas de Boss** (Enzo); interface de Perfil, Títulos e Ranking. | Trilhas da **Sala de Desafio / Sala VIP Clandestina** e dos chefes (**Máquina Caça-Níquel**, **O Coringa**, **A Roleta Viva**); SFX de Porta Vermelha, Roleta de Risco, Mesa Clandestina, Sinergias de Passivas, pilares racháveis, novos chefes, Overclock, *Streak*, Mesa Cheia e Novo Recorde; completar `PlayBossMusic(BossKind)` / `PlayActMusic(int)` + **Áudio Dinâmico** (*Low-Pass* + intensidade em Fúria/*Streak*). |

**Diretriz Obrigatória de Tutorial (`scenes/levels/Tutorial.tscn` / `TutorialController.cs`):** Toda mecânica nova que o jogador precisa aprender para jogar bem — como **Reroll (`+1` Ficha)**, **Reciclar Giro**, **substituição livre de passivas**, **Evoluções de Armas**, **Salas Vermelhas / Roleta de Risco**, **troca de HP Máximo na Mesa Clandestina**, **Sinergias de Passivas**, **Modo Infinito / Overclock** e ***Streak*** — **deve ser incluída no Tutorial no mesmo Checkpoint em que entra no jogo**.

---

## 2. [Checkpoint 7] Correções de Bug, Playtest & Marcos de Pontos → Fichas

Antes da entrada das expansões maiores, o Checkpoint 7 resolve os atritos reais identificados nos testes da entrega anterior e organiza o terreno do jogo base.

### Problemas Identificados e Soluções Planejadas

| Item / Origem | Problema Reportado nos Playtests | Solução Técnica & Design na Trilha 3 |
| :--- | :--- | :--- |
| **Colisão e Leitura Visual (`Fase1.tscn`, `ArenaBoss.tscn` e demais atos)** | Pequenos dados no chão (`P1..P4` / `Shadow_Dice*`) tinham colisão `solid` travando o jogador e balas, enquanto plantas grandes e cadeiras em `Decor` eram atravessáveis. | Remover colisão `solid` de todos os objetos de chão; padronizar que apenas móveis altos e estruturais bloqueiam movimento e ataques, com sombra forte e hitbox generosa (`75%–80%` na base). Plantas e banquetas saem do centro jogável ou viram sólidos encostados em paredes. |
| **Progressão Difícil das Armas (`WeaponSlotRoll`)** | Poucas Fichas somadas ao sorteio uniforme no Caça-Níquel dificultavam evoluir armas até níveis relevantes antes dos chefes. | Peso **`2,2×`** para armas já equipadas nos Slots 1 e 2; botão **Reciclar Giro (`+1` Nível)**; **Reroll por `1` Ficha**; **Piso Mínimo de Nível por Ato** e **Herança de `70%`** na troca. |
| **Marcos de Pontos → Fichas (`GameManager.ScoreChipMilestones`)** | Array fixo curto (`2.500`, `6.000`, `12.000`, `20.000`): marcos espaçados nos Atos 1–2 e o sistema acaba na Fase 10 (Rei Tigre), deixando o Ato 3 inteiro (e qualquer extensão pós-campanha) sem nenhum marco de Ficha. | Rebalancear para `8` marcos progressivos cobrindo os 3 Atos da Campanha (`1.500` até `43.000` pts) + fórmula exponencial suave acima de `43.000` pts (intervalo cresce `×1,25` a cada marco, arredondado em múltiplos de `500`), sempre calculado sobre `ScoreBase`. |
| **Carta de Copas Muito Forte (`CopasBrain` / `Coracaozinho.tres`)** | No código real, cada Carta de Copas invoca `5` coraçõezinhos a cada `4,5s` (máx. `10` por carta, ignorando `MaxAlive`), com coraçõezinhos velozes (`MoveSpeed = 4.6`) e `12 HP` base (~`29 HP` no Ato 3) — inundando a arena com 2–3 Cartas vivas. | Reduzir `SummonBatch` de `5` para **`3`** (alinhando ao design original); reduzir `MaxHearts` por carta de `10` para **`5`** + adicionar **teto global de `10` coraçõezinhos vivos na arena**; aumentar `SummonInterval` para **`6,0s`** (`SummonWarnTime = 0,7s`); ajustar `Coracaozinho` para `MaxHp = 8` e `MoveSpeed = 4,0`. |
| **HUD Visualmente Poluído (`HUD.cs`)** | `3` painéis largos no topo cobrem ~`90%` da largura da tela, somados à caixa fixa de atalhos (`weaponsText`), botão do Almanaque durante combate, badge de Dash redundante (já existe barra sob os pés do jogador) e coluna vertical de passivas na borda direita. | Enxugar o HUD de combate: remover a caixa fixa de atalhos (manter só micro-indicador `AUTO/MANUAL` junto às armas); exibir botão do Almanaque apenas na **Sala de Descanso / Pausa**; remover o badge redundante de Dash; compactar topo direito em ícones+números (`Ficha`, `$`, `Pontos` com barrinha fina de marco) e agrupar Passivas como ícones pequenos em fileira compacta (detalhes completos no `[TAB]`). |
| **Limpeza de Legado de Chefes (`Tigrinho.tres` / `TigrinhoBrain`)** | Referências antigas a `Tigrinho` (protótipo inicial do Rei Tigre) ainda existem nos arquivos e cenas de fallback. | Padronizar tudo para `ReiDePaus` / **Rei Tigre** e remover referências residuais do protótipo antigo em código, cenas e recursos. |
| **Triagem Pós-Playtest em Grupo** | Novos testes em andamento com avaliadores externos podem revelar bugs pontuais de física, UI ou travas de fase. | Reservar os primeiros dias do **Checkpoint 7** para triagem e correção imediata da lista consolidada de bugs pós-playtest antes de abrir novas features. |

### Nova Curva de Marcos de Pontos → Fichas

Para corrigir o teto atual de `20.000` pontos (atingido já no Rei Tigre na Fase 10) e manter os marcos relevantes em toda a campanha e além dela:

- **Campanha (Fases 1–15 — `8` marcos cobrindo os 3 Atos):** **Ato 1:** `1.500` · `3.500` · `6.500`; **Ato 2:** `10.500` · `16.000` · `23.000`; **Ato 3:** `32.000` · `43.000`.
- **Extensão pós-campanha (acima de `43.000` pts — Escala Exponencial Suave):** O intervalo entre marcos cresce `×1,25` a cada novo marco (arredondado para múltiplos de `500`: `57.000`, `74.500`, `96.500`, `124.000`...), mantendo o sistema funcional sem inundar a economia de Fichas.
- **Regra de Justiça no Hardcore:** Os marcos sempre consultam o `ScoreBase`, evitando que o Hardcore gere fichas extras antes do Normal.

---

## 3. [Checkpoint 7] Level Design: Padronização de Colisão & Hazards por Ato

### 1. Diretriz Definitiva de Colisão e Leitura Visual

1. **Separação Estrita:** Apenas móveis grandes e estruturais (**Paredes, Pilares, Mesas de Poker/Roleta, Balcões e Caça-níqueis**) pertencem ao grupo `"solid"`. Pequenos dados no chão, fichas decorativas, cartas e tapetes pertencem apenas a `Floor` (sem colisão). Plantas grandes ou banquetas saem do centro jogável ou viram sólidos encostados em paredes.
2. **Sinalização Única por Sombra & Y-Sort:** Apenas objetos sólidos projetam sombra escura no piso e possuem base contrastada + Y-Sort (o jogador passa atrás do topo do móvel e na frente da base).
3. **Hitbox Generosa nos Pés:** A `CollisionShape2D` cobre `75%–80%` da base do móvel (nunca as quinas superiores do sprite), garantindo deslizamento fluido sem prender o jogador.

### 2. Elementos Interativos / Hazards por Ato (Arenas Normais)

- **Ato 1 — Salão das Fichas (`Caça-Níqueis Instáveis`):** `2` máquinas laterais sólidas que explodem (`Raio 3.2u`, `120` dano nos inimigos) após sofrerem `40` de dano do jogador — uso único por fase.
- **Ato 2 — Mesa High Stakes (`Zonas de Roleta no Piso`):** `2` círculos no chão alternam a cada `12s` entre **Dourado** (`+20%` dano e `+25%` pontos dentro da zona) e **Inativo** (aviso de `2s`).
- **Ato 3 — Sala VIP (`Holofotes VIP`):** `2` holofotes circulares móveis concedem **`+50%` pontos** ao abater inimigos sob a luz (inimigos iluminados ficam `+15%` mais rápidos).

---

## 4. [Checkpoint 7] Novos Arquétipos de Armas (`WeaponBehavior`), Caça-Níquel & Roleta Livre

Para diferenciar o combate além das 8 armas balísticas atuais, `WeaponData` recebe o campo `WeaponBehavior`, adicionando **5 armas inéditas** com mecânicas distintas. No Checkpoint 7, todas as 5 armas entram diretamente no **pool geral do Caça-Níquel** para teste imediato de gameplay e balanceamento.

**Regra Crítica de Colisão Única:** Todos os novos comportamentos respeitam estritamente os obstáculos sólidos do mapa. Nenhuma arma atravessa ou passa por cima de mesas, pilares ou paredes.

### Catálogo das 5 Armas Novas

| Arma | `WeaponBehavior` | Dano Base | Pente / Cargas | Cadência / Recarga | Alcance |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Bomba de Pavio** | `ExplosiveLob` | `85` (área `2.4u`) | `1` carga | `0.50s` / `2.40s` | `8.5u` |
| **Ficha-Mina** | `Mine` | `52` (área `2.2u` + lentidão `1.0s`) | `3` cargas | `0.90s` / `2.50s` | Arremesso curto `3.5u` |
| **Coquetel Molotov** | `HazardLob` | `14` impacto + `18 DPS` poça (`3.5s` + `1.0s` residual) | `2` garrafas | `0.70s` / `2.10s` | `8.0u` |
| **Bolsa VIP** | `Boomerang` | `22` ida + `22` volta | `1` em voo | Cooldown mín. `1.05s` (retorno + `0.35s`) | `9.5u` |
| **Cassetete Tático** | `MeleeArc` | `29` (arco `115°→151°`) | `4` golpes (Fôlego) | `0.48s` / `1.25s` | `3.1u→3.82u` |

### Detalhamento Mecânico e Travas de Balanceamento

1. **Bomba de Pavio (`ExplosiveLob`):** Arremessada em trajetória reta na direção da mira (`~11u/s`). Detona imediatamente ao colidir com inimigo, **ao bater em qualquer obstáculo sólido/parede** ou ao atingir `8.5u`. Causa explosão limpa instantânea (`Raio 2.4u`, sem deixar fogo nem poça no chão — `35,4 DPS` em `1` alvo / `106,2 DPS` em `3` alvos). Mira automática exige `ShotClear` livre. Melhorias de *Balas no Pente* adicionam `+1` carga extra a cada `+25%` acumulados (teto de `3` cargas).
2. **Ficha-Mina (`Mine` — Mina de Proximidade):** Arremessada com **alcance curto até `3.5u`** na direção da mira (parando imediatamente em qualquer obstáculo sólido pela Colisão Única), permitindo plantar armadilhas à frente de inimigos ou Bosses. Funciona como **mina de proximidade pura**: arma em `0.35s` e permanece armada no chão **sem temporizador de autodetonação**, detonando apenas quando um inimigo entra no raio de gatilho (`1.1u` gatilho / `2.2u` explosão) ou quando é substituída pela 7ª mina. Causa `52` de dano (`36,3 DPS` em `1` alvo / `108,8 DPS` em `3` alvos) e aplica **lentidão de `1.0s` (`-25%` velocidade)** nos inimigos atingidos. A explosão checa `ShotClear` contra sólidos (não atravessa paredes). Mira automática planta sempre que houver inimigo vivo e nenhuma outra mina num raio de `1.2u`. **Trava Anti-Quebra:** Máximo de **`6` minas simultâneas** no chão (plantar a 7ª detona a mais antiga), impedindo empilhar dezenas de minas antes do Boss nascer.
3. **Coquetel Molotov (`HazardLob`):** Garrafa arremessada em linha reta que quebra no impacto com inimigo, **obstáculo sólido/parede** ou fim dos `8.0u`. Causa `14` de impacto e cria uma **Poça Aliada** verde-esmeralda/ciano (`Raio 2.0u`, `3.5s`, `18 DPS` em ticks de `0.4s` — cor distinta das poças vermelhas/douradas dos inimigos; `28,0 DPS` em `1` alvo / `74,0 DPS` em `3` alvos). Quem sai da poça continua sofrendo **`1.0s` de dano residual**, garantindo utilidade contra inimigos rápidos e chefes móveis. **Trava Anti-Quebra:** Poças sobrepostas **não somam DPS** no mesmo inimigo, apenas renovam a duração.
4. **Bolsa VIP (`Boomerang`):** Voa até `9.5u` perfurando inimigos na ida (`22` dano) e retorna até o jogador acertando novamente na volta (`22` dano — `31,4 DPS` em `1` alvo / `94,2 DPS` em `3` alvos). Ao atingir **qualquer obstáculo sólido/parede**, inverte imediatamente o vetor e volta para a mão. Apenas `1` bolsa em voo por vez (`timeout` de retorno seguro de `1.6s`), com **cooldown mínimo fixo de `1.05s`** entre arremessos mesmo ao quicar perto de paredes (eliminando exploit de spam na parede). Melhorias de *Balas no Pente* convertem-se em **`+10%` de velocidade de voo e alcance**.
5. **Cassetete Tático (`MeleeArc`):** Golpe em cone frontal (base `115°`, `3.1u`, dano base `29` — `43,1 DPS` em `1` alvo / `129,4 DPS` em `3` alvos, ~`12%` acima da Pistola para compensar o risco corpo a corpo). Atinge todos os inimigos na área com `ShotClear` livre (nunca atravessa mesas/pilares) e aplica **empurrão firme** (permitindo afastar Garrafas de Champanhe antes da explosão). **Sistema de Fôlego / Combo:** Os `4` golpes representam o fôlego do combo antes da pausa de `1.25s`; *Balas no Pente* (nível + Caça-Níquel) aumenta os golpes no combo (`4 → 5 → 6 → 8+`), *Vel. de Recarga* reduz a pausa e o HUD exibe `FÔLEGO: 4/4`. **Crescimento Exclusivo por Nível (Nv 1 → Nv 10):** Ganha **`+0.08u` de alcance por nível** (chegando a **`3.82u`** no Nv 10) e **`+4°` de abertura de arco por nível** (chegando a **`151°`** no Nv 10). **Diferencial Defensivo:** Corta/destrói projéteis inimigos dentro do arco no momento do golpe, com cooldown interno de `0.45s` na função corta-bala.

### Revisão do Caça-Níquel de Armas & Sistema de Reroll (`+1` Ficha)

- **Peso Inteligente (`2,2×`):** Em `WeaponSlotRoll`, as armas equipadas nos Slots 1 e 2 recebem `2,2×` de peso no sorteio.
- **Botão "Reciclar Giro (+1 Nível)":** Caso nenhuma das 3 armas sorteadas interesse, além de descartar, o jogador pode converter o giro em **`+1` Nível** garantido numa das armas já equipadas.
- **Reroll na Mesa de Roleta (`4` Fichas + `1` Ficha/Reroll):** Antes de confirmar, paga **`+1` Ficha** para sortear `3` novas passivas (excluindo as `3` descartadas naquele giro enquanto houver pool; limite de **`2` rerolls por visita**). Por `5` Fichas totais, salva a build em vez de forçar uma passiva ruim.
- **Reroll no Caça-Níquel de Armas (`2` Fichas + `1` Ficha/Reroll):** Coexiste com o *Reciclar Giro* para quem prefere tentar outra arma específica ou buscar Tier `2× / 3×`. *(Balcão do Bar e Melhorias já custam `1` Ficha por uso.)*

### Novas Regras da Mesa de Roleta (Sala de Descanso)

- **Giros Ilimitados por Sala:** Remove a trava de `1` uso por Sala de Descanso já no Checkpoint 7 — enquanto tiver Fichas, o jogador pode girar a Roleta quantas vezes quiser na mesma visita para montar builds focadas em passivas.
- **Substituição Livre de Passivas:** A Campanha mantém o limite de **`4` Passivas equipadas**. Porém, mesmo com os 4 slots cheios, o jogador continua podendo girar a Roleta e escolher **substituir uma passiva existente** pela nova oferta (ou cancelar), permitindo ajustar a build no meio da partida.

### Piso Mínimo de Nível por Ato & Herança de `70%`

O objetivo dessas regras é simples: garantir que pegar ou trocar uma arma mais tarde na campanha **não obrigue o jogador a recomeçar do Nv 1**, mas também impedir o abuso de "upar uma arma fácil no começo e trocar com 100% do nível".

1. **Quando você pega uma ARMA NOVA (tem slot livre):** Ela nunca entra abaixo do **Piso do Ato atual**: **Ato 1 (F1–F5) = Nv 1** · **Ato 2 (F6–F10) = Nv 2** · **Ato 3 (F11–F15) = Nv 3**. Se a roleta vier em **`2×`**, soma **`+1`** nível; se vier em **`3×`**, soma **`+2`** níveis.
2. **Quando você rola uma ARMA QUE JÁ ESTÁ EQUIPADA:** O Piso não altera nada — ela simplesmente soma **`+1 / +2 / +3` níveis** normalmente até o teto de **Nv 10**.
3. **Quando você TROCA uma arma equipada (slots cheios):** O jogo calcula **duas coisas** e fica sempre com o **maior valor** (máximo Nv 10):
   - **Opção A (Piso do Ato):** `PisoDoAto + (tier - 1)`
   - **Opção B (Herança de `70%`):** `Ceil(NívelAntigo × 0,70) + (tier - 1)`

| Situação (Exemplos Práticos) | Cálculo | Nível que a Nova Arma Entra |
| :--- | :--- | :--- |
| Slot livre no **Ato 3**, saiu Sniper **`1×`** | Piso do Ato 3 (`3`) + `0` | **Nv 3** |
| Slot livre no **Ato 3**, saiu Sniper **`3×`** | Piso do Ato 3 (`3`) + `2` | **Nv 5** |
| Trocar **Pistola Nv 4** no **Ato 3** por Sniper **`1×`** | `70%` de 4 = `3` (empata com Piso `3`) + `0` | **Nv 3** |
| Trocar **Pistola Nv 10** no **Ato 3** por Sniper **`1× / 2× / 3×`** | `70%` de 10 = `7` (maior que Piso `3`) + `0 / 1 / 2` | **Nv 7** (`1×`) · **Nv 8** (`2×`) · **Nv 9** (`3×`) |

---

## 5. [Checkpoint 7] Evoluções de Armas (13 Evoluções) & Registro no Almanaque

### Regras de Desbloqueio, Permanência, Troca e Almanaque

Ao atingir **Nv 5 (ou superior)** em uma arma equipada enquanto possui a **Passiva correspondente**, a arma se transforma automaticamente em uma **Forma Evoluída** com mudança mecânica real.

- **Selo Visual na Sala de Descanso:** Na **Mesa de Roleta**, passivas que evoluem uma arma equipada exibem o selo **`EVOLUI: [Nome da Arma]`**; no **Caça-Níquel de Armas**, armas compatíveis com uma passiva já obtida exibem **`SINERGIA ATIVA`**.
- **Peso Suave na Roleta:** Passivas que fecham evolução com armas equipadas recebem **`+25%`** de peso relativo no sorteio da Roleta.
- **Permanência na Arma Equipada:** Uma vez que a arma equipada evolui no Nv 5+, a Evolução fica **permanente naquela instância na sua mão** — o jogador pode substituir a passiva na Roleta mais tarde sem perder a evolução da arma que está carregando.
- **Troca de Arma:** A evolução pertence à arma equipada, não à run inteira. Se o jogador descartar uma arma evoluída (ex.: Escopeta por Sniper) e comprar outra Escopeta fases depois, ela só evolui novamente se o jogador **ainda possuir a passiva correspondente** (*Efeito Dominó*) e estiver no **Nv 5+**.
- **Registro no Almanaque (`CodexCatalog` / `CodexProgress`):** Todas as **13 Evoluções** devem ser adicionadas em uma nova aba **Evoluções** (posicionada logo após **Passivas**) dentro do Almanaque. Cada entrada começa oculta como `???` e é desbloqueada automaticamente na primeira vez que o jogador ativa aquela evolução em partida válida (bloqueado no Sandbox e Tutorial), revelando a receita (`Arma Base + Passiva`), o efeito mecânico e concedendo recompensa inicial de `20 $` seguindo o padrão atual do Almanaque.

### Catálogo Completo das 13 Evoluções

| Arma Base | Passiva Requerida | Forma Evoluída | Efeito Mecânico Detalhado | Trava Anti-Quebra (Balanceamento) |
| :--- | :--- | :--- | :--- | :--- |
| **Pistola** | *Saque Rápido* | **Pistolas Gêmeas** | Dispara `2` projéteis paralelos por tiro e ganha `-15%` no tempo de recarga. | Cada projétil causa `65%` do dano (`130%` total, nunca `200%`). |
| **Revólver High Roller** | *777 Crítico* | **Tambor da Fortuna** | Acertos Críticos ricocheteiam automaticamente para outro inimigo em até `5.0u` (com `ShotClear` livre). | O ricochete causa `75%` do dano e ocorre no máximo `1×` por bala. |
| **Escopeta Royal Flush** | *Efeito Dominó* | **Cano Duplo** | Além dos 6 chumbos, gera uma **onda explosiva frontal** em cone (`4.5u`) causando `35%` do dano total em área. | Dispara `1` única onda por tiro (nunca 6 explosões separadas por chumbo). |
| **M4 Tática** | *Mão Quente* | **Rajada de Fogo** | Cada `4º` disparo que acerta um alvo em chamas detona a queimadura restante instantaneamente em área curta (`1.6u`). | Exige `4` acertos entre detonações. |
| **AK-47 Cassino** | *All-In* | **Tiro Pesado** | Projéteis maiores ganham `+1` de perfuração nativa e `+40%` de força de empurrão. | Respeita o cooldown de empurrão de `0.25s` por inimigo. |
| **Machine Gun** | *Gelo no Copo* | **Criometralhadora** | Acumula *Carga Glacial*; ao atingir **`7` acertos** no mesmo inimigo comum, congela o alvo por `1.0s`. | Imunidade pós-congelamento de `3.0s`; Bosses nunca congelam (`-20%` lentidão reforçada). |
| **Rifle de Caça** | *Sangue Frio* | **Bala Marcada** | O 1º acerto aplica a marca **Alvo da Casa** por `4.0s`; todo dano recebido pelo alvo marcado ganha `+20%` bônus. | Apenas `1` marca ativa por inimigo (sem empilhamento). |
| **Sniper VIP** | *Calibre Pesado* | **Mira Laser** | O tiro vira um **feixe instantâneo** que atravessa todos os inimigos em linha até o primeiro obstáculo sólido. | Decaimento de `-15%` de dano por alvo atravessado (piso `40%`), mantendo recarga lenta. |
| **Bomba de Pavio** | *Efeito Dominó* | **Granada** | Ao detonar, ejeta `3` mini-bombas num raio de `1.8u` que explodem `0.45s` depois. | Cada mini-bomba causa `30%` do dano e respeita Colisão Única. |
| **Ficha-Mina** | *Virar a Mesa* | **Mina Magnética** | Enquanto está armada no chão, um **ímã automático contínuo** puxa inimigos comuns num raio de `3.0u` em direção ao centro até atingirem o gatilho de proximidade (`1.1u`) e detonarem. | Bosses e Cartas de Paus são imunes ao puxão; respeita Colisão Única e mantém limite de `6` minas. |
| **Coquetel Molotov** | *Open Bar* | **Drink da Casa** | Poça expande para `2.8u`, dura `5.0s` (+ `1.0s` residual), ganha **`+25%` DPS (`22,5 DPS`)** e aplica `-20%` lentidão nos inimigos. Pisar na própria poça dá **`+15%` velocidade** ao jogador (`1.0s` ao sair), e abates dentro da poça têm `+5%` chance de dropar bebida. | Poças sobrepostas não somam DPS entre si; teto de `1` drop extra de bebida a cada `8s`. |
| **Bolsa VIP** | *Blefe Perfeito* | **Bolsa Giratória** | No ponto máximo (ou ao bater em parede), gira estacionária por `0.7s` acertando inimigos em `1.8u` antes de retornar. | Tick de dano no giro limitado a `1` acerto a cada `0.25s` (`55%` do dano base). |
| **Cassetete Tático** | *Troco em Sangue* | **Bastão de Choque** | Cada golpe continua acertando normalmente em corpo a corpo (`3.1u–3.82u`) **e também lança uma onda de choque frontal** em linha reta (até `4.5u`, parando no primeiro sólido) acertando inimigos a média distância por `55%` do dano do Cassetete Tático. Abates do Cassetete Tático ou da onda contam **em dobro (`2×`)** para *Troco em Sangue*. | Corte de projéteis permanece restrito ao arco corpo a corpo (`3.1u–3.82u`). |

- **Atualização do Tutorial (`Tutorial.tscn` / `TutorialController.cs`):** Incluir etapas práticas rápidas no Checkpoint 7 ensinando **Evoluções de Armas** (Nv 5 + Passiva), **Reroll (`+1` Ficha)**, **Reciclar Giro**, **substituição livre na Roleta** e leitura visual de **Colisão Única / Hazards dos Atos**.

*(As sinergias entre passivas ficam reservadas para uma etapa futura do jogo, evitando excesso de combinações simultâneas logo no início.)*

---

## 6. [Checkpoint 7] Áudio do Checkpoint 7

Entregas sonoras diretas para fechar as pendências atuais e cobrir todas as novidades do Checkpoint 7 (sem precisar consultar uma seção separada ao final do documento).

- **Preencher `3` Slots Vazios (`AudioManager.tscn`):** Atribuir clipes de áudio para **`BossSpawn`** (entrada dramática de chefe), **`GameOver`** (jingle de derrota) e **`Victory`** (fanfarra de vitória), eliminando chamadas silenciosas existentes.
- **Trilha Calma de Menu & Sala de Descanso (*Jazz/Lounge*):** Produzir faixa suave para quebrar a fadiga da música de combate durante o planejamento da build e implementar `PlayLoungeMusic()` no `AudioManager.cs` com crossfade limpo.
- **Trilhas de Chefes (Ato 1 e Ato 2):** Produzir a **trilha própria do Rei Tigre**, revisar/polir a **trilha da Rainha** (`queen_music.mp3`, já existente em `AudioManager.tscn`) e iniciar o roteamento `PlayBossMusic(BossKind)` no `AudioManager.cs` com crossfade limpo.
- **SFX das 5 Armas Novas:** Pavio + explosão da **Bomba de Pavio**; bip de proximidade + detonação da **Ficha-Mina**; vidro quebrando + chiado da poça do **Coquetel Molotov**; *whoosh* + quique da **Bolsa VIP**; *swing* + corte metálico de projétil do **Cassetete Tático**.
- **SFX das 13 Evoluções & Estações:** Jingle neon de evolução e variações sonoras marcantes (ex.: feixe da **Mira Laser**, congelamento da **Criometralhadora**, pulso contínuo da **Mina Magnética**, onda do **Bastão de Choque**); SFX de **Reroll (`+1` Ficha)**, **Reciclar Giro** e explosão dos **Caça-Níqueis Instáveis**.

---

## 7. [Checkpoint 8] Personagens Jogáveis, Quadrinho Único & Nova Loja de Personagens

### Narrativa Reestruturada (Menos Atrito, Mais Universo)

- **Quadrinho Inicial Único:** Substitui os planos de quadrinhos separados por personagem por uma única abertura panorâmica direta: o salão do cassino cheio de apostadores e funcionários (já mostrando os novos personagens jogáveis no ambiente) no instante exato em que **Dicehead** puxa a alavanca / aciona a moeda, a sirene dispara e o cassino se transforma.
- **Lore nos Capítulos do Almanaque:** A história individual de cada personagem passa a ficar dentro do **Almanaque do Cassino**, dividida em **4 Capítulos de Lore** por personagem, desbloqueados conforme o jogador cumpre as **Conquistas** daquele personagem.

### Repaginação: Loja Externa para Loja de Personagens (Modelo em 2 Camadas)

Para evitar a frustração de comprar um personagem novo e sentir que voltou ao nível zero sem Vigor nem Imortalidade, a antiga Loja Externa é dividida em **2 camadas** dentro da **Loja de Personagens**:

#### Camada 1 — Base Global do Cassino (Vale para todos os personagens no Modo Normal)

- **Vigor (Nv 1–5):** `+8%` HP máximo por nível (TOTAL: `8% → 16% → 24% → 32% → 40%`).
- **Arsenal (Nv 1–5):** `+5%` dano global por nível (TOTAL: `5% → 10% → 15% → 20% → 25%`).
- **Imortalidade (Nv 1–5):** Revive `1×` garantido por partida com `20%` até `65%` do HP + pulso limpa-projéteis + `1,5s` de invulnerabilidade.
- **Sorte (Nv 1–5):** Melhora probabilidades nas Tabelas A e B dos Caça-Níqueis + `+5%`/nível de chance de drops de cura/bebida no chão.
- **Remoção Completa do Antigo Upgrade Global `Barman`:** O antigo upgrade global **`Barman`** deixa de existir na Base Global (sua mecânica passa a pertencer exclusivamente ao personagem **Barman** na forma da passiva *Mixologia*). **Atenção na implementação:** remover **toda e qualquer referência** ao antigo upgrade `Barman` em todo o jogo (`MetaProgress.cs` + limpeza/migração de saves antigos, `ShopPanel.cs`, Almanaque `CodexCatalog.cs` / `CodexProgress.cs`, Tutorial/Manual, HUD e `SelfCheck.cs`).

#### Camada 2 — Catálogo dos 4 Personagens (Desbloqueio + Passiva Exclusiva Nv 1–5)

- **Regra de Pool das Armas de Personagem:** A partir do Checkpoint 8, as armas iniciais dos 3 novos personagens (**Coquetel Molotov**, **Bolsa VIP** e **Cassetete Tático**) ficam vinculadas ao desbloqueio de cada personagem. **Assim que um personagem é desbloqueado na Loja, sua arma entra automaticamente no pool global do Caça-Níquel de Armas para todas as runs — mesmo quando o jogador estiver jogando com outro personagem.**
- **Normal vs. Hardcore:** No **Modo Normal**, o jogador compra cada personagem e evolui a Passiva Exclusiva dele do Nv 1 ao Nv 5 com Dinheiro (`$`). No **Modo Hardcore**, todos os personagens mantêm sua **Arma Inicial** e sua **Passiva Exclusiva travada no Nv 1**, preservando a identidade tática sem quebrar o equilíbrio.

| Personagem | Desbloqueio | Arma Inicial | Passiva Exclusiva | Progressão da Passiva (VALORES TOTAIS por Nível no Normal) |
| :--- | :--- | :--- | :--- | :--- |
| **Dicehead** | Inicial (Grátis) | **Pistola** | *Mão da Casa* | **Nv 1 (Hardcore/base):** `1` Reroll grátis (`0` Fichas) por Ato na Roleta ou Caça-Níquel de Armas. **Nv 2:** `2` por Ato. **Nv 3:** `3` por Ato. **Nv 4:** `1` por Sala de Descanso. **Nv 5:** `1` por Sala + `15%` de chance total do Caça-Níquel de Melhorias não cobrar Ficha ao confirmar. |
| **Barman** | `1.200 $` *(ou conquista **Cliente Recorrente**: `50` bebidas)* | **Coquetel Molotov** | *Mixologia* | **Nv 1 (Hardcore/base):** TOTAL **`15%`** de eficiência nas bebidas. **Nv 2 (`+10%`):** TOTAL **`25%`** de eficiência. **Nv 3 (`+10%`):** TOTAL **`35%`** de eficiência + inicia a run com `1` Bebida aleatória no inventário `[Z/X/C]`. **Nv 4 (`+10%`):** TOTAL **`45%`** de eficiência + bebidas temporizadas duram `35s`. **Nv 5 (`+10%`):** TOTAL **`55%`** de eficiência + inimigos comuns abatidos dentro da poça do Coquetel têm `+5%` chance de dropar bebida. |
| **Patricinha** *(Valentina)* | `1.200 $` *(ou conquista **Cartão Sem Limite**: gastar `3.000 $` na Loja)* | **Bolsa VIP** | *Cartão Black* | **Nv 1 (Hardcore/base):** TOTAL **`10%`** `$` extra em drops e bônus de sala. **Nv 2:** TOTAL **`15%`** `$` + **`10%`** pontos nos abates. **Nv 3:** TOTAL **`20%`** `$` + **`10%`** pontos + **1ª compra no Balcão do Bar por sala é grátis** (`0` Fichas). **Nv 4:** TOTAL **`25%`** `$` + **`15%`** pontos + 1ª bebida grátis. **Nv 5:** TOTAL **`30%`** `$` + **`15%`** pontos + 1ª bebida grátis + `+1` nível efetivo de Sorte nos Caça-Níqueis. |
| **Segurança** | `1.200 $` *(ou conquista **Hora Extra**: abater `3.000` inimigos)* | **Cassetete Tático** | *Ronda Blindada* | **Nv 1 (Hardcore/base):** Inicia cada fase de combate com `1` **Escudo de Bloqueio** que absorve integralmente `1` golpe sem perder HP. **Nv 2:** Regenera após `45s` sem sofrer dano + TOTAL **`10%`** empurrão corpo a corpo. **Nv 3:** Regenera após `38s` + TOTAL **`18%`** empurrão. **Nv 4:** Regenera após `30s` + TOTAL **`25%`** empurrão. **Nv 5:** Igual ao Nv 4 + ao quebrar o Escudo, dispara pulso curto (`2.5u`) que empurra inimigos e destrói projéteis colados. |

- **Nota para Programação (Percentuais Totais):** Todos os percentuais na tabela acima representam o **valor TOTAL aplicado naquele nível**, nunca uma soma cumulativa com os níveis anteriores. Por exemplo, em *Mixologia*, ao evoluir do Nv 1 (`15%`) para o Nv 2 (`25%`), o acréscimo real é de `+10%` (e **não** `15% + 25% = 40%`).
- **Lore & Economia Detalhada (Issue #125):** Os **16 capítulos de Lore**, custos completos por nível (Camada 1 + Camada 2, total `20.410 $`) e as 3 conquistas de desbloqueio gratuito estão consolidados em [`docs/Lore-e-Economia-Loja-Personagens.md`](Lore-e-Economia-Loja-Personagens.md) e [`data/lore_and_shop_economy.json`](../data/lore_and_shop_economy.json). **Regra de desbloqueio:** as conquistas são uma **alternativa gratuita para não gastar `$`**, e **não** uma trava/pré-requisito — o jogador pode comprar qualquer personagem por `1.200 $` a qualquer momento sem completar a missão.
- **Atualização do Tutorial / Onboarding:** Apresentar de forma objetiva na primeira visita à **Loja de Personagens** (e no resumo do Tutorial) como funcionam as **2 camadas de upgrade**, a **Passiva Exclusiva** (base no Hardcore vs. Nv 1–5 no Normal) e o fato de desbloquear um personagem liberar sua arma inicial no pool global do Caça-Níquel.

---

## 8. [Checkpoint 8] Sistema de Conquistas & Almanaque Expandido

Aproveitando a base pronta em `CodexProgress.cs` (salvamento persistente, badge de notificação, evento `DiscoveryNotified`, resgate manual de recompensas e bloqueio automático no Sandbox/Tutorial), o Almanaque ganha **2 novas abas no Checkpoint 8**: **Conquistas** e **Personagens & Lore** (somando-se à aba **Evoluções** adicionada no Checkpoint 7).

### Regras de Exibição, Avaliação, Recompensas e Isolamento

- **Conquistas Normais:** Exibem título e objetivo desde o início para dar metas claras.
- **Conquistas Secretas:** Exibem apenas `???` até serem desbloqueadas em combate.
- **Toast, Resgate Manual e Lore:** Ao desbloquear uma conquista em partida válida, um banner/toast animado (com fila ordenada, sem sobreposição) notifica o jogador. Recompensas em `$` e Vouchers ficam pendentes para **resgate manual** na aba *Conquistas* do Almanaque (idempotente); conquistas que concedem apenas capítulo de Lore (*Alcoolizado* e *Manutenção Preventiva*) liberam a Lore de imediato sem gerar pendência vazia.
- **Voucher Grátis da Loja:** Permite comprar `1` nível de upgrade elegível na Loja de Personagens sem gastar `$` (quando especificado *Voucher de Passiva de Personagem*, vale para a Camada 2). Compras via Voucher **não** descontam `$` nem incrementam a missão *Cartão Sem Limite* (`3.000 $` gastos na Loja). Caso todos os upgrades elegíveis já estejam no máximo (no resgate ou após maximizar a Loja), cada Voucher excedente converte-se automaticamente em `300 $`.
- **Isolamento de Save Real e Persistência da Run:** **Modo Sandbox**, **Fase 0 (Tutorial)** e **God Mode** nunca registram conquistas, progresso cumulativo, Vouchers nem contadores de desbloqueio gratuito (`#125`); o Sandbox oferece aba própria (*Conquistas*) apenas para preview visual/sonoro simulado. Contadores de conquista por run (bebidas usadas em *Clientes Satisfeitos* e reciclagens em *Reciclagem*) são preservados no checkpoint (`CONTINUAR`).
- **Títulos de Perfil:** Serão integrados às conquistas no **Checkpoint 9**, junto ao sistema de Nickname e Ranking.
- **Critérios Exatos de Avaliação (Anti-Ambiguidade):**
  - *Intocável:* avalia apenas **dano real ao HP** durante a luta contra o Chefe (bloqueios pelo *Escudo do Segurança* e esquiva imune de *Blefe Perfeito* não anulam; ativar *Imortalidade* conta como dano).
  - *Dose Letal (`X/150`):* conta abates causados pela poça do *Coquetel Molotov* ou *Drink da Casa* (incluindo o `1,0s` de dano residual) com o **Barman**.
  - *Troco em Dobro:* verifica a meta de `600 $` tanto durante a run quanto após o *Cash Out* final (conversão de fichas e bônus de pontos).
  - *Quebrando a Banca:* avalia `HP < 20%` no momento exato do abate do Rei Tigre, **antes** de qualquer cura pós-abate (como *Troco em Sangue*).
  - *Manutenção Preventiva:* permite apenas dano do *Cassetete Tático* / *Bastão de Choque* (e efeitos passivos indiretos como *Efeito Dominó* ou *Mão Quente*); qualquer dano causado ao chefe por outra arma (incluindo poça de Coquetel Molotov) invalida a conquista.

### Catálogo do Checkpoint 8 (21 Conquistas)

| Categoria | Conquista | Visibilidade | Objetivo | Recompensa |
| :--- | :--- | :--- | :--- | :--- |
| **Combate & Maestria** | *Alquimista do Cassino* | Visível | Desbloqueie sua primeira **Evolução de Arma** (Nv 5 + Passiva). | `150 $` |
| **Combate & Maestria** | *Cortem a Cabeça!* | Visível | Vença **A Rainha**. | `100 $` |
| **Combate & Maestria** | *Plataforma Nova* | Visível | Vença o **Rei Tigre**. | `150 $` |
| **Combate & Maestria** | *Fora de Serviço* | Visível | Vença a **Máquina Caça-Níquel**. | `200 $` |
| **Combate & Maestria** | *Intocável* | Visível | Derrote qualquer Chefe de Ato sem sofrer dano. | `1 Voucher Grátis` |
| **Combate & Maestria** | *Sem Rede de Segurança* | Visível | Vença a Fase 15 no **Modo Hardcore**. | `400 $` |
| **Personagem & Lore** | *Primeira Aposta* | Visível | Vença o Ato 1 com o **Dicehead**. | `100 $` + Lore Dicehead |
| **Personagem & Lore** | *Rodada Dupla* | Visível | Vença o Ato 2 com o **Dicehead**. | `150 $` + Lore Dicehead |
| **Personagem & Lore** | *Dose Letal* | Visível | Elimine `150` inimigos com poças de **Coquetel Molotov** usando o **Barman**. | `150 $` + Lore Barman |
| **Personagem & Lore** | *Clientes Satisfeitos* | Visível | Complete a Fase 15 com o **Barman** tendo usado `10+` bebidas na run. | `1 Voucher` + Lore Barman |
| **Personagem & Lore** | *Troco em Dobro* | Visível | Junte `600 $` em uma única run jogando com a **Patricinha**. | `180 $` + Lore Patricinha |
| **Personagem & Lore** | *Herdeira* | Visível | Compre todas as passivas e armas jogando com a **Patricinha** *(contabiliza `22` itens distintos comprados cumulativamente entre runs — armas confirmadas no Caça-Níquel + passivas escolhidas na Roleta, sem contar a Bolsa VIP inicial gratuita; barra de progresso `X/22` exibida no topo do card, evitando softlock se outros personagens ainda estiverem bloqueados)*. | `1 Voucher` + Lore Patricinha |
| **Personagem & Lore** | *Linha de Frente* | Visível | Corte `100` projéteis inimigos com o **Cassetete Tático** usando o **Segurança**. | `180 $` + Lore Segurança |
| **Personagem & Lore** | *Quebrando a Banca* | Visível | Vença o **Rei Tigre** com menos de `20%` de HP usando o **Segurança**. | `200 $` + Lore Segurança |
| **Secreta** | *A Casa Sempre Vence* | `???` | Vença a **Máquina Caça-Níquel** usando o **Dicehead**. | `1 Voucher de Passiva de Personagem` + Lore Dicehead |
| **Secreta** | *Alcoolizado* | `???` | Com o **Barman** equipado + passiva *Open Bar*, esteja com as **3 bebidas ativas ao mesmo tempo** *(como Cura é instantânea, dispara ao consumir Cura enquanto Dano e Velocidade estiverem ativos simultaneamente)*. | Lore Barman |
| **Secreta** | *Cartão Black* | `???` | Obtenha todas as **Passivas Globais** da Loja e a **Passiva Exclusiva de um personagem** no nível máximo (`Nv 5`). | `1 Voucher de Passiva` + Lore Patricinha |
| **Secreta** | *Manutenção Preventiva* | `???` | Vença a **Máquina Caça-Níquel** causando dano **apenas com o Cassetete Tático**. | Lore Segurança |
| **Secreta** | *Com a Cara e a Coragem* | `???` | Enfrente e vença o **Rei Tigre** carregando armas de **Nv ≤ 2**. | `1 Voucher Grátis` |
| **Secreta** | *Reciclagem* | `???` | Use o botão *Reciclar Giro* `3×` na mesma run. | `100 $` |
| **Secreta** | *Full Metal Jackpot* | `???` | Termine uma run com **Vitória** carregando **2 Armas Douradas (Nv 10)** equipadas ao mesmo tempo *(evita exploit de derrota proposital após chegar ao Nv 10)*. | `300 $` |

---

## 9. [Checkpoint 8] Áudio do Checkpoint 8

- **Trilha / Atmosfera da Abertura (Quadrinho Inicial Único):** Ambiência curta de cassino animado, som de alavanca / moeda do **Dicehead** e a **sirene de transformação** que inicia a run.
- **SFX de Personagens & Nova Loja:** Som do **Escudo do Segurança** (absorvendo golpe e quebrando com pulso no Nv 5) e efeitos de compra/evolução na **Loja de Personagens**.
- **Jingles de Progressão:** Jingle curto de **Conquista Desbloqueada** e SFX de resgate de **Voucher / Capítulo de Lore** no Almanaque.

---

## 10. [Checkpoint 9] Sala de Desafio (*Porta Vermelha*), Mesa Clandestina & Sinergias de Passivas

Inspirada na mecânica de trocar HP Máximo por poder mais forte, adaptada para o universo de cassino clandestino e para o ritmo de arenas do Cassino Survivals.

### Acesso Opcional (Bifurcação na Saída)

- **Quando aparece:** Nas Fases **3, 8 e 13** da Campanha (`1×` por Ato) e a cada `5` fases no Infinito — **ou** como recompensa bônus ao limpar qualquer fase normal **sem sofrer dano**.
- **Escolha do Jogador:** Abrem `2` portas no topo da arena: **Porta Dourada** (Sala de Descanso normal) ou **Porta Vermelha Neon (`HIGH STAKES`)** (Sala de Desafio opcional).

### Fluxo da Sala de Desafio & Roleta de Risco

Ao entrar na arena de desafio (`~65%` do volume/duração de uma horda normal do Ato), gira a **Roleta de Risco** sorteando `1` de `5` Modificadores:

| Modificador da Casa | Efeito Durante a Sala de Desafio | Recompensa ao Sobreviver |
| :--- | :--- | :--- |
| **Dobra da Casa** | Todos os inimigos e projéteis causam **`2×` de dano**. | `+2` Fichas + acesso à Sala VIP Clandestina + `+30 $`. |
| **Pés de Chumbo** | O **Dash (`Espaço`) fica travado** durante todo o desafio. | `+2` Fichas + acesso à Sala VIP Clandestina + `+30 $`. |
| **Frenesi VIP** | Inimigos ganham **`+25%` de velocidade** de movimento e ataque. | `+2` Fichas + acesso à Sala VIP Clandestina + **`+50%` Pontos** na sala. |
| **Apagão Neon** | Visão reduzida ao redor do jogador (telégrafos vermelhos e projéteis seguem brilhantes). | `+2` Fichas + acesso à Sala VIP Clandestina + `+40 $`. |
| **Chuva Dourada** | **`40%` dos inimigos** nascem na variante **Dourada (VIP)**. | Todas as Fichas dropadas pelos Dourados + acesso à Sala VIP Clandestina. |

### Integração com a Mesa de Roleta no Checkpoint 9

- **Expansão de Slots no Infinito:** Ao entrar no Modo Infinito (Fase 16+), o limite de Passivas da Roleta sobe de **`4` para `5` slots** *(giros ilimitados e substituição livre já estão ativos desde o Checkpoint 7)*.
- **Área Separada para Passivas Clandestinas:** As Passivas Clandestinas da **Mesa Clandestina** ficam em uma fileira própria e **não ocupam** os slots da Mesa de Roleta.
- **Reroll na Mesa Clandestina:** Permite pagar **`+1` Ficha** para rerolar as `2` ofertas de Passivas Clandestinas (`1×` por visita). As cargas gratuitas de *Mão da Casa* (**Dicehead**) passam a valer também na Mesa Clandestina.

### Sala VIP Clandestina & Mesa Clandestina

Ao vencer o desafio, o jogador entra na **Sala VIP Clandestina**, que inclui as estações comuns mais a **Mesa Clandestina** — exibindo `2` opções sorteadas por visita (máximo `1` oferta por Sala VIP):

```
+============= [ PROXIMA FASE (PORTA) ] =============+
| [SOFA]                                      [SOFA] |
|    +-----------+   +-----------+   +-----------+   |
|    |  ARMAS    |   |   MESA    |   | MELHORIAS |   |
|    | (2 Fich.) |   | CLANDEST. |   | (1 Ficha) |   |
|    +-----------+   |(-HP Max.) |   +-----------+   |
|                    +-----------+                   |
|  +-----------+                      +-----------+  |
|  |  ROLETA   |          ::          |    BAR    |  |
|  | (4 Fich.) |          ::          | (1 Ficha) |  |
|  +-----------+          ::          +-----------+  |
|                         [ J ]                      |
+================ [ ENTRADA VIP ] ===================+
```

**Trava de Segurança:** O custo reduz permanentemente o **HP Máximo da run**, mas **nunca pode derrubar o HP Máximo abaixo de `40 HP`** (se o custo violar o piso, a oferta aparece bloqueada).

| Passiva Clandestina | Custo em HP Máx. | Efeito Mecânico Exato | Trava Anti-Quebra |
| :--- | :--- | :--- | :--- |
| **1. Olho da Casa** | `-20%` HP Máx. | Projéteis balísticos fazem **curva teleguiada suave** em direção ao inimigo mais próximo. | Taxa angular moderada (`~140°/s`) e respeita **Colisão Única** (para em mesas/pilares). |
| **2. Bala Perdida** | `-20%` HP Máx. | Projéteis balísticos **ricocheteiam `1×`** ao colidir com paredes ou obstáculos sólidos. | Máximo `1` ricochete por projétil (sem quiques infinitos). |
| **3. Espelho Mágico** | `-25%` HP Máx. | Dispara **`+1` projétil paralelo** em armas balísticas; em Bomba, Coquetel, Mina e Melee gera **eco retardado** (`0.22s`). | Projétil extra causa `68%` do dano (`136%` total); eco em área/melee causa `35%`. |
| **4. Aposta de Sangue** | `-25%` HP Máx. | Concede **`+35%` de Dano Global** aditivo e críticos têm `12%` de chance de curar **`5 HP`**. | Cura crítica possui cooldown interno de `1.5s`. |
| **5. Dado Viciado** | `-15%` HP Máx. | Reduz em **`-1` Ficha** o custo de todas as estações na Sala de Descanso (piso `1` Ficha) e remove o resultado `5%` do Caça-Níquel de Melhorias. | Custo mínimo sempre `1` Ficha (nunca `0`). |

### As 5 Sinergias de Passivas (Passiva Clandestina + Passiva Normal da Roleta)

Para manter a curva de aprendizado leve no início e concentrar combos avançados no *High Stakes*, as **sinergias de passivas** chegam no Checkpoint 9 combinando as **Passivas Clandestinas** (Mesa Clandestina) com as **Passivas Normais** (Mesa de Roleta). Cada combinação abaixo ativa automaticamente e também é registrada na aba **Evoluções & Sinergias** do Almanaque:

| Sinergia de Passivas | Par (Clandestina + Normal) | Efeito Combinado | Trava de Balanceamento |
| :--- | :--- | :--- | :--- |
| **1. Mira Perfurante** | *Olho da Casa* + *Calibre Pesado* | Projéteis teleguiados que perfuram um inimigo reajustam a curva para perseguir o próximo alvo próximo. | Máximo `1` redirecionamento após perfurar; respeita Colisão Única. |
| **2. Tiro de Sorte** | *Bala Perdida* + *777 Crítico* | Projéteis que ricocheteiam em parede/obstáculo ganham `+35%` chance de Crítico e `+20%` dano após o quique. | Mantém limite de `1` ricochete por projétil. |
| **3. Reação em Cadeia** | *Espelho Mágico* + *Efeito Dominó* | Abates causados pelo projétil/eco extra ampliam o raio das explosões de *Efeito Dominó* em `+30%`. | Não dispara segunda explosão em cascata. |
| **4. Dívida de Sangue** | *Aposta de Sangue* + *Troco em Sangue* | A cura crítica de *Aposta de Sangue* sobe de `5 HP` para **`8 HP`**, e o excesso com HP cheio gera **Escudo Temporário** de até `15 HP`. | Cooldown interno de `1.5s`; escudo não empilha acima de `15 HP`. |
| **5. Happy Hour** | *Dado Viciado* + *Open Bar* | Compras no Balcão do Bar têm `30%` de chance de entregar uma bebida extra aleatória e estendem bebidas ativas em `+5s`. | Extensão máxima de `+15s` por bebida. |

- **Atualização do Tutorial (`Tutorial.tscn` / `TutorialController.cs`):** Adicionar etapas dedicadas ensinando a **Porta Vermelha / Sala de Desafio**, a **Roleta de Risco**, a **troca de HP Máximo na Mesa Clandestina** (com aviso da trava de `40 HP`) e o funcionamento das **Sinergias de Passivas** (Clandestina + Normal).

---

## 11. [Checkpoint 9] Arenas Dedicadas por Boss (Diretrizes para Arte)

Em vez de todos os chefes lutarem na mesma `ArenaBoss.tscn` mudando apenas a cor do piso, cada Boss ganha uma cena própria. **O design visual, a composição e o layout final de cada arena de chefe serão definidos pelo Enzo**, respeitando a diretriz de **Colisão Única** (Checkpoint 7) e mantendo corredor livre na entrada do jogador.

1. **`ArenaBossRainha.tscn` (Ato 1 — O Salão Real):** Tema de naipe/salão nobre, oferecendo espaço central aberto para esquivar da *Espiral Real* e coberturas pontuais contra o *Leque de Cartas*.
2. **`ArenaBossRei.tscn` (Ato 2 — Ringue VIP):** Tema de ringue VIP com **`4` Pilares Racháveis** (único requisito mecânico obrigatório): quando o **Rei Tigre** colide contra um pilar durante o *Avanço Soberano*, o pilar racha/quebra, aumenta o atordoamento do Boss em **`+1,2s`** e causa `150` de dano bônus.
3. **`ArenaBossMaquina.tscn` (Ato 3 — O Cofre Central):** Tema de cofre/cofre-forte conectado à transição da Fase 14→15, com coberturas sólidas estratégicas e elementos visuais `7 · 7 · 7` sincronizados ao *Giro da Casa*.
4. **`ArenaBossRoleta.tscn` (Infinito — Tabuleiro da Fortuna):** Arena compartilhada por **O Coringa** e **A Roleta Viva**, com leitura clara no piso para os setores **Vermelho e Preto** usados nos ataques da Roleta Viva.

---

## 12. [Checkpoint 9] Modo Infinito (*All-In*), Regras da Casa, Overclock, 2 Novos Bosses & *Boss Tiers*

### Escalonamento Pós-Fase 15 (`CampaignRules` Procedural)

- **Fluxo:** Na Fase 15, o jogador escolhe **CASH OUT** (encerra com Vitória) ou **ALL-IN (Fase 16+)**. No All-In, os Caça-Níqueis de Armas e Melhorias são reativados na Sala de Descanso, o limite de Passivas da Roleta sobe de **`4` para `5` slots** e o **Piso Mínimo de armas novas** sobe para **Nv 5** (`1× = Nv 5`, `2× = Nv 6`, `3× = Nv 7`).
- **Curva Infinita:** Para `stage > 15`, `HpScale` cresce de forma composta suave, `TotalMobs` estabiliza entre `60–75` (respeitando o teto de vivos simultâneos) e `DamageScale` possui **teto de `2,20×`** para que o jogador caia pela pressão da horda/boss, e não por *one-shot* injusto.

### Regras da Casa (Modificador Persistente entre Bosses)

- **Gatilho e Duração:** No Modo Infinito, uma **Regra da Casa** é sorteada automaticamente **assim que o jogador sai da Sala de Descanso logo após derrotar um Chefe** (a partir da saída pós-Fase 15) e **permanece ativa por todas as fases seguintes até derrotar o próximo Chefe**.
- **Pool de Modificadores:** Reúne os modificadores da Sala Vermelha (**Dobra da Casa** `2×` dano · **Pés de Chumbo** sem dash · **Frenesi VIP** `+25%` vel. · **Apagão Neon** visão reduzida — **exceto *Chuva Dourada***) somados a modificadores leves (**Horda Veloz** `+15%` vel. · **Chuva de Champanhes** mais garrafas explosivas). Todas as Regras concedem bônus de **`+20%` a `+35%`** nos pontos do bloco enquanto ativas.

### Overclock Dourado (`Nv 10 ★+1, +2...`) & Memória na Run

- **Campanha (F1–F15):** O teto continua sendo **Nv 10 (Arma Dourada)**.
- **Modo Infinito (F16+):** Armas no Nv 10 destravam níveis infinitos de **Overclock**:
  - **Progressão desacelerada:** Após o Nv 10, pegar a arma novamente no Caça-Níquel ou usar *Reciclar Giro* sobe **`+1` Overclock** por vez (`3× Jackpot` concede **`+2` Overclock**).
  - **Escala limpa:** Cada Overclock soma **`+12%` de dano aditivo** (Pente, Recarga, além do Alcance e Abertura de Arco do Cassetete Tático permanecem travados no teto do Nv 10 para preservar equilíbrio e animações).
  - **Memória de Overclock na Run:** Se uma arma atingiu `Nv 10 ★+6` nesta run e foi trocada por outra, caso o jogador volte a sorteá-la mais tarde **na mesma run**, ela retorna no seu pico salvo (**`Nv 10 ★+6`**, sem somar herança extra por cima). O registro zera ao fim da partida, e a **Evolução** exige novamente a Passiva correspondente se a arma foi trocada.
- **Atualização do Tutorial (`Tutorial.tscn` / `TutorialController.cs`):** Cobrir de forma objetiva o fluxo **Cash Out × All-In**, as **Regras da Casa** entre chefes e o **Overclock Dourado (`★+1`)** ao entrar no Modo Infinito.

### Os 2 Novos Bosses (Pool Aleatório de 5 Bosses sem Repetição Consecutiva)

1. **Boss 4 — O Coringa (*Joker*):** Chefe ágil e caótico focado em ilusões e controle de ângulos.
   - **Ataques:** *Baralho em X* (leques diagonais cruzados); *Teleporte com Cartas-Bomba* (some e deixa `3` cartas explosivas com `1.1s` de aviso onde estava); *Espelho de Clones* (`2` ilusões de `1 HP` que copiam disparos com dano reduzido).
   - **Fúria (`< 40%` HP):** Teleportes em sequência dupla e Baralho em X duplo.
   - **Trava de Fase (`50%` HP):** Fica invulnerável no centro cercado por `4` clones; acertar o **Coringa verdadeiro** (sinalizado por brilho dourado no chapéu) encerra a Trava de Fase antecipadamente.
2. **Boss 5 — A Roleta Viva (*O Banqueiro*):** Chefe controlador de território que transforma o piso em tabuleiro mortal.
   - **Ataques:** *Feixes da Roleta* (`4` feixes giratórios com `0.8s` de aviso); *Aposta Vermelho ou Preto* (divide o chão em 2 zonas com `1.8s` de aviso antes de detonar uma das cores); *Juros Compostos* (`2` Fichas gigantes lentas perseguidoras + Cartas de Ouros).
   - **Fúria (`< 40%` HP):** Passa para `6` feixes alternando sentido de rotação.
   - **Trava de Fase (`50%` HP):** Fecha blindagem dourada e executa `3` rodadas seguidas de *Aposta Vermelho ou Preto* com feixes giratórios.

### Sistema de *Boss Tiers* (Evolução por Altura da Fase)

O `BossBrain` recebe `BossTier` (`1`, `2` ou `3`) conforme a fase atual, mantendo lutas equilibradas quando chefes aparecem em ordem aleatória:

| Chefe | Tier 1 (Fases 5–10) | Tier 2 (Fases 15–20) | Tier 3 (Fase 25+ · High Stakes) |
| :--- | :--- | :--- | :--- |
| **A Rainha** | Padrão base (Leque, Espiral 2 braços, Guarda; 1 Trava). | Espiral com `3` braços; Leque com passo lateral; 2 Travas (`65%` e `35%`). | **Salto Real:** teleporta entre cantos antes de Leque Triplo; Guarda invoca Copas. |
| **Rei Tigre** | Padrão base (Cetro, Avanço, Decreto; 1 Trava). | Onda de choque em **cruz** após o Cetro; Avanço mais veloz. | **Série Soberana:** encadeia Salto de Cetro seguido imediatamente de Avanço na direção do jogador. |
| **Máquina Caça-Níquel** | Versão calibrada cedo: `1` Trava (`50%`), `4` bombas na Chuva Explosiva, HP escalado para F5–F10. | Padrão completo (`2` Travas, Chuva 8–11 bombas, Jackpot 777). | **Jackpot Supremo:** rajadas de 8 vias viram **12 vias**; bombas da Trava deixam poças douradas. |
| **O Coringa** | `2` clones, teleporte simples, `1` Trava. | `3` clones, cartas-bomba com área maior, `2` Travas. | Clones destruídos soltam cartas-bomba no local. |
| **A Roleta Viva** | `4` feixes giratórios, 1 zona Vermelho/Preto por ciclo. | `6` feixes + `2` rodadas seguidas de Vermelho/Preto. | Arena divide em **4 quadrantes em xadrez** (Vermelho/Preto) + feixes reversos. |

**Evento "Mesa Cheia" (Fases 30, 45, 60... no Infinito):** A cada `15` fases no Infinito, surgem **2 Bosses simultâneos** (cada um com `60%` do HP do Tier e Teto de DPS ajustado) para testar builds de endgame no limite.

---

## 13. [Checkpoint 9] Perfil, Títulos, *Streak*, Conquistas do Checkpoint 9 & Ranking Online (Supabase)

### Perfil Leve (Sem Login nem Senha)

- Na primeira abertura (ou no card de Perfil do Menu Principal), o jogador escolhe um **Nickname** (`3–16` caracteres) e equipa um **Título** desbloqueado pelas Conquistas.
- O cliente gera automaticamente um **`UUID` local** salvo em `user://profile.cfg` para identificar o jogador no placar sem exigir e-mail nem cadastro.

### Integração de Títulos nas Conquistas (Checkpoint 9)

Com a chegada do sistema de Perfil e Nickname, o Checkpoint 9 adiciona o campo **`RewardTitle`** às Conquistas (concedendo retroativamente o título para conquistas do Checkpoint 8 já concluídas no save do jogador):

| Conquista | Checkpoint | Título Desbloqueado |
| :--- | :--- | :--- |
| *Cortem a Cabeça!* | Checkpoint 8 | `[Xeque-Mate]` |
| *Plataforma Nova* | Checkpoint 8 | `[Tigrinho Não Dá Prejuízo]` |
| *Fora de Serviço* | Checkpoint 8 | `[Sem Troco]` |
| *Intocável* | Checkpoint 8 | `[Intocável]` |
| *Sem Rede de Segurança* | Checkpoint 8 | `[Hardcore ★]` |
| *Clientes Satisfeitos* | Checkpoint 8 | `[Mestre do Bar]` |
| *A Casa Sempre Vence* | Checkpoint 8 | `[Carta na Manga]` |
| *Alcoolizado* | Checkpoint 8 | `[Ressaca]` |
| *Cartão Black* | Checkpoint 8 | `[Pay to Win]` |
| *Manutenção Preventiva* | Checkpoint 8 | `[Pau pra Toda Obra]` |
| *Com a Cara e a Coragem* | Checkpoint 8 | `[Gigante]` |
| *Combo Completo* | Checkpoint 9 | `[Estrategista]` |
| *Sobrevivente do After-Hours* | Checkpoint 9 | `[Viciado]` |
| *Dívida de Sangue* | Checkpoint 9 | `[Endividado]` |
| *Dobradinha Mortal* | Checkpoint 9 | `[Lenda da Casa]` |

### Multiplicador de *Streak* ("Mão Quente" da Arena)

Abates consecutivos sem sofrer dano à vida elevam o multiplicador de pontuação da fase: `0–14` abates = **`1,00×`**; `15–29` abates = **`1,25×`**; `30–49` abates = **`1,50×`**; `50+` abates = **`2,00×` (JACKPOT)**. Bloqueios pelo Escudo do Segurança ou dash imune de *Blefe Perfeito* não quebram o streak; dano direto ao HP reinicia para `1,00×`.

**Integração com Ato 3 & Tutorial:** Neste Checkpoint, os **Holofotes VIP** do Ato 3 (criados no Checkpoint 7) passam também a **acelerar o ganho de *Streak* em `2×`** para abates realizados sob a luz, e o **`Tutorial.tscn`** ganha uma breve explicação prática do multiplicador de *Streak*.

### Conquistas do Checkpoint 9 (6 Conquistas)

| Categoria | Conquista | Visibilidade | Objetivo | Recompensa |
| :--- | :--- | :--- | :--- | :--- |
| **Combate & Maestria** | *Mão Quente* | Visível | Alcance o multiplicador máximo de *Streak* (`2,0×`) em uma fase. | `100 $` |
| **Combate & Maestria** | *Combo Completo* | Visível | Ative **2 Sinergias de Passivas** na mesma run. | `200 $` + Título `[Estrategista]` |
| **Combate & Maestria** | *Sobrevivente do After-Hours* | Visível | Alcance a **Fase 25** no Modo Infinito. | `1 Voucher Grátis` + Título `[Viciado]` |
| **Secreta** | *Dívida de Sangue* | `???` | Aceite `2` ofertas na **Mesa Clandestina** na mesma run. | `250 $` + Título `[Endividado]` |
| **Secreta** | *Aposta Cega* | `???` | Vença uma Sala de Desafio com **Apagão Neon** ou **Pés de Chumbo**. | `200 $` |
| **Secreta** | *Dobradinha Mortal* | `???` | Sobreviva ao evento **Mesa Cheia** (2 Bosses simultâneos) no Infinito. | `500 $` + Título `[Lenda da Casa]` |

### Estrutura dos 3 Rankings

1. **Ranking Geral (Todos os Modos):** Ranqueia runs Normais e Hardcore juntas. Runs no **Modo Hardcore** multiplicam a pontuação final por **`1,5×`** (`ScoreFinal = ScoreBase × 1,5`), incentivando jogadores a arriscarem no Hardcore para alcançar o topo do placar geral mesmo com menor sobrevida.
2. **Ranking Normal:** Comparação isolada apenas das runs no Modo Normal.
3. **Ranking Hardcore:** Comparação isolada e 100% justa apenas das runs no Modo Hardcore.

**Colunas exibidas no placar:** `#Posição` · `Nickname + [Título]` · `Pontuação Final` · `Modo (Normal / Hardcore ★)` · `Personagem` · `Fase Alcançada` · `2 Armas Finais`.

### Guia Técnico de Implementação do Ranking (Local → Supabase)

#### 1. Persistência Local (`user://profile.cfg` e `user://leaderboard_local.cfg`)

- **`user://profile.cfg` (ConfigFile):** Criado na primeira execução. Guarda `player_uuid` (gerado 1× com `Guid.NewGuid().ToString()`), `nickname` (`3–16` chars sanitizados) e `equipped_title` (id da conquista ou vazio).
- **`user://leaderboard_local.cfg` (ConfigFile / JSON):** Guarda o **Top 10 Local** por modo (`geral`, `normal`, `hardcore`) para consulta offline imediata e mantém uma fila `pending_uploads` (máx. `5` runs não enviadas por queda de internet) para tentativa automática de reenvio ao abrir o Menu Principal.

#### 2. Schema da Tabela no Supabase (`public.leaderboard_entries`)

| Coluna | Tipo SQL | Regra / Descrição |
| :--- | :--- | :--- |
| `id` | `BIGSERIAL PRIMARY KEY` | Identificador interno do registro. |
| `player_uuid` | `UUID NOT NULL` | Mesmo `player_uuid` salvo em `user://profile.cfg`. |
| `nickname` | `TEXT NOT NULL` | `CHECK (char_length(nickname) BETWEEN 3 AND 16)`. |
| `title` | `TEXT DEFAULT ''` | Título equipado no fim da run (opcional). |
| `mode` | `TEXT NOT NULL` | `CHECK (mode IN ('normal', 'hardcore'))`. |
| `character_id` | `TEXT NOT NULL` | Ex.: `dicehead`, `barman`, `patricinha`, `seguranca`. |
| `score_base` | `INTEGER NOT NULL` | Pontuação bruta antes do multiplicador Hardcore. |
| `score_final` | `INTEGER NOT NULL` | Calculado no servidor: `score_base` (Normal) ou `round(score_base × 1.5)` (Hardcore). |
| `stage_reached` | `INTEGER NOT NULL` | Maior fase alcançada (`>= 1`). |
| `weapon_1` / `weapon_2` | `TEXT` | Ids das 2 armas finais equipadas. |
| `run_duration_sec` | `INTEGER NOT NULL` | Duração real da partida em segundos (validação anti-cheat). |
| `game_version` | `TEXT NOT NULL` | Versão do cliente (permite filtrar temporadas/patches). |
| `created_at` | `TIMESTAMPTZ DEFAULT now()` | Data/hora de gravação no servidor. |

- **Índices obrigatórios:** `CREATE INDEX idx_lb_geral ON public.leaderboard_entries (score_final DESC);` e `CREATE INDEX idx_lb_mode ON public.leaderboard_entries (mode, score_final DESC);`.
- **Segurança (RLS):** Ativar Row Level Security com política de **`SELECT` público** (anon key pode ler o Top 50) e **nenhuma política de `INSERT`, `UPDATE` ou `DELETE` direto** — toda gravação passa exclusivamente pela função RPC `submit_score`.

#### 3. Fluxo Completo de Envio & Validação (`submit_score` RPC)

1. **Fim da Run (Cliente Godot / C#):** Verifica `!EnemySandboxActive && !TutorialActive && !DebugGodMode`.
2. **Gravação Local Imediata:** Primeiro salva o resultado em `user://leaderboard_local.cfg` (garante zero perda mesmo sem internet).
3. **Envio Assíncrono (`HttpClient`, timeout `4s`):** Dispara `POST /rest/v1/rpc/submit_score` enviando JSON com `player_uuid`, `nickname`, `title`, `mode`, `character_id`, `score_base`, `stage_reached`, `weapon_1`, `weapon_2`, `run_duration_sec` e `game_version` usando a `anon key` no header `apikey`.
4. **Validação no Servidor (RPC `SECURITY DEFINER`):**
   - Recalcula `score_final` no servidor (nunca confia no valor final enviado pelo cliente).
   - Valida regex/tamanho do `nickname`, `stage_reached >= 1`, `score_base >= 0` e teto de plausibilidade proporcional à fase e duração (ex.: bloqueia runs de `5s` com `500.000` pontos).
   - Aplica **rate limit** (ex.: ignora novo envio do mesmo `player_uuid` em menos de `30s`).
   - Faz `INSERT` ou `UPDATE` mantendo apenas o **melhor recorde por `(player_uuid, mode)`** (ou mantém histórico enxuto se desejarem várias entradas por jogador).
5. **Retorno e Fallback:** Se HTTP `200`, atualiza o cache local do **Top 50** (via `GET /rest/v1/leaderboard_entries?select=...&order=score_final.desc&limit=50`) e remove a run de `pending_uploads`. Se falhar por timeout/offline, mantém a run na fila e o jogo segue normalmente sem travar a tela.

---

## 14. [Checkpoint 9] Áudio do Checkpoint 9

- **Trilhas Musicais:** Tema tenso para **Sala de Desafio / Sala VIP Clandestina**; trilhas próprias para **Máquina Caça-Níquel**, **O Coringa** e **A Roleta Viva** *(as trilhas da **Rainha** e do **Rei Tigre** foram antecipadas para o **Checkpoint 7**)*.
- **SFX das Novas Salas & Combate:** **Porta Vermelha** abrindo, **Roleta de Risco** girando, confirmação na **Mesa Clandestina**, ativação de **Sinergia de Passivas**; som de **pilar quebrando** na Arena do Rei Tigre; SFX de **O Coringa** (teleporte, clones estourando, cartas-bomba) e **A Roleta Viva** (feixes giratórios, contagem/detonação Vermelho/Preto).
- **SFX de Progressão & Ranking:** **Overclock (`★+1`)**, subida de ***Streak* (`1,25× → 2,00×`)**, alerta **Mesa Cheia** e **Novo Recorde no Ranking**.
- **Engenharia de Áudio (`AudioManager.cs`):**
  - **Roteamento Completo por Ato e Boss:** Concluir `PlayBossMusic(BossKind)` adicionando os `2` novos chefes (**O Coringa** e **A Roleta Viva**) e a **Máquina Caça-Níquel**, e introduzir `PlayActMusic(int act)` com crossfade limpo sem cortes abruptos.
  - **Áudio Dinâmico / Adaptativo:** Aplicar filtro *Low-Pass* suave no bus `Music` quando o jogo entra em Pausa ou modais da Sala de Descanso, e aumentar intensidade/camada sonora quando um Boss entra em **Fúria** ou o jogador atinge ***Streak* `2,00×`**.
