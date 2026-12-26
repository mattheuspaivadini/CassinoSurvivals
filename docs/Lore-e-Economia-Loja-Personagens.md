# Lore dos Personagens & Economia da Loja (Checkpoint 8)

Documento de referência da entrega da **Issue #125** (`Checkpoint 8 — Personagens, Nova Loja, Conquistas & Lore`).  
Os dados estruturados em UTF-8 (sem BOM) prontos para consumo direto por **#128** (`MetaProgress` / `ShopPanel`), **#130** (Conquistas) e **#131** (`CodexUI` — aba *Personagens & Lore*) estão em [`data/lore_and_shop_economy.json`](../data/lore_and_shop_economy.json).

---

## 1. Base de Economia Real do Jogo

Valores levantados diretamente de `scripts/Level/DifficultyRules.cs`, `scripts/Level/RoundRules.cs` e `scripts/SelfCheck.cs`:

- **Campanha completa (Fases 1–15, vencendo os 3 bosses):** **`1.413 $`** (além de bônus únicos do Almanaque) e ~**`2.300–2.400` inimigos** abatidos.
- **Run parcial até o Ato 1 (F1–F5):** ~`200–350 $` e ~`350` inimigos.
- **Run parcial até o Ato 2 (F1–F10):** ~`600–800 $` e ~`1.200` inimigos.

---

## 2. Economia da Loja de Personagens (2 Camadas)

### Camada 1 — Base Global do Cassino
O antigo upgrade global **`Barman`** (`1.500 $`) foi **removido** (sua mecânica passa a pertencer exclusivamente ao personagem **Barman** via *Mixologia*).

| Upgrade Global | Nv 1 | Nv 2 | Nv 3 | Nv 4 | Nv 5 | Total |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Vigor** (`+8%` HP/nível) | `80 $` | `170 $` | `310 $` | `500 $` | `740 $` | **`1.800 $`** |
| **Arsenal** (`+5%` dano/nível) | `100 $` | `210 $` | `360 $` | `580 $` | `850 $` | **`2.100 $`** |
| **Imortalidade** (revive 20–65% HP) | `150 $` | `280 $` | `460 $` | `720 $` | `1.050 $` | **`2.660 $`** |
| **Sorte** (caça-níquel + drops) | `110 $` | `220 $` | `380 $` | `620 $` | `920 $` | **`2.250 $`** |
| **Subtotal Camada 1** | | | | | | **`8.810 $`** |

### Camada 2 — Personagens & Passivas Exclusivas (Preço Padronizado)
- **Regra de desbloqueio (alternativa gratuita — NÃO é trava):** as conquistas de desbloqueio são uma **alternativa opcional para liberar o personagem sem gastar `$`**, e **não** um pré-requisito para comprar. O jogador pode comprar qualquer personagem diretamente na Loja por **`1.200 $`** a qualquer momento (mesmo sem concluir a missão), **ou** concluir a missão acumulativa para recebê-lo gratuitamente.
- **Passiva Exclusiva (Nv 1–5):** o **Nv 1** já vem incluso como base ao desbloquear o personagem (e é o nível fixo no Modo Hardcore). No Modo Normal, os níveis **2 a 5** são evoluídos com `$`.

| Personagem | Desbloqueio em `$` | Missão de Desbloqueio Gratuito | Nv 1 (Base) | Nv 2 | Nv 3 | Nv 4 | Nv 5 | Total Passiva | Total (com compra) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Dicehead** (*Mão da Casa*) | `0 $` | Inicial (grátis) | Incluso | `160 $` | `340 $` | `580 $` | `920 $` | **`2.000 $`** | **`2.000 $`** |
| **Barman** (*Mixologia*) | `1.200 $` | **Cliente Recorrente** — Compre `50` bebidas (acumulado) | Incluso | `160 $` | `340 $` | `580 $` | `920 $` | **`2.000 $`** | **`3.200 $`** |
| **Patricinha / Valentina** (*Cartão Black*) | `1.200 $` | **Cartão Sem Limite** — Gaste `3.000 $` na Loja (acumulado) | Incluso | `160 $` | `340 $` | `580 $` | `920 $` | **`2.000 $`** | **`3.200 $`** |
| **Segurança** (*Ronda Blindada*) | `1.200 $` | **Hora Extra** — Abata `3.000` inimigos (acumulado) | Incluso | `160 $` | `340 $` | `580 $` | `920 $` | **`2.000 $`** | **`3.200 $`** |
| **Subtotal Camada 2** | **`3.600 $`** | | | | | | | **`8.000 $`** | **`11.600 $`** |

