using System;

/// <summary>
/// Regras puras das 4 Passivas Exclusivas Nv 1-5 (Issue #127, Seção 7 — Camada 2).
/// Todos os percentuais representam VALORES TOTAIS por nível (nunca cumulativos).
/// No Modo Hardcore, todo personagem fica travado no Nv 1.
/// </summary>
public static class ExclusivePassiveRules
{
    public const int MinLevel = 1;
    public const int MaxLevel = 5;
    public const int MaxLuckLevel = 5;

    public const string DiceheadId = "dicehead";
    public const string BarmanId = "barman";
    public const string PatricinhaId = "patricinha";
    public const string SegurancaId = "seguranca";

    public const int BarmanStarterDrinkMinLevel = 3;
    public const int BarmanPuddleDropMinLevel = 5;
    public const float BarmanPuddleDropChance = 0.05f;

    public const int PatricinhaFreeBarMinLevel = 3;
    public const int PatricinhaLuckMinLevel = 5;
    public const int PatricinhaLuckBonusValue = 1;

    public const int SegurancaBreakPulseMinLevel = 5;
    public const float SegurancaBreakPulseRadiusUnits = 2.5f;

    static readonly int[] DiceheadActRerolls = { 1, 2, 3, 0, 0 };
    static readonly int[] DiceheadRoomRerolls = { 0, 0, 0, 1, 1 };
    static readonly float[] DiceheadFreeUpgradeChances = { 0f, 0f, 0f, 0f, 0.15f };

    static readonly float[] BarmanEfficiencyBonuses = { 0.15f, 0.25f, 0.35f, 0.45f, 0.55f };
    static readonly float[] BarmanDrinkDurations = { 30f, 30f, 30f, 35f, 35f };

    static readonly double[] PatricinhaDollarBonuses = { 0.10, 0.15, 0.20, 0.25, 0.30 };
    static readonly float[] PatricinhaKillScoreBonuses = { 0f, 0.10f, 0.10f, 0.15f, 0.15f };

    static readonly float[] SegurancaRegenSecondsTable = { 0f, 45f, 38f, 30f, 30f };
    static readonly float[] SegurancaMeleePushBonuses = { 0f, 0.10f, 0.18f, 0.25f, 0.25f };

    /// <summary>
    /// Gancho extensível para a Loja de Personagens em 2 Camadas (#128):
    /// informa o nível salvo (1..5) da Passiva Exclusiva do personagem. Null => Nv 1.
    /// </summary>
    public static Func<string, int> LevelResolver { get; set; }

    public static void ResetMemoryForTest() => LevelResolver = null;

    public static string NormalizeId(string characterId) =>
        string.IsNullOrWhiteSpace(characterId) ? DiceheadId : characterId.Trim().ToLowerInvariant();

    public static bool IsDicehead(string characterId) => NormalizeId(characterId) == DiceheadId;
    public static bool IsBarman(string characterId) => NormalizeId(characterId) == BarmanId;
    public static bool IsPatricinha(string characterId) => NormalizeId(characterId) == PatricinhaId;
    public static bool IsSeguranca(string characterId) => NormalizeId(characterId) == SegurancaId;

    public static int ClampLevel(int level) => Math.Clamp(level, MinLevel, MaxLevel);

    public static int EffectiveLevel(string characterId, bool hardcore)
    {
        if (hardcore) return MinLevel;
        int raw = LevelResolver != null ? LevelResolver(NormalizeId(characterId)) : MinLevel;
        return ClampLevel(raw);
    }

    // ---------- Dicehead (Mão da Casa) ----------

    public static int DiceheadActRerollsFor(int level) => DiceheadActRerolls[ClampLevel(level) - 1];
    public static int DiceheadRoomRerollsFor(int level) => DiceheadRoomRerolls[ClampLevel(level) - 1];
    public static float DiceheadFreeUpgradeChance(int level) => DiceheadFreeUpgradeChances[ClampLevel(level) - 1];

    public static float DiceheadFreeUpgradeChance(string characterId, bool hardcore) =>
        IsDicehead(characterId) ? DiceheadFreeUpgradeChance(EffectiveLevel(DiceheadId, hardcore)) : 0f;

    public static bool RollDiceheadFreeUpgrade(string characterId, bool hardcore, Random rng = null, float? fixedRoll = null)
    {
        float chance = DiceheadFreeUpgradeChance(characterId, hardcore);
        if (chance <= 0f) return false;
        float roll = fixedRoll ?? (float)(rng ?? RunState.Rng).NextDouble();
        return roll < chance;
    }

    // ---------- Barman (Mixologia) ----------

    public static float BarmanEfficiencyBonus(int level) => BarmanEfficiencyBonuses[ClampLevel(level) - 1];

    /// <summary>Eficiência total do Barman (não soma MetaProgress.BarmanLevel durante a coexistência com #128).</summary>
    public static float BarmanEfficiency(int level, bool openBar) =>
        1f + BarmanEfficiencyBonus(level) + (openBar ? DrinkRules.OpenBarBonus : 0f);

