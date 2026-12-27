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
    /// <summary>Paleta de azul-diamante (pedra preciosa) para Evolução e transição Ouro+Diamante (Nv 10 evoluída).</summary>
    public static readonly Color DiamondColor = new Color(0.22f, 0.84f, 1.00f);
    public static readonly Color DiamondBright = new Color(0.56f, 0.94f, 1.00f);
    public static readonly Color DiamondFacet = new Color(0.10f, 0.60f, 0.98f);
    public static readonly Color DiamondPrismatic = new Color(0.38f, 0.76f, 1.00f);
    public static readonly Color DiamondDarkBg = new Color(0.04f, 0.14f, 0.27f, 0.96f);
    public static readonly Color DiamondGoldColor = new Color(1.00f, 0.82f, 0.20f);
    public static readonly Color GoldDarkBg = new Color(0.15f, 0.10f, 0.03f, 0.96f);
    public static readonly Color DiamondGoldBgDiamond = new Color(0.05f, 0.14f, 0.28f, 0.96f);
    public static readonly Color DiamondGoldBgMid = new Color(0.09f, 0.09f, 0.17f, 0.96f);
    public static readonly Color DiamondGoldBgGold = new Color(0.16f, 0.10f, 0.03f, 0.96f);

    static readonly Color CrystalGlint = new Color(0.92f, 0.97f, 1.00f);

    /// <summary>Fase contínua [0..1] da transição azul-diamante (0) ↔ dourado (1) sem ponto médio esverdeado.</summary>
    public static float EvaluateDiamondGoldPhase(float time) =>
        0.5f + 0.5f * Mathf.Sin(time * 2.8f);

    /// <summary>Cor de destaque/borda que transita suavemente entre azul-diamante, brilho cristalino e dourado.</summary>
    public static Color EvaluateDiamondGoldColor(float time, bool dimmed = false)
    {
        float s = EvaluateDiamondGoldPhase(time);
        Color col = s < 0.5f
            ? DiamondColor.Lerp(CrystalGlint, s * 2f)
            : CrystalGlint.Lerp(DiamondGoldColor, (s - 0.5f) * 2f);
        return dimmed ? new Color(col.R * 0.76f, col.G * 0.76f, col.B * 0.78f, 0.88f) : col;
    }

    /// <summary>Fundo escuro luxuoso de cards Ouro+Diamante transitando entre veludo safira-diamante e ônix-ouro.</summary>
    public static Color EvaluateDiamondGoldBg(float time, bool dimmed = false)
    {
        float s = EvaluateDiamondGoldPhase(time);
        Color col = s < 0.5f
            ? DiamondGoldBgDiamond.Lerp(DiamondGoldBgMid, s * 2f)
            : DiamondGoldBgMid.Lerp(DiamondGoldBgGold, (s - 0.5f) * 2f);
        return dimmed ? new Color(col.R * 0.68f, col.G * 0.68f, col.B * 0.72f, 0.86f) : col;
    }

    /// <summary>Borda pulsante azul-diamante para cards de arma evoluída e selos de sinergia.</summary>
    public static Color EvaluateDiamondBorder(float time, bool dimmed = false)
    {
        float p = 0.5f + 0.5f * Mathf.Sin(time * 2.6f);
        Color col = DiamondColor.Lerp(DiamondBright, p);
        return dimmed ? new Color(col.R * 0.72f, col.G * 0.74f, col.B * 0.78f, 0.86f) : col;
    }

    /// <summary>Borda pulsante dourada para cards de arma no nível máximo.</summary>
    public static Color EvaluateGoldBorder(float time, bool dimmed = false)
    {
        float p = 0.5f + 0.5f * Mathf.Sin(time * 2.6f);
        Color col = new Color(0.94f, 0.72f, 0.14f).Lerp(new Color(1.00f, 0.90f, 0.42f), p);
        return dimmed ? new Color(col.R * 0.74f, col.G * 0.72f, col.B * 0.68f, 0.86f) : col;
    }

    /// <summary>Modulate de contorno azul-diamante de pedra preciosa na arma orbitante (Nv 5–9 evoluída).</summary>
    public static Color EvaluateOrbitDiamondModulate(float time)
    {
        float p = 0.5f + 0.5f * Mathf.Sin(time * 3.6f);
        return new Color(0.36f, 0.85f, 1.08f).Lerp(new Color(0.62f, 0.95f, 1.15f), p);
    }

    /// <summary>Modulate de transição suave azul-diamante ↔ brilho cristalino ↔ dourado na arma orbitante (Nv 10 evoluída).</summary>
    public static Color EvaluateOrbitDiamondGoldModulate(float time)
    {
        float s = 0.5f + 0.5f * Mathf.Sin(time * 3.8f);
        var diamond = new Color(0.38f, 0.86f, 1.08f);
        var glint = new Color(1.04f, 1.06f, 1.08f);
        var gold = new Color(1.18f, 0.92f, 0.34f);
        return s < 0.5f
            ? diamond.Lerp(glint, s * 2f)
            : glint.Lerp(gold, (s - 0.5f) * 2f);
    }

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
