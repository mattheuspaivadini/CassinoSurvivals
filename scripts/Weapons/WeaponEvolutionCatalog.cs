using System;
using System.Collections.Generic;
using Godot;

/// <summary>Identificadores das Formas Evoluídas de armas (Trilha 3, Seção 5).</summary>
public enum WeaponEvolutionId
{
    None = 0,
    PistolasGemeas = 1,
    TamborDaFortuna = 2,
    CanhaoRoyalFlush = 3,
    M4Incendiaria = 4,
    AkPesada = 5,
    Criometralhadora = 6,
    RifleDePrecisaoVip = 7,
    SniperLaser = 8,
}

/// <summary>Especificação imutável de uma receita de evolução de arma.</summary>
public readonly record struct WeaponEvolutionSpec(
    WeaponEvolutionId Id,
    string WeaponResourcePath,
    string BaseWeaponDisplayName,
    Passive RequiredPassive,
    string EvolvedName,
    Color AccentColor,
    string EvolvedSpritePath = null);

/// <summary>
/// Catálogo central e regras puras das Evoluções de Armas (Trilha 3, Seção 5).
/// Estruturado em tabela orientada a dados para permitir expansão direta pelas 5 novas armas (#115)
/// e encaixe dos sprites finais (#120) sem refatoração do motor.
/// </summary>
public static class WeaponEvolutionCatalog
{
    /// <summary>Paleta cristalina de Diamante (Evolução) e Ouro+Diamante (Nv 10 evoluída).</summary>
    public static readonly Color DiamondColor = new Color(0.74f, 0.96f, 1.00f);
    public static readonly Color DiamondBright = new Color(0.95f, 0.99f, 1.00f);
    public static readonly Color DiamondFacet = new Color(0.54f, 0.86f, 1.00f);
    public static readonly Color DiamondPrismatic = new Color(0.84f, 0.80f, 1.00f);
    public static readonly Color DiamondDarkBg = new Color(0.08f, 0.14f, 0.24f, 0.96f);
    public static readonly Color DiamondGoldColor = new Color(1.00f, 0.86f, 0.30f);

    /// <summary>Nível mínimo da arma equipada para ativar sua evolução ao possuir a passiva correspondente.</summary>
    public const int MinEvolutionLevel = 5;

    /// <summary>Peso relativo (+25%) na Mesa de Roleta para passivas que evoluem uma arma equipada.</summary>
    public const float RouletteSynergyWeightMultiplier = 1.25f;

    // 1. Pistolas Gêmeas (Pistola + Saque Rápido)
    public const int TwinPistolsProjectileCount = 2;
    public const float TwinPistolsDamageMultiplier = 0.65f; // 2 × 65% = 130% total (nunca 200%)
    public const float TwinPistolsReloadMultiplier = 0.85f; // -15% tempo de recarga
    public const float TwinPistolsLateralOffsetPx = 7f;

    // 2. Tambor da Fortuna (Revólver + 777 Crítico)
    public const float FortuneDrumRicochetRangeUnits = 5.0f;
    public const float FortuneDrumRicochetDamageMultiplier = 0.75f;
    public const int FortuneDrumMaxRicochetsPerBullet = 1;

    // 3. Canhão Royal Flush (Escopeta + Efeito Dominó)
    public const float RoyalFlushWaveRangeUnits = 4.5f;
    public const float RoyalFlushWaveDamageFraction = 0.35f; // 35% do dano total do disparo em 1 única onda
    public const float RoyalFlushWaveHalfAngleDeg = 28f;

    // 4. M4 Incendiária (M4 + Mão Quente)
    public const int M4IncendiaryHitsRequired = 4;
    public const float M4IncendiaryDetonationRadiusUnits = 1.6f;

    // 5. AK Pesada (AK-47 + All-In)
    public const int HeavyAkExtraNativePierce = 1;
    public const float HeavyAkKnockbackMultiplier = 1.40f; // +40% força de empurrão (cd 0,25s)
    public const float HeavyAkProjectileScaleMultiplier = 1.35f;

    // 6. Criometralhadora (Machine Gun + Gelo no Copo)
    public const int CryoHitsToFreeze = 7;
    public const float CryoFreezeDuration = 1.0f;
    public const float CryoFreezeImmunityDuration = 3.0f;
    public const float CryoBossSlowMultiplier = 0.80f; // -20% lentidão reforçada em Bosses (nunca congelam)