    public static bool BarmanStartsWithDrink(int level) => ClampLevel(level) >= BarmanStarterDrinkMinLevel;

    public static bool BarmanStartsWithDrink(string characterId, bool hardcore) =>
        IsBarman(characterId) && BarmanStartsWithDrink(EffectiveLevel(BarmanId, hardcore));

    public static float BarmanDrinkDuration(int level) => BarmanDrinkDurations[ClampLevel(level) - 1];

    public static float BarmanPuddleDrinkDropChance(int level) =>
        ClampLevel(level) >= BarmanPuddleDropMinLevel ? BarmanPuddleDropChance : 0f;

    public static float BarmanPuddleDrinkDropChance(string characterId, bool hardcore) =>
        IsBarman(characterId) ? BarmanPuddleDrinkDropChance(EffectiveLevel(BarmanId, hardcore)) : 0f;

    // ---------- Patricinha (Cartão Black) ----------

    public static double PatricinhaDollarBonus(int level) => PatricinhaDollarBonuses[ClampLevel(level) - 1];

    public static double PatricinhaDollarBonus(string characterId, bool hardcore) =>
        IsPatricinha(characterId) ? PatricinhaDollarBonus(EffectiveLevel(PatricinhaId, hardcore)) : 0.0;

    /// <summary>Aplica bônus de $ com Ceil em double para evitar erro binário (ex.: 10 × 1,10 = 11).</summary>
    public static int ApplyPatricinhaDollars(int amount, string characterId, bool hardcore)
    {
        if (amount <= 0) return amount;
        double bonus = PatricinhaDollarBonus(characterId, hardcore);
        if (bonus <= 0.0) return amount;
        return (int)Math.Ceiling(amount * (1.0 + bonus) - 1e-6);
    }

    public static float PatricinhaKillScoreBonus(int level) => PatricinhaKillScoreBonuses[ClampLevel(level) - 1];

    public static float KillScoreMultiplierFor(string characterId, bool hardcore) =>
        IsPatricinha(characterId) ? 1f + PatricinhaKillScoreBonus(EffectiveLevel(PatricinhaId, hardcore)) : 1f;

    public static bool PatricinhaHasFreeBar(int level) => ClampLevel(level) >= PatricinhaFreeBarMinLevel;

    public static bool PatricinhaHasFreeBar(string characterId, bool hardcore) =>
        IsPatricinha(characterId) && PatricinhaHasFreeBar(EffectiveLevel(PatricinhaId, hardcore));

    public static int PatricinhaLuckBonus(int level) =>
        ClampLevel(level) >= PatricinhaLuckMinLevel ? PatricinhaLuckBonusValue : 0;

    public static int PatricinhaLuckBonus(string characterId, bool hardcore) =>
        IsPatricinha(characterId) ? PatricinhaLuckBonus(EffectiveLevel(PatricinhaId, hardcore)) : 0;

    public static int EffectiveLuckLevel(int baseLuckLevel, string characterId, bool hardcore) =>
        Math.Clamp(baseLuckLevel + PatricinhaLuckBonus(characterId, hardcore), 0, MaxLuckLevel);

    // ---------- Segurança (Ronda Blindada) ----------

    public static float SegurancaRegenSeconds(int level) => SegurancaRegenSecondsTable[ClampLevel(level) - 1];

    public static float SegurancaRegenSeconds(string characterId, bool hardcore) =>
        IsSeguranca(characterId) ? SegurancaRegenSeconds(EffectiveLevel(SegurancaId, hardcore)) : 0f;

    public static float SegurancaMeleePushBonus(int level) => SegurancaMeleePushBonuses[ClampLevel(level) - 1];

    public static float MeleePushMultiplierFor(string characterId, bool hardcore) =>
        IsSeguranca(characterId) ? 1f + SegurancaMeleePushBonus(EffectiveLevel(SegurancaId, hardcore)) : 1f;

    public static bool SegurancaHasBreakPulse(int level) => ClampLevel(level) >= SegurancaBreakPulseMinLevel;

    public static bool SegurancaHasBreakPulse(string characterId, bool hardcore) =>
        IsSeguranca(characterId) && SegurancaHasBreakPulse(EffectiveLevel(SegurancaId, hardcore));

    /// <summary>Avança o contador de regeneração do Escudo (nunca acumula acima de 1 carga).</summary>
    public static void AdvanceShieldRegen(ref float elapsed, int currentCharges, int level, float dt, out bool regenerated)
    {
        regenerated = false;
        if (currentCharges > 0)
        {
            elapsed = 0f;
            return;
        }
        float required = SegurancaRegenSeconds(level);
        if (required <= 0f || dt <= 0f) return;
        elapsed += dt;
        if (elapsed >= required)
        {
            elapsed = 0f;
            regenerated = true;
        }
    }
}
