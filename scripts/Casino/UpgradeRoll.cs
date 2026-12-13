using System;

public enum UpgradeTarget { Player, WeaponSlot1, WeaponSlot2 }

/// <summary>Os 3 primeiros são do Jogador, os 3 últimos da Arma (Rolo 2 do PDF).</summary>
public enum UpgradeStat { MaxHp, MoveSpeed, DashCooldown, Damage, Magazine, Reload }

public readonly struct UpgradeResult
{
    public readonly UpgradeTarget Target;
    public readonly UpgradeStat Stat;
    /// <summary>Valor literal do Rolo 3 (5 a 30).</summary>
    public readonly int Percent;

    public UpgradeResult(UpgradeTarget target, UpgradeStat stat, int percent)
    {
        Target = target;
        Stat = stat;
        Percent = percent;
    }
}

/// <summary>Caça-níquel de Melhorias: Quem? (30% Jogador / 70% Arma Slot 1 ou 2) · O quê? (1 de 3) · Quanto? (Tabela B).</summary>
public static class UpgradeRoll
{
    public const int StatsPerTarget = 3;
    public const int PlayerWeightPercent = 30;
    public const float MobilityAndCooldownScale = 0.75f;

    public static bool IsScaledStat(UpgradeStat stat) =>
        stat == UpgradeStat.MoveSpeed || stat == UpgradeStat.DashCooldown || stat == UpgradeStat.Reload;

    /// <summary>Valor efetivo aplicado ao stat (0,75x em Velocidade, Recarga do Dash e Vel. de Recarga; 1,0x nos demais).</summary>
    public static float EffectiveFraction(UpgradeStat stat, int rawPercent) =>
        (rawPercent / 100f) * (IsScaledStat(stat) ? MobilityAndCooldownScale : 1f);

    public static UpgradeResult Roll(int luck, Random rng, int weaponSlotCount = 2, Func<UpgradeTarget, UpgradeStat, bool> isCapped = null)
    {
        var target = RollTarget(rng, weaponSlotCount);
        var stat = RollStatFor(target, rng, isCapped);
        return new UpgradeResult(target, stat, LuckTables.RollUpgradePercent(luck, rng));
    }

    public static UpgradeStat RollStatFor(UpgradeTarget target, Random rng, Func<UpgradeTarget, UpgradeStat, bool> isCapped = null)
    {
        if (isCapped == null) return StatFor(target, rng.Next(StatsPerTarget));
        Span<UpgradeStat> eligible = stackalloc UpgradeStat[StatsPerTarget];
        int count = 0;
        for (int i = 0; i < StatsPerTarget; i++)
        {
            var s = StatFor(target, i);
            if (!isCapped(target, s)) eligible[count++] = s;
        }
        return count > 0 ? eligible[rng.Next(count)] : StatFor(target, rng.Next(StatsPerTarget));
    }

    public static UpgradeTarget RollTarget(Random rng, int weaponSlotCount = 2)
    {
        int r = rng.Next(100);
        if (r < PlayerWeightPercent) return UpgradeTarget.Player;
        if (weaponSlotCount < 2) return UpgradeTarget.WeaponSlot1;
        return r < PlayerWeightPercent + (100 - PlayerWeightPercent) / 2
            ? UpgradeTarget.WeaponSlot1
            : UpgradeTarget.WeaponSlot2;
    }

    public static UpgradeStat StatFor(UpgradeTarget target, int index) =>
        (UpgradeStat)((target == UpgradeTarget.Player ? 0 : StatsPerTarget) + index);

    public static UpgradeTarget TargetOf(UpgradeStat stat) =>
        (int)stat < StatsPerTarget ? UpgradeTarget.Player : UpgradeTarget.WeaponSlot1;

    public static int SlotIndexOf(UpgradeTarget target) => target == UpgradeTarget.WeaponSlot2 ? 1 : 0;

    public static string TargetName(UpgradeTarget t) => t switch
    {
        UpgradeTarget.Player => "JOGADOR",
        UpgradeTarget.WeaponSlot1 => "ARMA SLOT 1",
        _ => "ARMA SLOT 2",
    };

    public static string StatName(UpgradeStat s) => s switch
    {
        UpgradeStat.MaxHp => "HP MÁXIMO",
        UpgradeStat.MoveSpeed => "VELOCIDADE",
        UpgradeStat.DashCooldown => "RECARGA DO DASH",
        UpgradeStat.Damage => "DANO",
        UpgradeStat.Magazine => "BALAS NO PENTE",
        _ => "VEL. DE RECARGA",
    };
}
