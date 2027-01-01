using System;
using System.Collections.Generic;

/// <summary>Categorias de exibição das Conquistas (Seções 8 e 13 da especificação).</summary>
public enum AchievementCategory
{
    CombatAndMastery = 0,
    CharacterAndLore = 1,
    Secret = 2,
}

/// <summary>Tipo de Voucher da Loja de Personagens concedido por conquistas (issue #130).</summary>
public enum VoucherKind
{
    None = 0,
    /// <summary>Voucher Grátis da Loja: vale para 1 nível de qualquer upgrade elegível (Camada 1 ou 2).</summary>
    General = 1,
    /// <summary>Voucher de Passiva de Personagem: vale para 1 nível de Passiva Exclusiva (Camada 2).</summary>
    CharacterPassive = 2,
}

/// <summary>Definição imutável de uma Conquista (Checkpoint 8 ou 9).</summary>
public sealed class AchievementDef
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    public AchievementCategory Category { get; init; }
    /// <summary>"8" ou "9".</summary>
    public string Checkpoint { get; init; }
    /// <summary>Título de perfil concedido ao desbloquear (Checkpoint 9 / #146), ou null.</summary>
    public string RewardTitle { get; init; }
    public int RewardDollars { get; init; }
    public VoucherKind RewardVoucher { get; init; } = VoucherKind.None;
    /// <summary>ID do capítulo de Lore desbloqueado (ex.: "lore_dicehead_2"), ou null.</summary>
    public string UnlockLoreChapterId { get; init; }
    /// <summary>Personagem associado (ex.: "dicehead", "barman", "patricinha", "seguranca"), ou null.</summary>
    public string CharacterId { get; init; }
    /// <summary>Meta numérica de progresso (1 para conquistas binárias; 150 em Dose Letal, 22 em Herdeira, 100 em Linha de Frente).</summary>
    public int ProgressTarget { get; init; } = 1;
    public bool IsSecret { get; init; }

    /// <summary>True quando possui recompensa resgatável em $ ou Voucher no Almanaque.</summary>
    public bool HasClaimableReward => RewardDollars > 0 || RewardVoucher != VoucherKind.None;
}

/// <summary>Missão acumulativa de desbloqueio gratuito de personagem definida na issue #125 (alternativa à compra por $1.200).</summary>
public sealed class CharacterUnlockMissionDef
{
    public string Id { get; init; }
    public string CharacterId { get; init; }
    public string Name { get; init; }
    public string Goal { get; init; }
    public string MetricKey { get; init; }
    public int Target { get; init; }
}

/// <summary>
/// Catálogo oficial de Conquistas (21 do Checkpoint 8 — issue #130 + 6 do Checkpoint 9 — issue #146 = 27 total)
/// e das 3 missões acumulativas de desbloqueio gratuito de personagens (issue #125).
/// Segue o padrão de <see cref="CodexCatalog"/>: definições imutáveis indexadas por ID, sem estado mutável.
/// </summary>
public static class AchievementCatalog
{
    public const int HerdeiraTarget = 22;
    public const int DoseLetalTarget = 150;
    public const int LinhaDeFrenteTarget = 100;
    public const int ClientesSatisfeitosMinDrinks = 10;
    public const int TrocoEmDobroTargetDollars = 600;
    public const int ReciclagemTargetCount = 3;
    public const float QuebrandoABancaMaxHpFraction = 0.20f;
    public const int CaraECoragemMaxWeaponLevel = 2;

    static readonly List<AchievementDef> all = BuildAll();
    static readonly Dictionary<string, AchievementDef> byId = BuildIndex(all);
    static readonly List<AchievementDef> checkpoint8 = all.FindAll(a => a.Checkpoint == "8");
    static readonly List<AchievementDef> checkpoint9 = all.FindAll(a => a.Checkpoint == "9");
    static readonly List<CharacterUnlockMissionDef> unlockMissions = BuildUnlockMissions();
    static readonly Dictionary<string, CharacterUnlockMissionDef> unlockMissionById = BuildUnlockMissionIndex(unlockMissions);

    public static IReadOnlyList<AchievementDef> All => all;
    public static IReadOnlyList<AchievementDef> Checkpoint8 => checkpoint8;
    public static IReadOnlyList<AchievementDef> Checkpoint9 => checkpoint9;
    public static int Checkpoint8Count => checkpoint8.Count;
    public static int Checkpoint9Count => checkpoint9.Count;
    public static int TotalCount => all.Count;

    public static IReadOnlyList<CharacterUnlockMissionDef> UnlockMissions => unlockMissions;

