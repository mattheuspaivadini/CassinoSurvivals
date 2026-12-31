using System;
using System.Collections.Generic;

/// <summary>Definição imutável de uma Conquista (Checkpoint 8 ou 9) com título de perfil opcional.</summary>
public sealed class AchievementDef
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    /// <summary>"8" ou "9".</summary>
    public string Checkpoint { get; init; }
    /// <summary>Título de perfil concedido ao desbloquear (ex.: "[Estrategista]"), ou null se não houver título.</summary>
    public string RewardTitle { get; init; }
    public int RewardDollars { get; init; }
    public bool IsSecret { get; init; }
}

/// <summary>
/// Catálogo de Conquistas do Checkpoint 9 (issue #146, Seção 13 da especificação).
/// Registra as 6 conquistas novas do Checkpoint 9 e os 15 <c>RewardTitle</c> (11 do Checkpoint 8
/// concedidos retroativamente + 4 do Checkpoint 9). Segue o padrão de <see cref="CodexCatalog"/>:
/// definições imutáveis indexadas por ID, sem estado de progresso.
/// </summary>
public static class AchievementCatalog
{
    static readonly List<AchievementDef> all = BuildAll();
    static readonly Dictionary<string, AchievementDef> byId = BuildIndex(all);

    public static IReadOnlyList<AchievementDef> All => all;
    public static int TotalCount => all.Count;

    public static AchievementDef Get(string id) =>
        !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out var d) ? d : null;

    static Dictionary<string, AchievementDef> BuildIndex(List<AchievementDef> list)
    {
        var map = new Dictionary<string, AchievementDef>(list.Count, StringComparer.Ordinal);
        for (int i = 0; i < list.Count; i++) map[list[i].Id] = list[i];
        return map;
    }

    static List<AchievementDef> BuildAll()
    {
        var list = new List<AchievementDef>(17);

        // ---------- Checkpoint 8 (11 conquistas com título retroativo — motor completo das 21 na issue #130) ----------
        list.Add(new AchievementDef
        {
            Id = "ach_cortem_a_cabeca",
            Name = "Cortem a Cabeça!",
            Description = "Vença A Rainha.",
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
            Checkpoint = "8",
            RewardTitle = "[Intocável]",
            RewardDollars = 0,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_sem_rede_seguranca",
            Name = "Sem Rede de Segurança",
            Description = "Vença a Fase 15 no Modo Hardcore.",
            Checkpoint = "8",
            RewardTitle = "[Hardcore ★]",
            RewardDollars = 400,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_clientes_satisfeitos",
            Name = "Clientes Satisfeitos",
            Description = "Complete a Fase 15 com o Barman tendo usado 10+ bebidas na run.",
            Checkpoint = "8",
            RewardTitle = "[Mestre do Bar]",
            RewardDollars = 0,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_casa_sempre_vence",
            Name = "A Casa Sempre Vence",
            Description = "Vença a Máquina Caça-Níquel usando o Dicehead.",
            Checkpoint = "8",
            RewardTitle = "[Carta na Manga]",
            RewardDollars = 0,
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_alcoolizado",
            Name = "Alcoolizado",
            Description = "Com o Barman equipado + passiva Open Bar, consuma Cura enquanto Dano e Velocidade estiverem ativos.",
            Checkpoint = "8",
            RewardTitle = "[Ressaca]",
            RewardDollars = 0,
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_cartao_black",
            Name = "Cartão Black",
            Description = "Obtenha todas as Passivas Globais da Loja e a Passiva Exclusiva de um personagem no nível máximo (Nv 5).",
            Checkpoint = "8",
            RewardTitle = "[Pay to Win]",
            RewardDollars = 0,
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_manutencao_preventiva",
            Name = "Manutenção Preventiva",
            Description = "Vença a Máquina Caça-Níquel causando dano apenas com o Cassetete Tático.",
            Checkpoint = "8",
            RewardTitle = "[Pau pra Toda Obra]",
            RewardDollars = 0,
            IsSecret = true,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_cara_e_a_coragem",
            Name = "Com a Cara e a Coragem",
            Description = "Enfrente e vença o Rei Tigre carregando armas de Nv ≤ 2.",
            Checkpoint = "8",
            RewardTitle = "[Gigante]",
            RewardDollars = 0,
            IsSecret = true,
        });

        // ---------- Checkpoint 9 ----------
        list.Add(new AchievementDef
        {
            Id = "ach_mao_quente",
            Name = "Mão Quente",
            Description = "Alcance o multiplicador máximo de Streak (2,00× / 50 abates) em uma única fase.",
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
            Checkpoint = "9",
            RewardTitle = "[Viciado]",
            RewardDollars = 0,
            IsSecret = false,
        });
        list.Add(new AchievementDef
        {
            Id = "ach_divida_de_sangue",
            Name = "Dívida de Sangue",
            Description = "Aceite 2 ofertas na Mesa Clandestina na mesma run.",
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
            Checkpoint = "9",
            RewardTitle = "[Lenda da Casa]",
            RewardDollars = 500,
            IsSecret = true,
        });

        return list;
    }
}
