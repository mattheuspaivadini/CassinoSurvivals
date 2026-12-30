using System;
using System.Collections.Generic;
using Godot;

/// <summary>Abas do Almanaque do Cassino (issues #61 e #116).</summary>
public enum CodexCategory
{
    EnemiesAndBosses = 0,
    Weapons = 1,
    Passives = 2,
    Drinks = 3,
    ExternalShop = 4,
    Stations = 5,
    UpgradeCombos = 6,
    Evolutions = 7,
}

/// <summary>
/// Estado de descoberta de uma entrada no Almanaque:
/// Locked = nunca visto (???), Seen = 1º encontro de inimigo/boss (silhueta + nome), Unlocked = ficha completa.
/// </summary>
public enum CodexUnlockState
{
    Locked = 0,
    Seen = 1,
    Unlocked = 2,
}

/// <summary>Definição imutável de uma entrada do Almanaque do Cassino.</summary>
public sealed class CodexEntry
{
    public string Id { get; init; }
    public CodexCategory Category { get; init; }
    public string Name { get; init; }
    public string Subtitle { get; init; }
    public string IconPath { get; init; }
    /// <summary>Caminho dinâmico opcional (ex.: molduras evolutivas da Loja Externa conforme o nível atual).</summary>
    public Func<string> IconPathProvider { get; init; }
    /// <summary>Se > 0, recorta o 1º frame (FrameW x FrameH) da spritesheet como retrato em pixel art.</summary>
    public int FrameW { get; init; }
    public int FrameH { get; init; }
    public Color IconTint { get; init; } = Colors.White;
    public bool StartsUnlocked { get; init; }
    public bool SupportsSilhouette { get; init; }
    public EnemyKind? PreviewEnemyKind { get; init; }
    public BossKind? PreviewBossKind { get; init; }
    public string PreviewWeaponPath { get; init; }
    public WeaponEvolutionId? PreviewEvolutionId { get; init; }
    public Func<string> StatsProvider { get; init; }
    public string Description { get; init; }
}

/// <summary>
/// Catálogo oficial do Almanaque do Cassino (61 entradas: 11 inimigos/bosses, 13 armas, 12 passivas,
/// 13 evoluções de armas e 12 itens do cassino). Estatísticas são lidas dinamicamente dos recursos e regras atuais.
/// </summary>
public static class CodexCatalog
{
    public const string GoldenVariantId = "enemy_golden";

    static readonly List<CodexEntry> all = BuildAll();
    static readonly Dictionary<string, CodexEntry> byId = BuildIndex(all);

    public static IReadOnlyList<CodexEntry> All => all;
    public static int TotalCount => all.Count;