- **Total Geral da Loja (100% maximizada comprando todos os personagens):** **`20.410 $`** (`8.810 $` Camada 1 + `11.600 $` Camada 2).
- **Esforço estimado das 3 missões de desbloqueio:**
  - *Cliente Recorrente* (`50` bebidas): ~4–6 runs (média de 8–12 bebidas por run completa).
  - *Cartão Sem Limite* (`3.000 $` gastos na Loja): ~2 campanhas completas (ou 4–5 runs + bônus do Almanaque).
  - *Hora Extra* (`3.000` inimigos abatidos): ~1,3 campanhas completas (ou ~4–5 runs parciais).

---

## 3. Os 16 Capítulos de Lore (4 × 4 Personagens)

### Dicehead — *O Profissional*
- **Cap. 1 — Currículo de Risco** *(Inicial — desbloqueado desde o início)*  
  Antes do Grand Royale, Dicehead já vivia de roubar lugares que se diziam impenetráveis. Passou por dezenas de cassinos, sempre confiando mais na própria sorte do que em planos bem feitos. Quando leu no jornal que ninguém tinha conseguido tirar um centavo do Grand Royale, resolveu tentar a sorte lá dentro.
- **Cap. 2 — A Proposta do Níquel** *(Conquista: Primeira Aposta — Vença o Ato 1 com o Dicehead)*  
  Ao tentar levar a Ficha Especial, a sirene disparou e os lasers trancaram todas as saídas. Sem ter para onde correr, cercado por fichas e cartas se mexendo sozinhas, Dicehead ouviu um pequeno caça-níquel chamá-lo de um canto do salão. A máquina dizia saber como abrir a saída, mas só se ele derrubasse quem mandava nos andares.
- **Cap. 3 — Os Antigos Donos** *(Conquista: Rodada Dupla — Vença o Ato 2 com o Dicehead)*  
  Dicehead foi seguindo as direções do pequeno níquel andar por andar. Primeiro passou pela Rainha, depois encarou o Rei Tigre. O níquel sempre sabia exatamente onde ficava cada sala e cada atalho, mas desconversava toda vez que Dicehead perguntava como ele conhecia tanto da casa.
- **Cap. 4 — O Novo Dono** *(Secreta: A Casa Sempre Vence — Vença a Máquina Caça-Níquel usando o Dicehead)*  
  Quando os antigos chefes caíram, a última porta abriu, mas não dava para a rua. O pequeno níquel cresceu em meio a faíscas e engrenagens até virar a Máquina Caça-Níquel. Ele só tinha usado Dicehead para limpar o caminho e assumir o controle do Grand Royale. O plano quase deu certo, mas o níquel subestimou o grande apostador e dessa vez a casa perdeu.

### Barman — *O Dono do Balcão*
- **Cap. 1 — Receita de Esquina** *(Ao desbloquear o Barman na Loja ou via conquista Cliente Recorrente)*  
  Antes de ir trabalhar no Grand Royale, ele passou anos em bares de esquina onde qualquer discussão virava briga. Foi lá que aprendeu duas coisas que nunca esqueceu: misturar um bom trago para levantar quem está no chão e improvisar fogo rápido quando a conversa termina mal.
- **Cap. 2 — Último Pedido** *(Conquista: Dose Letal — Elimine 150 inimigos com poças de Coquetel Molotov usando o Barman)*  
  Atrás do balcão do Grand Royale, ele já conhecia quase todo mundo pelo copo antes mesmo de saber o nome. Quando a sirene tocou e o salão virou bagunça, ele nem tentou correr para a porta travada. Apagou a luz do bar, encheu duas garrafas com álcool de limpeza e riscou o fósforo.
- **Cap. 3 — Ritmo de Balcão** *(Conquista: Clientes Satisfeitos — Complete a Fase 15 com o Barman tendo usado 10+ bebidas na run)*  
  Quem aguenta balcão lotado todo fim de semana aprende a manter a cabeça fria com dez pedidos ao mesmo tempo. Mesmo atravessando o cassino inteiro sob ataque, o Barman manteve o mesmo ritmo de sempre, tomando a bebida certa na hora certa para segurar até o final.
- **Cap. 4 — Por Conta da Casa** *(Secreta: Alcoolizado — Com o Barman + Open Bar, esteja com as 3 bebidas ativas ao mesmo tempo)*  
  Ele guardava três garrafas especiais embaixo do balcão, reservadas para o dia em que finalmente pedisse demissão. No meio daquela madrugada maluca, virou as três de uma vez, jogou o avental no chão e decidiu que aquela seria a última conta que ele pagaria naquele lugar.