    // 7. Rifle de Precisão VIP (Rifle de Caça + Sangue Frio)
    public const float VipRifleMarkDuration = 4.0f;
    public const float VipRifleMarkDamageMultiplier = 1.20f; // +20% dano recebido (sem empilhar)

    // 8. Sniper Laser (Sniper + Calibre Pesado)
    public const float SniperLaserDecayPerTarget = 0.15f;
    public const float SniperLaserMinDamageMultiplier = 0.40f;
    public const float SniperLaserBeamHalfWidthPx = 10f;

    static readonly WeaponEvolutionSpec[] Specs =
    {
        new WeaponEvolutionSpec(
            WeaponEvolutionId.PistolasGemeas,
            "res://resources/weapons/PistolaNeon.tres",
            "Pistola",
            Passive.SaqueRapido,
            "Pistolas Gêmeas",
            DiamondColor),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.TamborDaFortuna,
            "res://resources/weapons/RevolverHighRoller.tres",
            "Revólver",
            Passive.Critico777,
            "Tambor da Fortuna",
            DiamondColor),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.CanhaoRoyalFlush,
            "res://resources/weapons/EscopetaRoyalFlush.tres",
            "Escopeta",
            Passive.EfeitoDomino,
            "Canhão Royal Flush",
            DiamondColor),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.M4Incendiaria,
            "res://resources/weapons/M4Tatica.tres",
            "M4",
            Passive.MaoQuente,
            "M4 Incendiária",
            DiamondColor),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.AkPesada,
            "res://resources/weapons/AK47Cassino.tres",
            "AK-47",
            Passive.AllIn,
            "AK Pesada",
            DiamondColor),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.Criometralhadora,
            "res://resources/weapons/SMGViceCity.tres",
            "Machine Gun",
            Passive.GeloNoCopo,
            "Criometralhadora",
            DiamondColor),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.RifleDePrecisaoVip,
            "res://resources/weapons/LancaDados.tres",
            "Rifle de Caça",
            Passive.SangueFrio,
            "Rifle de Precisão VIP",
            DiamondColor),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.SniperLaser,
            "res://resources/weapons/SniperVip.tres",
            "Sniper",
            Passive.CalibrePesado,
            "Sniper Laser",
            DiamondColor),
    };

    public static IReadOnlyList<WeaponEvolutionSpec> All => Specs;

    public static bool TryGetSpec(WeaponEvolutionId id, out WeaponEvolutionSpec spec)
    {
        for (int i = 0; i < Specs.Length; i++)
        {
            if (Specs[i].Id == id)
            {
                spec = Specs[i];
                return true;
            }
        }
        spec = default;
        return false;
    }

    public static string GetName(WeaponEvolutionId id) =>
        TryGetSpec(id, out var spec) ? spec.EvolvedName : string.Empty;

    /// <summary>Gancho pronto para plugar os sprites finais da issue #120 sem refatorar o motor.</summary>
    public static string GetEvolvedSpritePath(WeaponEvolutionId id) =>
        TryGetSpec(id, out var spec) ? spec.EvolvedSpritePath : null;

    /// <summary>Resolve a receita da arma pelo ResourcePath (preferencial) ou pelo nome normalizado (fallback para testes).</summary>
    public static bool TryGetRecipe(WeaponData data, out WeaponEvolutionSpec spec)
    {
        if (data == null)
        {
            spec = default;
            return false;
        }

        string path = data.ResourcePath ?? string.Empty;
        if (path.Length > 0)
        {
            for (int i = 0; i < Specs.Length; i++)
            {
                if (string.Equals(Specs[i].WeaponResourcePath, path, StringComparison.OrdinalIgnoreCase))
                {
                    spec = Specs[i];
                    return true;
                }
            }
        }

        string name = data.WeaponName ?? string.Empty;
        if (name.Length > 0)
        {
            WeaponEvolutionId fallback = ResolveByName(name);
            if (fallback != WeaponEvolutionId.None && TryGetSpec(fallback, out spec))
                return true;
        }

        spec = default;
        return false;
    }

    static WeaponEvolutionId ResolveByName(string name)
    {
        if (name.Contains("sniper", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.SniperLaser;
        if (name.Contains("escopeta", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("shotgun", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.CanhaoRoyalFlush;
        if (name.Contains("rev", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.TamborDaFortuna;
        if (name.Contains("m4", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.M4Incendiaria;
        if (name.Contains("ak", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.AkPesada;
        if (name.Contains("machine", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("metralhadora", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("smg", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("vice", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.Criometralhadora;
        if (name.Contains("rifle", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("dados", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.RifleDePrecisaoVip;
        if (name.Contains("pistola", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("pistol", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.PistolasGemeas;
        return WeaponEvolutionId.None;
    }

    /// <summary>True quando a arma ainda não evoluiu, atingiu Nv 5+ e possui a passiva da receita.</summary>
    public static bool CanEvolve(
        WeaponData data,
        int level,
        WeaponEvolutionId currentEvolution,
        Func<Passive, bool> hasPassive,
        out WeaponEvolutionId evolvedId)
    {
        evolvedId = WeaponEvolutionId.None;
        if (currentEvolution != WeaponEvolutionId.None || level < MinEvolutionLevel || hasPassive == null)
            return false;
        if (!TryGetRecipe(data, out var spec))
            return false;
        if (!hasPassive(spec.RequiredPassive))
            return false;
        evolvedId = spec.Id;
        return true;
    }

    /// <summary>Decaimento da Sniper Laser: -15% por alvo atravessado, com piso fixo em 40%.</summary>
    public static float SniperLaserDamageMultiplier(int hitIndexZeroBased) =>
        MathF.Max(SniperLaserMinDamageMultiplier, 1f - SniperLaserDecayPerTarget * Math.Max(0, hitIndexZeroBased));

    /// <summary>
    /// Retorna o(s) nome(s) da(s) arma(s) equipada(s) (ainda não evoluída(s)) que evoluem com a passiva dada,
    /// para exibir o selo "EVOLUI: [Arma]" na Mesa de Roleta.
    /// </summary>
    public static string FindEvolvableWeaponLabelForPassive(Passive passive, IReadOnlyList<WeaponInstance> equipped)
    {
        if (equipped == null || equipped.Count == 0) return null;
        List<string> matches = null;
        for (int i = 0; i < equipped.Count; i++)
        {
            var w = equipped[i];
            if (w == null || w.Data == null || w.IsEvolved) continue;
            if (!TryGetRecipe(w.Data, out var spec) || spec.RequiredPassive != passive) continue;
            matches ??= new List<string>(2);
            string label = !string.IsNullOrEmpty(w.Data.WeaponName) ? w.Data.WeaponName : spec.BaseWeaponDisplayName;
            if (!matches.Contains(label)) matches.Add(label);
        }
        return matches == null ? null : string.Join(" / ", matches);
    }

    /// <summary>Peso relativo na Roleta: 1,25x (+25%) quando a passiva fecha evolução com alguma arma equipada não evoluída.</summary>
    public static float RouletteWeightFor(Passive passive, IReadOnlyList<WeaponInstance> equipped) =>
        FindEvolvableWeaponLabelForPassive(passive, equipped) != null ? RouletteSynergyWeightMultiplier : 1f;

    /// <summary>
    /// True quando a arma no Caça-Níquel combina com uma passiva já obtida pelo jogador e ainda não está evoluída
    /// (selo "SINERGIA ATIVA").
    /// </summary>
    public static bool HasActiveSynergy(
        WeaponData weapon,
        IReadOnlyList<WeaponInstance> equipped,
        Func<Passive, bool> hasPassive)
    {
        if (weapon == null || hasPassive == null) return false;
        if (!TryGetRecipe(weapon, out var spec)) return false;
        if (!hasPassive(spec.RequiredPassive)) return false;

        if (equipped != null)
        {
            for (int i = 0; i < equipped.Count; i++)
            {
                var w = equipped[i];
                if (w != null && w.Data == weapon && w.IsEvolved)
                    return false;
            }
        }
        return true;
    }

    /// <summary>Descrição curta de qual(is) arma(s) uma passiva evolui (usada na aba PASSIVAS do Sandbox).</summary>
    public static string DescribeRecipesForPassive(Passive passive)
    {
        List<string> items = null;
        for (int i = 0; i < Specs.Length; i++)
        {
            if (Specs[i].RequiredPassive != passive) continue;
            items ??= new List<string>(2);
            items.Add($"{Specs[i].BaseWeaponDisplayName} → {Specs[i].EvolvedName}");
        }
        return items == null ? null : string.Join(" · ", items);
    }

    /// <summary>Verifica se o identificador numérico carregado de save corresponde a uma evolução válida.</summary>
    public static WeaponEvolutionId Sanitize(int rawId)
    {
        var id = (WeaponEvolutionId)rawId;
        return id == WeaponEvolutionId.None || TryGetSpec(id, out _) ? id : WeaponEvolutionId.None;
    }
}
