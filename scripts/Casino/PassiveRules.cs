using System;

/// <summary>
/// Parâmetros numéricos e regras puras das 12 Passivas Únicas da Mesa de Roleta
/// (PDF, seção 6 e Balanceamento Numérico, pág. 1). Sem dependência de cena para facilitar testes no SelfCheck.
/// </summary>
public static class PassiveRules
{
    // 1. Calibre Pesado
    public const int CalibrePesadoExtraPierce = 1;
    public const float CalibrePesadoPierceDamageMultiplier = 0.70f;

    public static float PierceDamageMultiplier(int hitIndexZeroBased, int nativePierceCount) =>
        hitIndexZeroBased > nativePierceCount ? CalibrePesadoPierceDamageMultiplier : 1f;

    // 2. Efeito Dominó (sem reação em cadeia)
    public const float DominoRadiusUnits = 1.80f;
    public const float DominoDamageFraction = 0.25f;
    public const float DominoMinDamage = 15f;
    public const float DominoMaxDamageAct1 = 60f;
    public const float DominoMaxDamageAct2 = 110f;
    public const float DominoMaxDamageAct3 = 180f;

    // 3. Gelo no Copo
    public const float SlowSpeedMultiplier = 0.70f;     // -30% velocidade em comuns/Dourados
    public const float BossSlowSpeedMultiplier = 0.85f; // -15% velocidade em Bosses
    public const float SlowDuration = 1.5f;

    public static float SlowSpeedMultiplierFor(bool isBoss) =>
        isBoss ? BossSlowSpeedMultiplier : SlowSpeedMultiplier;

    // 4. Mão Quente (acumulador em ticks de 0,25s–0,5s)
    public const float BurnDamageFraction = 0.25f;
    public const float BurnDuration = 1.5f;
    public const float BurnTickInterval = 0.30f;

    // 5. All-In
    public const float AllInKnockbackSpeedPx = 160f;
    public const float AllInCooldownPerEnemy = 0.25f;

    // 6. Saque Rápido
    public const float QuickDrawDelay = 2.0f;
    public const float QuickDrawBuffDuration = 3.0f;
    public const float QuickDrawBuffCooldown = 2.0f;
    public const float QuickDrawDamageBonus = 0.25f;

    // 7. Virar a Mesa
    public const float FlipTableRadiusUnits = 3.2f;
    public const float FlipTableKnockbackSpeedPx = 520f;
    public const float FlipTableExtraIFrames = 0.35f;

    // 8. Blefe Perfeito
    public const float PerfectBluffCooldown = 7.0f;
    public const float PerfectBluffSpeedBonus = 0.15f;
    public const float PerfectBluffSpeedDuration = 1.5f;

    // 9. Open Bar
    public const float OpenBarDrinkDropMultiplier = 2.0f;

    // 10. Troco em Sangue
    public const int BloodChangeCommonKills = 20;
    public const float BloodChangeCommonHeal = 0.04f;
    public const float BloodChangeGoldenHeal = 0.04f;

    // 11. 777 Crítico
    public const float CritChance = 0.20f;
    public const float CritMultiplier = 2.0f;

    // 12. Sangue Frio
    public const float ColdBloodMaxFireRateBonus = 0.30f;
    public const float ColdBloodMaxMoveBonus = 0.25f;
    public const float ColdBloodDamageReduction = 0.15f;
    public const float ColdBloodDamageReductionHpFraction = 0.35f;

    public static int ExtraPierce(bool hasCalibrePesado) => hasCalibrePesado ? CalibrePesadoExtraPierce : 0;

    public static float DominoMaxDamageForAct(int act) => act switch
    {
        <= 1 => DominoMaxDamageAct1,
        2 => DominoMaxDamageAct2,
        _ => DominoMaxDamageAct3,
    };

    public static float DominoDamage(float victimMaxHp, int act = 1) =>
        Math.Clamp(victimMaxHp * DominoDamageFraction, DominoMinDamage, DominoMaxDamageForAct(act));

    /// <summary>Intensidade progressiva mais amigável (curva ^0,65: já forte abaixo de 80% HP).</summary>
    public static float ColdBloodIntensity(float currentHp, float maxHp)
    {
        if (maxHp <= 0f) return 0f;
        float missing = Math.Clamp(1f - currentHp / maxHp, 0f, 1f);
        return MathF.Pow(missing, 0.65f);
    }

    public static float ColdBloodFireRateBonus(float currentHp, float maxHp) =>
        ColdBloodMaxFireRateBonus * ColdBloodIntensity(currentHp, maxHp);

    public static float ColdBloodMoveBonus(float currentHp, float maxHp) =>
        ColdBloodMaxMoveBonus * ColdBloodIntensity(currentHp, maxHp);

    public static float ColdBloodDamageMultiplier(bool hasSangueFrio, float currentHp, float maxHp) =>
        hasSangueFrio && maxHp > 0f && (currentHp / maxHp) < ColdBloodDamageReductionHpFraction
            ? (1f - ColdBloodDamageReduction)
            : 1f;

    /// <summary>
    /// Acumulador de Queimadura (Mão Quente): novos acertos somam +25% do dano do disparo ao saldo
    /// restante e reiniciam os 1,5s, drenando em ticks de 0,30s sem perder dano em armas rápidas.
    /// </summary>
    public struct BurnState
    {
        public float RemainingDamage { get; private set; }
        public float DurationRemaining { get; private set; }
        float tickTimer;

        public bool IsActive => RemainingDamage > 0.0001f;

        public void Clear()
        {
            RemainingDamage = 0f;
            DurationRemaining = 0f;
            tickTimer = 0f;
        }

        /// <summary>Consome e devolve todo o saldo restante de queimadura (M4 Incendiária).</summary>
        public float ConsumeRemaining()
        {
            float remaining = RemainingDamage;
            Clear();
            return remaining;
        }

        public void Apply(float shotDamage)
        {
            if (shotDamage <= 0f) return;
            bool wasActive = IsActive;
            RemainingDamage += shotDamage * BurnDamageFraction;
            DurationRemaining = BurnDuration;
            if (!wasActive) tickTimer = BurnTickInterval;
        }

        /// <summary>Avança o tempo e retorna o dano de queimadura a aplicar neste frame (0 se não houve tick).</summary>
        public float Tick(float dt)
        {
            if (!IsActive || dt <= 0f) return 0f;

            DurationRemaining = Math.Max(0f, DurationRemaining - dt);
            tickTimer -= dt;

            if (DurationRemaining <= 0f)
            {
                float finalDmg = RemainingDamage;
                Clear();
                return finalDmg;
            }
            if (tickTimer > 0f) return 0f;

            float drained = 0f;
            while (tickTimer <= 0f && RemainingDamage > 0.0001f)
            {
                tickTimer += BurnTickInterval;
                int ticksLeft = Math.Max(1, (int)Math.Ceiling((DurationRemaining - 0.0001f) / BurnTickInterval) + 1);
                float chunk = RemainingDamage / ticksLeft;
                RemainingDamage = Math.Max(0f, RemainingDamage - chunk);
                drained += chunk;
            }
            if (RemainingDamage <= 0.0001f) Clear();
            return drained;
        }
    }
}