### Patricinha (*Valentina*) — *A Herdeira do Andar VIP*
- **Cap. 1 — Nome na Lista** *(Ao desbloquear a Patricinha na Loja ou via conquista Cartão Sem Limite)*  
  Valentina cresceu indo em festas fechadas onde todo mundo puxava assunto por causa do sobrenome da família. Naquela noite, apareceu no Grand Royale sem avisar os pais, só para curtir a área VIP com a própria mesada. Deu azar: a sirene tocou bem na hora e trancou todo mundo lá dentro.
- **Cap. 2 — Olho para Dinheiro** *(Conquista: Troco em Dobro — Junte 600 $ em uma única run jogando com a Patricinha)*  
  Valentina nunca precisou de dinheiro, mas sempre odiou sair no prejuízo. Se ia ter que atravessar o salão inteiro enfrentando fichas e cartas malucas, fazia questão de cobrar por isso. No fim da noite, tinha juntado mais do que trouxe só por pura questão de orgulho.
- **Cap. 3 — Quero Tudo** *(Conquista: Herdeira — Compre todas as passivas e armas jogando com a Patricinha, 22/22)*  
  Escolher uma coisa só nunca foi o forte dela. Quando viu que os caça-níqueis de armas e as mesas de roleta ainda funcionavam, Valentina tratou a fuga como uma ida ao shopping. Foi comprando tudo o que aparecia na frente até zerar o catálogo do andar VIP.
- **Cap. 4 — Sem Limite** *(Secreta: Cartão Black — Todas as Passivas Globais e a Passiva Exclusiva de um personagem no Nv 5)*  
  Em casa, usar o cartão preto sempre rendia sermão no dia seguinte. Depois de bancar cada melhoria do próprio bolso e atravessar o Grand Royale inteiro sozinha, Valentina percebeu que não precisava mais pedir permissão nem explicar fatura para ninguém.

### Segurança — *O Último Turno*
- **Cap. 1 — Faltava Uma Semana** *(Ao desbloquear o Segurança na Loja ou via conquista Hora Extra)*  
  Depois de vinte anos fazendo segurança noturna em casas de aposta, faltava só uma semana para ele finalmente se aposentar. Mesmo assim, aceitou cobrir a madrugada no Grand Royale para quebrar o galho de um colega novato, e acabou trancado lá dentro quando um ladrão com cabeça de dado disparou a sirene.
- **Cap. 2 — Escola da Portaria** *(Conquista: Linha de Frente — Corte 100 projéteis inimigos com o Cassetete Tático usando o Segurança)*  
  Antes de vestir o uniforme chique do Grand Royale, ele trabalhou muitos anos separando briga na portaria de boates bem mais pesadas. Foi ali que pegou reflexo para cortar ataque vindo de qualquer lado e aprendeu a resolver problema no braço usando um cassetete firme.
- **Cap. 3 — Código de Serviço** *(Conquista: Quebrando a Banca — Vença o Rei Tigre com menos de 20% de HP usando o Segurança)*  
  Quando as luzes ficaram vermelhas, metade da segurança correu pelos fundos. Ele continuou firme no posto. Os donos do cassino mal sabiam seu nome, mas em vinte anos de profissão ele nunca tinha abandonado um turno pela metade, e não seria um tigre furioso que mudaria isso.
- **Cap. 4 — Aposentadoria Adiantada** *(Secreta: Manutenção Preventiva — Vença a Máquina Caça-Níquel causando dano apenas com o Cassetete Tático)*  
  Ele nunca gostou de arma de fogo. Achava barulhenta demais e dizia que só estragava o carpete. Quando desmontou a Máquina Caça-Níquel na base do cassetete, tirou o crachá do uniforme, deixou em cima das peças quebradas e foi embora sem bater o ponto.

---

## 4. Notas de Integração para Programação
- **`#128` (`MetaProgress.cs` / `ShopPanel.cs`):** consumir `layer1_global_upgrades` e `layer2_characters[*].unlock_cost_dollars` / `passive_costs_by_level` (removendo o antigo upgrade `Barman`).
- **`#130` (Conquistas):** adicionar os 3 contadores persistentes (`drinks_bought_total`, `shop_dollars_spent_total`, `enemies_killed_total`) para as conquistas de desbloqueio gratuito `unlock_barman_cliente_recorrente`, `unlock_patricinha_cartao_sem_limite` e `unlock_seguranca_hora_extra`.
- **`#131` (`CodexUI` — aba *Personagens & Lore*):** carregar os 16 textos de `layer2_characters[*].lore_chapters` mantendo os Capítulos 4 ocultos (`???`) até o desbloqueio das respectivas conquistas secretas.