    public static AchievementDef Get(string id) =>
        !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out var d) ? d : null;

    public static CharacterUnlockMissionDef GetUnlockMission(string id) =>
        !string.IsNullOrEmpty(id) && unlockMissionById.TryGetValue(id, out var m) ? m : null;

    public static CharacterUnlockMissionDef GetUnlockMissionForCharacter(string characterId)
    {
        if (string.IsNullOrEmpty(characterId)) return null;
        for (int i = 0; i < unlockMissions.Count; i++)
            if (string.Equals(unlockMissions[i].CharacterId, characterId, StringComparison.Ordinal))
                return unlockMissions[i];
        return null;
    }

    public static AchievementDef GetByLoreChapter(string loreChapterId)
    {
        if (string.IsNullOrEmpty(loreChapterId)) return null;
        for (int i = 0; i < all.Count; i++)
            if (string.Equals(all[i].UnlockLoreChapterId, loreChapterId, StringComparison.Ordinal))
                return all[i];
        return null;
    }

    public static List<AchievementDef> ByCategory(AchievementCategory category, string checkpoint = null)
    {
        var list = new List<AchievementDef>(10);
        for (int i = 0; i < all.Count; i++)
        {
            var a = all[i];
            if (a.Category != category) continue;
            if (checkpoint != null && a.Checkpoint != checkpoint) continue;
            list.Add(a);
        }
        return list;
    }

    public static string CategoryName(AchievementCategory category) => category switch
    {
        AchievementCategory.CombatAndMastery => "Combate & Maestria",
        AchievementCategory.CharacterAndLore => "Personagem & Lore",
        _ => "Secretas",
    };

    public static string VoucherName(VoucherKind kind) => kind switch
    {
        VoucherKind.General => "1 Voucher Grátis",
        VoucherKind.CharacterPassive => "1 Voucher de Passiva",
        _ => string.Empty,
    };

    public static string FormatRewardSummary(AchievementDef def)
    {
        if (def == null) return string.Empty;
        var parts = new List<string>(3);
        if (def.RewardDollars > 0) parts.Add($"+${def.RewardDollars}");
        if (def.RewardVoucher != VoucherKind.None) parts.Add(VoucherName(def.RewardVoucher));
        if (!string.IsNullOrEmpty(def.UnlockLoreChapterId)) parts.Add("Capítulo de Lore");
        return parts.Count > 0 ? string.Join(" · ", parts) : "Concluída";
    }

    static Dictionary<string, AchievementDef> BuildIndex(List<AchievementDef> list)
    {
        var map = new Dictionary<string, AchievementDef>(list.Count, StringComparer.Ordinal);
        for (int i = 0; i < list.Count; i++) map[list[i].Id] = list[i];
        return map;
    }

    static Dictionary<string, CharacterUnlockMissionDef> BuildUnlockMissionIndex(List<CharacterUnlockMissionDef> list)
    {
        var map = new Dictionary<string, CharacterUnlockMissionDef>(list.Count, StringComparer.Ordinal);
        for (int i = 0; i < list.Count; i++) map[list[i].Id] = list[i];
        return map;
    }

    static List<CharacterUnlockMissionDef> BuildUnlockMissions() => new List<CharacterUnlockMissionDef>(3)
    {
        new CharacterUnlockMissionDef
        {
            Id = "unlock_barman_cliente_recorrente",
            CharacterId = "barman",
            Name = "Cliente Recorrente",
            Goal = "Compre 50 bebidas (acumulado).",
            MetricKey = "drinks_bought_total",
            Target = 50,
        },
        new CharacterUnlockMissionDef
        {
            Id = "unlock_patricinha_cartao_sem_limite",
            CharacterId = "patricinha",
            Name = "Cartão Sem Limite",
            Goal = "Gaste 3.000 $ na Loja (acumulado).",
            MetricKey = "shop_dollars_spent_total",
            Target = 3000,
        },
        new CharacterUnlockMissionDef
        {
            Id = "unlock_seguranca_hora_extra",
            CharacterId = "seguranca",
            Name = "Hora Extra",
            Goal = "Abata 3.000 inimigos (acumulado).",
            MetricKey = "enemies_killed_total",
            Target = 3000,
        },
    };

    static List<AchievementDef> BuildAll()
    {
        var list = new List<AchievementDef>(27);

        // =========================================================================
        // Checkpoint 8 — 6 Conquistas de Combate & Maestria (Visíveis)
        // =========================================================================
        list.Add(new AchievementDef
        {
            Id = "ach_alquimista_do_cassino",
            Name = "Alquimista do Cassino",
            Description = "Desbloqueie sua primeira Evolução de Arma (Nv 5 + Passiva).",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 150,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_cortem_a_cabeca",
            Name = "Cortem a Cabeça!",
            Description = "Vença A Rainha.",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "8",
            RewardTitle = "[Xeque-Mate]",
            RewardDollars = 100,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_plataforma_nova",
            Name = "Plataforma Nova",
            Description = "Vença o Rei Tigre.",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "8",
            RewardTitle = "[Tigrinho Não Dá Prejuízo]",
            RewardDollars = 150,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_fora_de_servico",
            Name = "Fora de Serviço",
            Description = "Vença a Máquina Caça-Níquel.",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "8",
            RewardTitle = "[Sem Troco]",
            RewardDollars = 200,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_intocavel",
            Name = "Intocável",
            Description = "Derrote qualquer Chefe de Ato sem sofrer dano.",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "8",
            RewardTitle = "[Intocável]",
            RewardDollars = 0,
            RewardVoucher = VoucherKind.General,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_sem_rede_seguranca",
            Name = "Sem Rede de Segurança",
            Description = "Vença a Fase 15 no Modo Hardcore.",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "8",
            RewardTitle = "[Hardcore ★]",
            RewardDollars = 400,
            IsSecret = false,
        });

        // =========================================================================
        // Checkpoint 8 — 8 Conquistas de Personagem & Lore (Visíveis)
        // =========================================================================
        list.Add(new AchievementDef
        {
            Id = "ach_primeira_aposta",
            Name = "Primeira Aposta",
            Description = "Vença o Ato 1 com o Dicehead.",
            Category = AchievementCategory.CharacterAndLore,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 100,
            UnlockLoreChapterId = "lore_dicehead_2",
            CharacterId = "dicehead",
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_rodada_dupla",
            Name = "Rodada Dupla",
            Description = "Vença o Ato 2 com o Dicehead.",
            Category = AchievementCategory.CharacterAndLore,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 150,
            UnlockLoreChapterId = "lore_dicehead_3",
            CharacterId = "dicehead",
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_dose_letal",
            Name = "Dose Letal",
            Description = "Elimine 150 inimigos com poças de Coquetel Molotov usando o Barman.",
            Category = AchievementCategory.CharacterAndLore,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 150,
            UnlockLoreChapterId = "lore_barman_2",
            CharacterId = "barman",
            ProgressTarget = DoseLetalTarget,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_clientes_satisfeitos",
            Name = "Clientes Satisfeitos",
            Description = "Complete a Fase 15 com o Barman tendo usado 10+ bebidas na run.",
            Category = AchievementCategory.CharacterAndLore,
            Checkpoint = "8",
            RewardTitle = "[Mestre do Bar]",
            RewardDollars = 0,
            RewardVoucher = VoucherKind.General,
            UnlockLoreChapterId = "lore_barman_3",
            CharacterId = "barman",
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_troco_em_dobro",
            Name = "Troco em Dobro",
            Description = "Junte 600 $ em uma única run jogando com a Patricinha.",
            Category = AchievementCategory.CharacterAndLore,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 180,
            UnlockLoreChapterId = "lore_patricinha_2",
            CharacterId = "patricinha",
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_herdeira",
            Name = "Herdeira",
            Description = "Compre todas as passivas e armas jogando com a Patricinha.",
            Category = AchievementCategory.CharacterAndLore,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 0,
            RewardVoucher = VoucherKind.General,
            UnlockLoreChapterId = "lore_patricinha_3",
            CharacterId = "patricinha",
            ProgressTarget = HerdeiraTarget,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_linha_de_frente",
            Name = "Linha de Frente",
            Description = "Corte 100 projéteis inimigos com o Cassetete Tático usando o Segurança.",
            Category = AchievementCategory.CharacterAndLore,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 180,
            UnlockLoreChapterId = "lore_seguranca_2",
            CharacterId = "seguranca",
            ProgressTarget = LinhaDeFrenteTarget,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_quebrando_a_banca",
            Name = "Quebrando a Banca",
            Description = "Vença o Rei Tigre com menos de 20% de HP usando o Segurança.",
            Category = AchievementCategory.CharacterAndLore,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 200,
            UnlockLoreChapterId = "lore_seguranca_3",
            CharacterId = "seguranca",
            IsSecret = false,
        });

        // =========================================================================
        // Checkpoint 8 — 7 Conquistas Secretas (???)
        // =========================================================================
        list.Add(new AchievementDef
        {
            Id = "ach_casa_sempre_vence",
            Name = "A Casa Sempre Vence",
            Description = "Vença a Máquina Caça-Níquel usando o Dicehead.",
            Category = AchievementCategory.Secret,
            Checkpoint = "8",
            RewardTitle = "[Carta na Manga]",
            RewardDollars = 0,
            RewardVoucher = VoucherKind.CharacterPassive,
            UnlockLoreChapterId = "lore_dicehead_4",
            CharacterId = "dicehead",
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_alcoolizado",
            Name = "Alcoolizado",
            Description = "Com o Barman equipado + passiva Open Bar, consuma Cura enquanto Dano e Velocidade estiverem ativos.",
            Category = AchievementCategory.Secret,
            Checkpoint = "8",
            RewardTitle = "[Ressaca]",
            RewardDollars = 0,
            UnlockLoreChapterId = "lore_barman_4",
            CharacterId = "barman",
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_cartao_black",
            Name = "Cartão Black",
            Description = "Obtenha todas as Passivas Globais da Loja e a Passiva Exclusiva de um personagem no nível máximo (Nv 5).",
            Category = AchievementCategory.Secret,
            Checkpoint = "8",
            RewardTitle = "[Pay to Win]",
            RewardDollars = 0,
            RewardVoucher = VoucherKind.CharacterPassive,
            UnlockLoreChapterId = "lore_patricinha_4",
            CharacterId = "patricinha",
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_manutencao_preventiva",
            Name = "Manutenção Preventiva",
            Description = "Vença a Máquina Caça-Níquel causando dano apenas com o Cassetete Tático.",
            Category = AchievementCategory.Secret,
            Checkpoint = "8",
            RewardTitle = "[Pau pra Toda Obra]",
            RewardDollars = 0,
            UnlockLoreChapterId = "lore_seguranca_4",
            CharacterId = "seguranca",
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_cara_e_a_coragem",
            Name = "Com a Cara e a Coragem",
            Description = "Enfrente e vença o Rei Tigre carregando armas de Nv ≤ 2.",
            Category = AchievementCategory.Secret,
            Checkpoint = "8",
            RewardTitle = "[Gigante]",
            RewardDollars = 0,
            RewardVoucher = VoucherKind.General,
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_reciclagem",
            Name = "Reciclagem",
            Description = "Use o botão Reciclar Giro 3× na mesma run.",
            Category = AchievementCategory.Secret,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 100,
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_full_metal_jackpot",
            Name = "Full Metal Jackpot",
            Description = "Termine uma run com 2 Armas Douradas (Nv 10) equipadas ao mesmo tempo.",
            Category = AchievementCategory.Secret,
            Checkpoint = "8",
            RewardTitle = null,
            RewardDollars = 300,
            IsSecret = true,
        });

        // =========================================================================
        // Checkpoint 9 — 6 Conquistas preservadas da issue #146
        // =========================================================================
        list.Add(new AchievementDef
        {
            Id = "ach_mao_quente",
            Name = "Mão Quente",
            Description = "Alcance o multiplicador máximo de Streak (2,00× / 50 abates) em uma única fase.",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "9",
            RewardTitle = null,
            RewardDollars = 100,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_combo_completo",
            Name = "Combo Completo",
            Description = "Ative 2 Sinergias de Passivas na mesma run.",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "9",
            RewardTitle = "[Estrategista]",
            RewardDollars = 200,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_sobrevivente_after_hours",
            Name = "Sobrevivente do After-Hours",
            Description = "Alcance a Fase 25 no Modo Infinito.",
            Category = AchievementCategory.CombatAndMastery,
            Checkpoint = "9",
            RewardTitle = "[Viciado]",
            RewardDollars = 0,
            RewardVoucher = VoucherKind.General,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_divida_de_sangue",
            Name = "Dívida de Sangue",
            Description = "Aceite 2 ofertas na Mesa Clandestina na mesma run.",
            Category = AchievementCategory.Secret,
            Checkpoint = "9",
            RewardTitle = "[Endividado]",
            RewardDollars = 250,
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_aposta_cega",
            Name = "Aposta Cega",
            Description = "Vença uma Sala de Desafio com Apagão Neon ou Pés de Chumbo.",
            Category = AchievementCategory.Secret,
            Checkpoint = "9",
            RewardTitle = null,
            RewardDollars = 200,
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_dobradinha_mortal",
            Name = "Dobradinha Mortal",
            Description = "Sobreviva ao evento Mesa Cheia (2 Bosses simultâneos) no Infinito.",
            Category = AchievementCategory.Secret,
            Checkpoint = "9",
            RewardTitle = "[Lenda da Casa]",
            RewardDollars = 500,
            IsSecret = true,
        });

        return list;
    }
}
