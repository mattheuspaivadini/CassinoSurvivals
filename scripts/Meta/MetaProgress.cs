using System;
using Godot;

/// <summary>
/// Loja Externa do PDF (seção 7): dólares ($) acumulados entre partidas e upgrades permanentes.
/// Salvo em user://meta.cfg. Catálogo completo: 5 upgrades × 5 níveis.
/// </summary>
public static class MetaProgress
{
    public enum Upgrade { Vigor, Arsenal, Imortalidade, Barman, Sorte }

    public const int MaxLevel = 5;
    const string SavePath = "user://meta.cfg";

    public static readonly string[] Names = { "Vigor", "Arsenal", "Imortalidade", "Barman", "Sorte" };
    public static readonly string[] Descriptions =
    {
        "+8% de HP máximo por nível",
        "+5% de dano por nível",
        "Revive 1x garantido (20%–65% HP + limpa projéteis)",
        "+8% de eficiência nas bebidas por nível",
        "Melhora caça-níqueis e +5%/nv drops de cura/bebida",
    };
    // Custos reequilibrados por nível (Nv 1..5, total $10.310).
    static readonly int[][] Costs =
    {
        new[] { 80, 170, 310, 500, 740 },
        new[] { 100, 210, 360, 580, 850 },
        new[] { 150, 280, 460, 720, 1050 },
        new[] { 70, 150, 260, 420, 600 },
        new[] { 110, 220, 380, 620, 920 },
    };
    static readonly float[] ReviveHpFractions = { 0f, 0.20f, 0.30f, 0.40f, 0.50f, 0.65f };

    /// <summary>Saldo salvo; carrega o arquivo na primeira leitura (antes só carregava ao ler um nível).</summary>
    public static int Dollars { get { Load(); return dollars; } private set => dollars = value; }
    static int dollars;
    static readonly int[] levels = new int[Names.Length];
    static bool loaded;

    /// <summary>Impede gravação em user://meta.cfg durante --selfcheck.</summary>
    public static bool SuppressDefaultDiskSave { get; set; }

    /// <summary>
    /// Modo Hardcore (issue #30): quando ativo, a meta-progressão da Loja Externa é ignorada durante a run
    /// (Status 100% base, Sorte Nv 0 e sem Imortalidade). Ligado/desligado pelo GameManager ao iniciar/terminar a run.
    /// </summary>
    public static bool HardcoreRun { get; set; }

    public static int Level(Upgrade u) { Load(); return levels[(int)u]; }

    /// <summary>Custo do próximo nível; -1 se já está no máximo.</summary>
    public static int NextCost(Upgrade u)
    {
        int l = Level(u);
        return l >= MaxLevel ? -1 : Costs[(int)u][l];
    }

    public static int CostOf(Upgrade u, int level) => Costs[(int)u][level];

    public static bool TryBuy(Upgrade u)
    {
        if (HardcoreRun) return false; // Loja Externa desativada durante a run Hardcore
        int cost = NextCost(u);
        if (cost < 0 || Dollars < cost) return false;
        Dollars -= cost;
        levels[(int)u]++;
        Save();
        return true;
    }

    /// <summary>Soma o ganho da partida ao saldo e salva.</summary>
    public static void Bank(int amount)
    {
        if (amount <= 0) return;
        Load();
        Dollars += amount;
        Save();
    }

    public static float HpMultiplier => HardcoreRun ? 1f : 1f + 0.08f * Level(Upgrade.Vigor);
    public static float DamageBonus => HardcoreRun ? 0f : 0.05f * Level(Upgrade.Arsenal);
    public static float DamageMultiplier => 1f + DamageBonus;
    public static float ReviveChance => HardcoreRun || Level(Upgrade.Imortalidade) <= 0 ? 0f : 1f;
    /// <summary>Revive garantido com 20% (Nv 1) até 65% (Nv 5) do HP.</summary>
    public static float ReviveHpFraction => HardcoreRun ? 0f : ReviveHpFractions[Math.Clamp(Level(Upgrade.Imortalidade), 0, MaxLevel)];
    public static float FloorDropChanceMultiplier => HardcoreRun ? 1f : 1f + 0.05f * Level(Upgrade.Sorte);

    /// <summary>Linha das Tabelas A e B de Sorte (0..5). Único ponto de leitura: o Hardcore força 0 aqui.</summary>
    public static int LuckLevel => HardcoreRun ? 0 : Level(Upgrade.Sorte);
    public static int BarmanLevel => HardcoreRun ? 0 : Level(Upgrade.Barman);

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        LoadFrom(SavePath);
    }

    static int ReadInt(ConfigFile cfg, string section, string key, int fallback = 0)
    {
        try
        {
            Variant val = cfg.GetValue(section, key, fallback);
            if (val.VariantType == Variant.Type.Int) return (int)val;
            if (val.VariantType == Variant.Type.Float) return Mathf.RoundToInt((float)val);
            return fallback;
        }
        catch
        {
            return fallback;
        }
    }

    static void LoadFrom(string file)
    {
        try
        {
            var cfg = new ConfigFile();
            if (cfg.Load(file) != Error.Ok) return;
            dollars = Math.Max(0, ReadInt(cfg, "meta", "dollars", 0));
            for (int i = 0; i < levels.Length; i++)
                levels[i] = Mathf.Clamp(ReadInt(cfg, "upgrades", Names[i], 0), 0, MaxLevel);
        }
        catch (Exception e)
        {
            GD.PushWarning($"[MetaProgress] Falha ao carregar '{file}', usando valores padrão: {e.Message}");
            dollars = 0;
            Array.Clear(levels, 0, levels.Length);
        }
    }

    /// <summary>Zera o estado em memória e desliga a leitura do arquivo real (usado pelo SelfCheck).</summary>
    public static void ResetMemoryForTest()
    {
        dollars = 0;
        Array.Clear(levels, 0, levels.Length);
        loaded = true;
    }

    /// <summary>Carrega um perfil de um arquivo específico (SelfCheck); caminho inexistente permanece zerado.</summary>
    public static void LoadForTest(string path)
    {
        ResetMemoryForTest();
        if (!string.IsNullOrEmpty(path)) LoadFrom(path);
    }

    static void Save()
    {
        if (SuppressDefaultDiskSave) return;
        var cfg = new ConfigFile();
        cfg.SetValue("meta", "dollars", Dollars);
        for (int i = 0; i < levels.Length; i++) cfg.SetValue("upgrades", Names[i], levels[i]);
        cfg.Save(SavePath);
    }
}