    public static CodexEntry Get(string id) =>
        !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out var e) ? e : null;

    public static List<CodexEntry> ByCategory(CodexCategory category)
    {
        var list = new List<CodexEntry>(16);
        for (int i = 0; i < all.Count; i++)
            if (all[i].Category == category) list.Add(all[i]);
        return list;
    }

    public static string CategoryName(CodexCategory category) => category switch
    {
        CodexCategory.EnemiesAndBosses => "INIMIGOS",
        CodexCategory.Weapons => "ARMAS",
        CodexCategory.Passives => "PASSIVAS",
        CodexCategory.Evolutions => "EVOLUÇÕES",
        CodexCategory.Drinks => "BEBIDAS",
        CodexCategory.ExternalShop => "LOJA",
        CodexCategory.Stations => "ESTAÇÕES",
        _ => "COMBOS",
    };

    /// <summary>Mapeia qualquer EnemyData de runtime (incluindo clones Dourados) ao seu ID no Almanaque.</summary>
    public static string EnemyIdFor(EnemyData data)
    {
        if (data == null) return null;
        return data.Behavior switch
        {
            EnemyBehavior.Rainha => "boss_rainha",
            EnemyBehavior.Rei => "boss_rei",
            EnemyBehavior.MaquinaCacaNiquel => "boss_maquina",
            EnemyBehavior.Espadas => "enemy_espadas",
            EnemyBehavior.Ouros => "enemy_ouros",
            EnemyBehavior.Copas => "enemy_copas",
            EnemyBehavior.Paus => "enemy_paus",
            EnemyBehavior.Chase when data.Explodes => "enemy_garrafa",
            EnemyBehavior.Chase when data.SplitEnemy != null => "enemy_fichona",
            EnemyBehavior.Chase when data.EnemyName != null && data.EnemyName.Contains("Coraçãozinho", StringComparison.OrdinalIgnoreCase) => null,
            EnemyBehavior.Chase => "enemy_ficha",
            _ => null,
        };
    }

    /// <summary>Mapeia qualquer WeaponData oficial ao seu ID no Almanaque.</summary>
    public static string WeaponIdFor(WeaponData data)
    {
        if (data == null) return null;
        string key = ((data.WeaponName ?? string.Empty) + " " + (data.ResourcePath ?? string.Empty)).ToLowerInvariant();
        if (key.Contains("revolver") || key.Contains("revólver")) return "weapon_revolver";
        if (key.Contains("escopeta") || key.Contains("shotgun")) return "weapon_escopeta";
        if (key.Contains("m4")) return "weapon_m4";
        if (key.Contains("ak47") || key.Contains("ak-47")) return "weapon_ak47";
        if (key.Contains("metralhadora") || key.Contains("machine") || key.Contains("smg")) return "weapon_machinegun";
        if (key.Contains("sniper")) return "weapon_sniper";
        if (key.Contains("rifle") || key.Contains("lancadados") || key.Contains("fuzil")) return "weapon_rifle";
        if (key.Contains("pistola")) return "weapon_pistola";
        // #110: armas explosivas/área.
        if (key.Contains("bomba") || key.Contains("pavio")) return "weapon_bomba";
        if (key.Contains("ficha-mina") || key.Contains("fichamina")) return "weapon_ficha_mina";
        if (key.Contains("coquetel") || key.Contains("molotov")) return "weapon_coquetel";
        // #111: armas de retorno e melee.
        if (key.Contains("bolsa vip") || key.Contains("boomerang")) return "weapon_boomerang";
        if (key.Contains("cassetete") || key.Contains("melee")) return "weapon_melee_arc";
        return null;
    }

    public static string PassiveIdFor(Passive p) => $"passive_{(int)p}";

    public static string EvolutionIdFor(WeaponEvolutionId id) =>
        id == WeaponEvolutionId.None ? null : $"evo_{id.ToString().ToLowerInvariant()}";

    static Dictionary<string, CodexEntry> BuildIndex(List<CodexEntry> entries)
    {
        var map = new Dictionary<string, CodexEntry>(entries.Count, StringComparer.Ordinal);
        for (int i = 0; i < entries.Count; i++) map[entries[i].Id] = entries[i];
        return map;
    }

    static List<CodexEntry> BuildAll()
    {
        var list = new List<CodexEntry>(64);

        // ---------- 1. Inimigos & Bosses (11 entradas) ----------
        list.Add(MakeEnemyEntry(
            "enemy_ficha", "Ficha", "Inimigo Comum · Ato 1+",
            EnemyKind.Ficha,
            "res://assets/Dicehead and Casino Asset Pack/Enemies/Poker_Chip/Poker_Chip_Chase.png", 32, 32,
            "Inimigo padrão ágil. Usa flanqueamento para cercar o jogador em vez de marchar em fila única.\n\nRecompensa: até $1 (rateado pelo orçamento de $ da fase; também pode dropar cura, pontos ou bebidas)."));

        list.Add(MakeEnemyEntry(
            "enemy_fichona", "Fichona", "Tanque · Ato 1+",
            EnemyKind.Fichona,
            "res://assets/Dicehead and Casino Asset Pack/Enemies/Poker_Chip_Boss/Boss_Chase.png", 64, 64,
            "Tanque lento de alto HP. Ao morrer ativa o Troco e se divide em 3–4 Fichas comuns (que valem $0 e não soltam drop).\n\nDica: mantenha distância ao finalizar para não ser cercado pelo Troco."));

        list.Add(MakeEnemyEntry(
            "enemy_garrafa", "Garrafa de Champanhe", "Explosivo · Ato 1+",
            EnemyKind.Champanhe,
            "res://assets/Dicehead and Casino Asset Pack/Enemies/Bottle/Bottle_Chase.png", 32, 32,
            "Corre direto no jogador; ao chegar perto, telegrafa por 0,5s e explode deixando uma poça ácida de dano contínuo por 4s (6s na versão Dourada).\n\nDica: abata à distância antes que acione o pavio."));

        list.Add(MakeEnemyEntry(
            "enemy_espadas", "Carta de Espadas (♠)", "Naipe · Investida",
            EnemyKind.CartaEspadas,
            "res://assets/sprites/spritesheet_encapuzado_frente.png", 40, 40,
            "Acompanha o jogador e telegrafa uma faixa vermelha reta (0,6s) antes de disparar em investida veloz.\n\nDica: dê um passo lateral ou Dash perpendicular à faixa vermelha."));

        list.Add(MakeEnemyEntry(
            "enemy_ouros", "Carta de Ouros (♦)", "Naipe · Atirador",
            EnemyKind.CartaOuros,
            "res://assets/sprites/spritesheet_losango_frente.png", 40, 40,
            "Mantém distância segura e dispara projéteis periodicamente contra o jogador.\n\nDica: use obstáculos da arena para quebrar a linha de tiro enquanto se aproxima."));

        list.Add(MakeEnemyEntry(
            "enemy_paus", "Carta de Paus (♣)", "Naipe · Pesado",
            EnemyKind.CartaPaus,
            "res://assets/sprites/spritesheet_chefe_paus_frente.png", 32, 51,
            "Tanque pesado resistente a empurrão (knockback). Carrega uma investida telegrafada em cone (1,0s) e esmaga o chão com os punhos causando dano em área.\n\nDica: recue para fora do círculo vermelho antes do impacto e use armas de alto dano ou lentidão."));

        list.Add(MakeEnemyEntry(
            "enemy_copas", "Carta de Copas (♥)", "Naipe · Invocadora",
            EnemyKind.CartaCopas,
            "res://assets/sprites/spritesheet_coracao_grande_frente.png", 40, 40,
            "Invoca Coraçõezinhos velozes (HP base 12, até 10 ativos simultaneamente; valem $0). Todos os Coraçõezinhos morrem junto com ela.\n\nDica: priorize eliminar a invocadora para limpar os lacaios de uma vez."));

        list.Add(new CodexEntry
        {
            Id = GoldenVariantId,
            Category = CodexCategory.EnemiesAndBosses,
            Name = "Variante Dourada (VIP)",
            Subtitle = "Elite de qualquer arquétipo",
            IconPath = "res://assets/sprites/ficha_dourada.png",
            IconTint = Colors.White,
            SupportsSilhouette = true,
            StatsProvider = () => "1,8× HP  ·  1,3× Dano  ·  +12% Tamanho  ·  Drop garantido: 1 Ficha + $5",
            Description = "Versão elite com aura dourada e mini-barra de HP acima da cabeça quando ferida. Pode surgir em qualquer um dos 7 arquétipos (a Garrafa Dourada deixa poça ácida de 6s).\n\nÉ a principal fonte de Fichas de Cassino durante as fases normais.",
        });

        list.Add(MakeBossEntry(
            "boss_rainha", "A Rainha", "Boss do Ato 1 · Fase 5",
            BossKind.Rainha, 5,
            "res://assets/sprites/spritesheet_rainha_frente.png", 32, 51,
            "Ágil em média distância: alterna Leque de Cartas, Espiral Real e Guarda da Corte (invoca reforços). Possui Armadura de Boss e Trava de Fase aos 50% de HP (escudo invulnerável + espiral intensa + Espadas), entrando em Fúria com HP baixo."));

        list.Add(MakeBossEntry(
            "boss_rei", "Rei Tigre", "Boss do Ato 2 · Fase 10",
            BossKind.Rei, 10,
            "res://assets/sprites/spritesheet_tigre_frente.png", 32, 51,
            "Combate pesado e agressivo: golpe/salto de Cetro em área, Avanço Soberano (investida até bater e ficar vulnerável) e Decreto (reforços). Possui Armadura de Boss, Trava de Fase aos 50% de HP e onda extra durante a Fúria."));

        list.Add(MakeBossEntry(
            "boss_maquina", "Máquina de Caça-Níquel", "Boss Final do Ato 3 · Fase 15",
            BossKind.MaquinaCacaNiquel, 15,
            "res://assets/sprites/spritesheet_niquel_frente.png", 32, 61,
            "A grande reviravolta após a Fase 14: gira os próprios rolos para atacar — 3 Espadas (rajadas em 8 direções), 3 Bombas (chuva explosiva + poças) ou 3 Fichas (invoca Naipes/Garrafas). Possui 2 Travas de Fase (65% e 35% HP) com grade metálica e Fúria JACKPOT 777."));

        // ---------- 2. Armas Oficiais (13 entradas) ----------
        list.Add(MakeWeaponEntry("weapon_pistola", "res://resources/weapons/PistolaNeon.tres",
            "Arma inicial equilibrada, ágil e com recarga muito rápida (0,95s). Confiável no Ato 1 enquanto você monta sua build."));
        list.Add(MakeWeaponEntry("weapon_revolver", "res://resources/weapons/RevolverHighRoller.tres",
            "Executor single-target de alto impacto por bala e recarga relâmpago (1,05s). Abate Fichas em 1 tiro no Ato 1."));
        list.Add(MakeWeaponEntry("weapon_escopeta", "res://resources/weapons/EscopetaRoyalFlush.tres",
            "Alto risco e maior recompensa: dispara um leque de 6 projéteis que derrete elites e chefes à queima-roupa e controla enxames de perto."));
        list.Add(MakeWeaponEntry("weapon_m4", "res://resources/weapons/M4Tatica.tres",
            "Automática de precisão perfeita (0° de dispersão) e recarga ágil (1,35s). Excelente para manter consistência e focar alvos à distância."));
        list.Add(MakeWeaponEntry("weapon_ak47", "res://resources/weapons/AK47Cassino.tres",
            "Rifle pesado versátil com alto dano por tiro e leve dispersão (4°). Mais poder bruto em médio alcance que a M4, ao custo de recarga mais longa."));
        list.Add(MakeWeaponEntry("weapon_machinegun", "res://resources/weapons/SMGViceCity.tres",
            "Supressão contínua com cadência altíssima e pente de 55 balas. Brilha com passivas de acerto (All-In, Gelo, Calibre Pesado e Mão Quente)."));
        list.Add(MakeWeaponEntry("weapon_rifle", "res://resources/weapons/LancaDados.tres",
            "Atirador de médio-longo alcance com perfuração nativa de 1 inimigo (atinge até 2 alvos). Mais ágil que a Sniper para limpar filas e abater Ouros/Garrafas."));
        list.Add(MakeWeaponEntry("weapon_sniper", "res://resources/weapons/SniperVip.tres",
            "Canhão de corredor: cadência mais lenta em alvo único, mas dano altíssimo com perfuração nativa de 3 inimigos (atinge até 4 em linha — ou 5 com Calibre Pesado)."));
        list.Add(MakeWeaponEntry("weapon_bomba", "res://resources/weapons/BombaDePavio.tres",
            "Arremesso explosivo em linha reta: detona ao tocar inimigo, obstáculo sólido ou alcance máximo (8,5u), causando 85 de dano em raio de 2,4u (Colisão Única respeitada)."));
        list.Add(MakeWeaponEntry("weapon_ficha_mina", "res://resources/weapons/FichaMina.tres",
            "Ficha-mina de proximidade: arremesso curto (3,5u) que assenta no solo, arma em 0,35s e explode com 52 de dano + lentidão de 1s quando um inimigo se aproxima (gatilho 1,1u / explosão 2,2u)."));
        list.Add(MakeWeaponEntry("weapon_coquetel", "res://resources/weapons/CoquetelMolotov.tres",
            "Coquetel incendiário: impacto de 14 de dano + poça aliada verde-esmeralda/ciano (raio 2,0u por 3,5s) que aplica 18 DPS em ticks de 0,4s."));
        list.Add(MakeWeaponEntry("weapon_boomerang", "res://resources/weapons/Boomerang.tres",
            "Bolsa VIP de retorno: 22 de dano na ida e 22 na volta, alcance 9,5u, inverte ao tocar sólido. 1 bolsa em voo por vez com timeout de 1,6s e cooldown mínimo de 1,05s."));
        list.Add(MakeWeaponEntry("weapon_melee_arc", "res://resources/weapons/MeleeArc.tres",
            "Cassetete Tático: golpe em cone frontal com dano 29, empurrão firme e Fôlego de 4 golpes (pausa 1,25s). Cresce +4° de arco e +0,08u de alcance por nível (115°/3,1u Nv 1 → 151°/3,82u Nv 10). Corta projéteis inimigos no arco (cooldown 0,45s)."));

        // ---------- 3. Passivas da Roleta (12 entradas) ----------
        string[] passiveCategories =
        {
            "Projéteis", "Projéteis", "Status", "Status", "Projéteis", "Armas / Slots",
            "Sobrevivência", "Dash", "Bebidas", "Sobrevivência", "Sorte / Dano", "Risco",
        };
        for (int i = 0; i < PassiveCatalog.Count; i++)
        {
            var p = (Passive)i;
            list.Add(new CodexEntry
            {
                Id = PassiveIdFor(p),
                Category = CodexCategory.Passives,
                Name = PassiveCatalog.Name(p),
                Subtitle = $"Passiva Única · {passiveCategories[i]}",
                IconPath = LoungeModalUI.PassiveFramePath(p),
                StatsProvider = () => "Fonte: Mesa de Roleta (Sala de Descanso) · Única por run (sem repetição)",
                Description = PassiveCatalog.Description(p) + ".",
            });
        }

        // ---------- 3b. Evoluções de Armas (13 entradas — geradas a partir de WeaponEvolutionCatalog.All) ----------
        var specs = WeaponEvolutionCatalog.All;
        for (int i = 0; i < specs.Count; i++)
            list.Add(MakeEvolutionEntry(specs[i]));

        // ---------- 4. Bebidas (3 entradas) ----------
        list.Add(new CodexEntry
        {
            Id = "casino_drink_heal",
            Category = CodexCategory.Drinks,
            Name = "Bebida de Cura",
            Subtitle = "Bebida · Balcão do Bar ou Drop (2%)",
            IconPath = "res://assets/molduras/bar/cura.png",
            StartsUnlocked = true,
            StatsProvider = () => $"Efeito base: {DrinkRules.Describe(DrinkType.Heal, 1f)}  ·  Bar: {LoungeRules.BarCost} Ficha",
            Description = "Recupera HP imediatamente (40% base, teto de 70% do HP máx.). Comprada no Bar, fica guardada no inventário para ativar quando quiser com [Z] (máx. 1). Eficiência sobe com Barman e Open Bar.",
        });
        list.Add(new CodexEntry
        {
            Id = "casino_drink_damage",
            Category = CodexCategory.Drinks,
            Name = "Bebida de Dano",
            Subtitle = "Bebida · Balcão do Bar ou Drop (2%)",
            IconPath = "res://assets/molduras/bar/dano.png",
            StartsUnlocked = true,
            StatsProvider = () => $"Efeito base: {DrinkRules.Describe(DrinkType.Damage, 1f)}  ·  Bar: {LoungeRules.BarCost} Ficha",
            Description = "Concede +35% de dano (multiplicando o nível da arma) e +15% de chance de crítico durante 30s. Comprada no Bar, fica guardada no inventário para ativar em combate com [X] (máx. 1).",
        });
        list.Add(new CodexEntry
        {
            Id = "casino_drink_speed",
            Category = CodexCategory.Drinks,
            Name = "Bebida de Velocidade",
            Subtitle = "Bebida · Balcão do Bar ou Drop (2%)",
            IconPath = "res://assets/molduras/bar/velocidade.png",
            StartsUnlocked = true,
            StatsProvider = () => $"Efeito base: {DrinkRules.Describe(DrinkType.Speed, 1f)}  ·  Bar: {LoungeRules.BarCost} Ficha",
            Description = "Aumenta velocidade de movimento (+22%, extrapolando até +70%), cadência de tiro (+22%) e reduz o tempo de recarga (-20%) por 30s. Comprada no Bar, fica guardada para ativar com [C] (máx. 1).",
        });

        // ---------- 5. Estações da Sala de Descanso (4 entradas) ----------
        list.Add(new CodexEntry
        {
            Id = "casino_station_bar",
            Category = CodexCategory.Stations,
            Name = "Balcão do Bar",
            Subtitle = "Estação da Sala de Descanso",
            IconPath = "res://assets/molduras/bar/dano.png",
            StartsUnlocked = true,
            StatsProvider = () => $"Custo: {LoungeRules.BarCost} Ficha  ·  Uso livre na sala",
            Description = "Permite comprar Bebida de Cura [Z], Dano [X] ou Velocidade [C] e guardar até 1 de cada no inventário para ativar na hora certa em combate. Sair antes de comprar não cobra ficha.",
        });
        list.Add(new CodexEntry
        {
            Id = "casino_station_upgrades",
            Category = CodexCategory.Stations,
            Name = "Caça-níquel de Melhorias",
            Subtitle = "Estação da Sala de Descanso",
            IconPath = "res://assets/molduras/o_que/dano.png",
            StartsUnlocked = true,
            StatsProvider = () => $"Custo: {LoungeRules.UpgradeSlotCost} Ficha  ·  3 rolos (5% a 30% permanentes na run)",
            Description = "Sorteia 3 rolos: QUEM? (30% Jogador ou 70% Arma Slot 1 / Slot 2), O QUÊ? (HP Máx., Velocidade, Recarga do Dash para o Jogador; Dano, Balas no Pente ou Vel. de Recarga para a Arma) e QUANTO? (5% a 30%; Velocidade e Recargas aplicam escala 0,75x e curva hiperbólica). Stats no teto saem do sorteio automaticamente. Veja todos os combos na aba COMBOS!",
        });
        list.Add(new CodexEntry
        {
            Id = "casino_station_weapons",
            Category = CodexCategory.Stations,
            Name = "Caça-níquel de Armas",
            Subtitle = "Estação da Sala de Descanso",
            IconPath = "res://assets/molduras/armas/pistola.png",
            StartsUnlocked = true,
            StatsProvider = () => $"Custo: {LoungeRules.WeaponSlotCost} Fichas  ·  Reroll: +{SlotMachineUI.RerollCost} Ficha  ·  Reciclar: +1 Nível",
            Description = "Sorteia 3 rolos entre as 13 armas oficiais com peso 2,2× para armas já equipadas (1x = +1 nv, 2x = +2 nv, 3x Jackpot = +3 nv). Você pode escolher 1 arma, pagar +1 Ficha para dar Reroll, usar Reciclar Giro (+1 Nível em uma arma equipada) ou recusar. Ao trocar uma arma com os 2 slots cheios, entra pelo maior valor entre o Piso do Ato (Nv 1/2/3) e a Herança de 70%. Armas compatíveis com suas passivas exibem o selo ◆ SINERGIA ATIVA.",
        });
        list.Add(new CodexEntry
        {
            Id = "casino_station_roulette",
            Category = CodexCategory.Stations,
            Name = "Mesa de Roleta",
            Subtitle = "Estação da Sala de Descanso",
            IconPath = "res://assets/molduras/roleta/777.png",
            StartsUnlocked = true,
            StatsProvider = () => $"Custo: {LoungeRules.RouletteMinCost}–{LoungeRules.RouletteMaxCost} Fichas  ·  Máx. {LoungeRules.RouletteMaxPerRoom}/sala ({LoungeRules.RouletteMinRunLimit}–{LoungeRules.RouletteMaxRunLimit}/run)",
            Description = "Sorteia 3 Passivas Únicas distintas que você ainda não possui e permite escolher 1 para o resto da run. Passivas que fecham evolução com alguma arma equipada recebem +25% de peso no sorteio e exibem o selo ◆ EVOLUI: [Arma].",
        });

        // ---------- 6. Habilidades da Loja Externa (5 entradas com molduras evolutivas) ----------
        string[] metaDetails =
        {
            "Aumenta permanentemente seu HP máximo em todas as runs normais (+8% por nível, até +40% no Nv 5). Desativado no Modo Hardcore.",
            "Soma +5% de dano por nível na camada de bônus de todas as armas (até +25% no Nv 5). Desativado no Modo Hardcore.",
            "Revive 1 vez de forma garantida já no Nv 1 ao zerar o HP, voltando com 20%–65% de HP, pulso limpa-projéteis e 1,5s de invulnerabilidade. Desativado no Modo Hardcore.",
            "Amplia em +8% por nível a eficiência de todas as Bebidas (até +40% no Nv 5; acumula com Open Bar até +90%). Desativado no Modo Hardcore.",
            "Eleva sua linha nas Tabelas A e B de Sorte (Nv 0 → Nv 5) e aumenta em +5%/nível a chance de drops de cura e bebida no chão. Travada no Nv 0 no Modo Hardcore.",
        };
        for (int i = 0; i < MetaProgress.Names.Length; i++)
        {
            var upg = (MetaProgress.Upgrade)i;
            int idx = i;
            list.Add(new CodexEntry
            {
                Id = $"casino_meta_{upg.ToString().ToLowerInvariant()}",
                Category = CodexCategory.ExternalShop,
                Name = MetaProgress.Names[idx],
                Subtitle = "Loja Externa · Upgrade Permanente ($) · Nv 0 → Nv 5",
                IconPath = ShopPanel.UpgradeFramePath(upg, 1),
                IconPathProvider = () => ShopPanel.UpgradeFramePath(upg, Mathf.Max(1, MetaProgress.Level(upg))),
                StartsUnlocked = true,
                StatsProvider = () =>
                {
                    int lvl = MetaProgress.Level(upg);
                    int nextCost = MetaProgress.NextCost(upg);
                    string costStr = nextCost < 0 ? "NÍVEL MÁXIMO" : $"Próximo nível: ${nextCost}";
                    return $"Seu nível: Nv {lvl}/{MetaProgress.MaxLevel}  ·  {MetaProgress.Descriptions[idx]}  ·  {costStr}";
                },
                Description = metaDetails[idx],
            });
        }

        return list;
    }

    static CodexEntry MakeEnemyEntry(string id, string name, string subtitle, EnemyKind kind, string iconPath, int frameW, int frameH, string description)
    {
        return new CodexEntry
        {
            Id = id,
            Category = CodexCategory.EnemiesAndBosses,
            Name = name,
            Subtitle = subtitle,
            IconPath = iconPath,
            FrameW = frameW,
            FrameH = frameH,
            SupportsSilhouette = true,
            PreviewEnemyKind = kind,
            StatsProvider = () =>
            {
                var d = EnemyCatalog.Load(kind);
                if (d == null) return string.Empty;
                string reward = d.Dollars > 0 ? $"até ${d.Dollars} (rateio da fase)" : "$0";
                return $"HP base: {d.MaxHp:0}  ·  Dano contato: {d.ContactDamage:0}  ·  Vel.: {d.MoveSpeed:0.0} u/s  ·  Recompensa: {reward}";
            },
            Description = description,
        };
    }

    static CodexEntry MakeBossEntry(string id, string name, string subtitle, BossKind boss, int stage, string iconPath, int frameW, int frameH, string description)
    {
        return new CodexEntry
        {
            Id = id,
            Category = CodexCategory.EnemiesAndBosses,
            Name = name,
            Subtitle = subtitle,
            IconPath = iconPath,
            FrameW = frameW,
            FrameH = frameH,
            SupportsSilhouette = true,
            PreviewBossKind = boss,
            StatsProvider = () =>
            {
                var s = CampaignRules.ForStage(stage);
                float effectiveHp = s.BossHp * DifficultyRules.BossHpScale;
                string reward = s.BossChips > 0
                    ? $"{s.BossChips} Fichas + ${s.BossDollars}"
                    : $"${s.BossDollars} + Vitória";
                return $"HP campanha: {effectiveHp:N0}  ·  Teto DPS: {s.BossDpsCap:0}/s  ·  Recompensa: {reward}";
            },
            Description = description,
        };
    }

    static CodexEntry MakeWeaponEntry(string id, string weaponTresPath, string roleDescription)
    {
        var loaded = ResourceLoader.Exists(weaponTresPath) ? GD.Load<WeaponData>(weaponTresPath) : null;
        string weaponName = loaded?.WeaponName ?? id;
        string baseStats = string.Empty;
        if (loaded != null)
        {
            float rate = 1f / Mathf.Max(0.01f, loaded.FireInterval);
            string dmg = loaded.ProjectilesPerShot > 1 ? $"{loaded.ProjectilesPerShot}×{loaded.BaseDamage:0.#}" : $"{loaded.BaseDamage:0.#}";
            string pierce = loaded.PierceCount > 0 ? $"  ·  Perfuração: {loaded.PierceCount}" : string.Empty;
            baseStats = $"Base Nv 1: Dano {dmg}  ·  Pente {loaded.BaseMagazine}  ·  {rate:0.0}/s  ·  Recarga {loaded.BaseReloadTime:0.##}s{pierce}";
        }
        return new CodexEntry
        {
            Id = id,
            Category = CodexCategory.Weapons,
            Name = weaponName,
            Subtitle = "Arma Oficial · Evolução Nv 1 → Nv 10",
            IconPath = SlotMachineUI.WeaponFramePath(loaded),
            PreviewWeaponPath = weaponTresPath,
            StatsProvider = () => baseStats,
            Description = roleDescription + "\n\nEvolução: +10% dano, +10% pente e -4% recarga por nível (teto -36%). Marco Nv 5: +15% cadência. Marco Nv 10 (Arma Dourada): +20% dano extra (210% do base) e brilho dourado.",
        };
    }

    static CodexEntry MakeEvolutionEntry(WeaponEvolutionSpec spec)
    {
        var baseWeapon = !string.IsNullOrEmpty(spec.WeaponResourcePath) && ResourceLoader.Exists(spec.WeaponResourcePath)
            ? GD.Load<WeaponData>(spec.WeaponResourcePath)
            : null;
        string baseName = !string.IsNullOrEmpty(baseWeapon?.WeaponName) ? baseWeapon.WeaponName : spec.BaseWeaponDisplayName;
        string passiveName = PassiveCatalog.Name(spec.RequiredPassive);
        string fallbackIcon = SlotMachineUI.WeaponFramePath(baseWeapon);
        var evoId = spec.Id;

        return new CodexEntry
        {
            Id = EvolutionIdFor(spec.Id),
            Category = CodexCategory.Evolutions,
            Name = spec.EvolvedName,
            Subtitle = $"Forma Evoluída · Nv {WeaponEvolutionCatalog.MinEvolutionLevel}+ + Passiva",
            IconPath = fallbackIcon,
            IconPathProvider = () =>
            {
                string custom = WeaponEvolutionCatalog.GetEvolvedSpritePath(evoId);
                if (!string.IsNullOrEmpty(custom) &&
                    (ResourceLoader.Exists(custom) || System.IO.File.Exists(ProjectSettings.GlobalizePath(custom))))
                    return custom;
                return fallbackIcon;
            },
            PreviewEvolutionId = spec.Id,
            StatsProvider = () => $"Arma Base: {baseName}  ·  Passiva: {passiveName}  ·  Requisito: Nv {WeaponEvolutionCatalog.MinEvolutionLevel}+",
            Description =
                $"[color=#8FEFFF][b]RECEITA:[/b][/color] {baseName} (Nv {WeaponEvolutionCatalog.MinEvolutionLevel}+) + {passiveName}.\n\n" +
                $"[color=#FFD633][b]EFEITO:[/b][/color] {spec.MechanicalEffect}\n\n" +
                $"[color=#C480FF][b]EQUILÍBRIO:[/b][/color] {spec.BalanceGuard}\n\n" +
                $"[color=#B8B0D4]Regra: ativa automaticamente ao atingir Nv {WeaponEvolutionCatalog.MinEvolutionLevel}+ com a passiva equipada e permanece ativa nessa instância mesmo que a passiva seja substituída depois. Se trocar a arma e comprar outra igual mais tarde, precisará da passiva novamente no Nv {WeaponEvolutionCatalog.MinEvolutionLevel}+.[/color]",
        };
    }
}
