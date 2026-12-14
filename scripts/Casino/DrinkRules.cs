using System;

public enum DrinkType { Heal, Damage, Speed }

/// <summary>
/// Tabela das Bebidas: Valor Final = Valor Base × (1 + Bônus de Eficiência),
/// somando Barman (Loja Externa, +8%/nv) e Open Bar (Roleta, +50%).
/// </summary>
public static class DrinkRules
{
	public const int Count = 3;
	public const float Duration = 30f;
	public const float HealBase = 0.40f;            // fração do HP máximo, imediata
	public const float MaxHealFraction = 0.70f;     // teto máximo da Bebida de Cura
	public const float DamageBase = 0.35f;
	public const float DamageCritChanceBase = 0.15f;
	public const float MoveBase = 0.22f;
	public const float FireRateBase = 0.22f;
	public const float ReloadReductionBase = 0.20f;
	public const float BarmanPerLevel = 0.08f;
	public const float OpenBarBonus = 0.5f;

	public static float Efficiency(int barmanLevel, bool openBar) =>
		1f + BarmanPerLevel * barmanLevel + (openBar ? OpenBarBonus : 0f);

	public static int FloorPercentInt(float fraction) =>
		Math.Max(0, (int)Math.Floor(fraction * 100.0 + 1e-5));

	public static float FloorFraction(float fraction) => FloorPercentInt(fraction) / 100f;

	public static float EffectiveHealFraction(float eff) => FloorFraction(Math.Min(MaxHealFraction, HealBase * eff));
	public static float EffectiveDamageBonus(float eff) => FloorFraction(DamageBase * eff);
	public static float EffectiveMoveBonus(float eff) => FloorFraction(MoveBase * eff);
	public static float EffectiveFireRateBonus(float eff) => FloorFraction(FireRateBase * eff);
	public static float EffectiveReloadReduction(float eff) => FloorFraction(Math.Min(0.50f, ReloadReductionBase * eff));

	public static bool IsTimed(DrinkType t) => t != DrinkType.Heal;

	public static string Name(DrinkType t) => t switch
	{
		DrinkType.Heal => "CURA",
		DrinkType.Damage => "DANO",
		_ => "VELOCIDADE",
	};

	public static string Describe(DrinkType t, float eff) => t switch
	{
		DrinkType.Heal => $"Recupera {Pct(EffectiveHealFraction(eff))} do HP",
		DrinkType.Damage => $"+{Pct(EffectiveDamageBonus(eff))} dano e +{Pct(DamageCritChanceBase)} crítico ({Duration:0}s)",
		_ => $"+{Pct(EffectiveMoveBonus(eff))} mov., +{Pct(EffectiveFireRateBonus(eff))} cad. e -{Pct(EffectiveReloadReduction(eff))} recarga ({Duration:0}s)",
	};

	/// <summary>Texto limpo e sem abreviações para os botões do Balcão do Bar.</summary>
	public static string DescribeBarShort(DrinkType t, float eff) => t switch
	{
		DrinkType.Heal => $"+{Pct(EffectiveHealFraction(eff))} Vida",
		DrinkType.Damage => $"+{Pct(EffectiveDamageBonus(eff))} Dano\n+{Pct(DamageCritChanceBase)} Crítico",
		_ => $"+{Pct(EffectiveMoveBonus(eff))} Movimento\n+{Pct(EffectiveFireRateBonus(eff))} Cadência\n-{Pct(EffectiveReloadReduction(eff))} Recarga",
	};

	static string Pct(float f) => $"{FloorPercentInt(f)}%";
}
