using System;
using System.Collections.Generic;
using Godot;

/// <summary>Identificadores das Formas Evoluídas de armas (Trilha 3, Seção 5).</summary>
public enum WeaponEvolutionId
{
    None = 0,
    PistolasGemeas = 1,
    TamborDaFortuna = 2,
    CanoDuplo = 3,
    RajadaDeFogo = 4,
    TiroPesado = 5,
    Criometralhadora = 6,
    BalaMarcada = 7,
    MiraLaser = 8,
    Granada = 9,
    MinaMagnetica = 10,
    DrinkDaCasa = 11,
    BolsaGiratoria = 12,
    BastaoDeChoque = 13,
}

/// <summary>Especificação imutável de uma receita de evolução de arma.</summary>
public readonly record struct WeaponEvolutionSpec(
    WeaponEvolutionId Id,
    string WeaponResourcePath,
    string BaseWeaponDisplayName,
    Passive RequiredPassive,
    string EvolvedName,
    Color AccentColor,
    string MechanicalEffect,
    string BalanceGuard,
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

    // 3. Cano Duplo (Escopeta + Efeito Dominó)
    public const float RoyalFlushWaveRangeUnits = 4.5f;
    public const float RoyalFlushWaveDamageFraction = 0.35f; // 35% do dano total do disparo em 1 única onda
    public const float RoyalFlushWaveHalfAngleDeg = 28f;

    // 4. Rajada de Fogo (M4 + Mão Quente)
    public const int M4IncendiaryHitsRequired = 4;
    public const float M4IncendiaryDetonationRadiusUnits = 1.6f;

    // 5. Tiro Pesado (AK-47 + All-In)
    public const int HeavyAkExtraNativePierce = 1;
    public const float HeavyAkKnockbackMultiplier = 1.40f; // +40% força de empurrão (cd 0,25s)
    public const float HeavyAkProjectileScaleMultiplier = 1.35f;

    // 6. Criometralhadora (Machine Gun + Gelo no Copo)
    public const int CryoHitsToFreeze = 7;
    public const float CryoFreezeDuration = 1.0f;
    public const float CryoFreezeImmunityDuration = 3.0f;
    public const float CryoBossSlowMultiplier = 0.80f; // -20% lentidão reforçada em Bosses (nunca congelam)

    // 7. Bala Marcada (Rifle de Caça + Sangue Frio)
    public const float VipRifleMarkDuration = 4.0f;
    public const float VipRifleMarkDamageMultiplier = 1.20f; // +20% dano recebido (sem empilhar)

    // 8. Mira Laser (Sniper + Calibre Pesado)
    public const float MiraLaserDecayPerTarget = 0.15f;
    public const float MiraLaserMinDamageMultiplier = 0.40f;
    public const float MiraLaserBeamHalfWidthPx = 10f;

    // 9. Granada (Bomba de Pavio + Efeito Dominó)
    public const int GranadaMiniBombCount = 3;
    public const float GranadaMiniBombScatterRadiusUnits = 1.8f;
    public const float GranadaMiniBombFuseSeconds = 0.45f;
    public const float GranadaMiniBombDamageMultiplier = 0.30f;
    public const float GranadaMiniBombBlastRadiusUnits = 1.35f;

    // 10. Mina Magnética (Ficha-Mina + Virar a Mesa)
    public const float MagneticMinePullRadiusUnits = 3.0f;
    public const float MagneticMineBasePullSpeedPx = 260f;
    public const float MagneticMineMaxPullVelocityPx = 380f;

    // 11. Drink da Casa (Coquetel Molotov + Open Bar)
    public const float HouseDrinkPuddleRadiusUnits = 2.8f;
    public const float HouseDrinkPuddleDuration = 5.0f;
    public const float HouseDrinkDpsMultiplier = 1.25f; // +25% DPS (18 -> 22,5 DPS)
    public const float HouseDrinkEnemySlowMultiplier = 0.80f; // -20% lentidão nos inimigos
    public const float HouseDrinkEnemySlowLingerSeconds = 0.25f;
    public const float HouseDrinkPlayerSpeedBonus = 0.15f; // +15% velocidade ao jogador
    public const float HouseDrinkPlayerSpeedLingerSeconds = 1.0f; // 1,0s após sair da poça
    public const float HouseDrinkBonusDropChance = 0.05f; // +5% chance de dropar bebida
    public const float HouseDrinkBonusDropCooldownSeconds = 8.0f; // teto: 1 drop extra a cada 8s

    // 12. Bolsa Giratória (Bolsa VIP + Blefe Perfeito)
    public const float SpinningBagDurationSeconds = 0.7f;
    public const float SpinningBagRadiusUnits = 1.8f;
    public const float SpinningBagTickIntervalSeconds = 0.25f;
    public const float SpinningBagDamageMultiplier = 0.55f;

    // 13. Bastão de Choque (Cassetete Tático + Troco em Sangue)
    public const float ShockBatonWaveRangeUnits = 4.5f;
    public const float ShockBatonWaveDamageMultiplier = 0.55f;
    public const float ShockBatonWaveHalfWidthPx = 38f;
    public const int ShockBatonBloodChangeKillWeight = 2;

    static readonly WeaponEvolutionSpec[] Specs =
    {
        new WeaponEvolutionSpec(
            WeaponEvolutionId.PistolasGemeas,
            "res://resources/weapons/PistolaNeon.tres",
            "Pistola",
            Passive.SaqueRapido,
            "Pistolas Gêmeas",
            DiamondColor,
            "Dispara 2 projéteis paralelos por tiro e ganha -15% no tempo de recarga.",
            "Cada projétil causa 65% do dano (130% total, nunca 200%)."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.TamborDaFortuna,
            "res://resources/weapons/RevolverHighRoller.tres",
            "Revólver",
            Passive.Critico777,
            "Tambor da Fortuna",
            DiamondColor,
            "Acertos Críticos ricocheteiam automaticamente para outro inimigo em até 5,0u (com linha de tiro livre).",
            "O ricochete causa 75% do dano e ocorre no máximo 1× por bala."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.CanoDuplo,
            "res://resources/weapons/EscopetaRoyalFlush.tres",
            "Escopeta",
            Passive.EfeitoDomino,
            "Cano Duplo",
            DiamondColor,
            "Além dos 6 chumbos, dispara uma onda explosiva frontal em cone (4,5u) causando 35% do dano total em área.",
            "Dispara 1 única onda por tiro (nunca 6 explosões separadas por chumbo)."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.RajadaDeFogo,
            "res://resources/weapons/M4Tatica.tres",
            "M4",
            Passive.MaoQuente,
            "Rajada de Fogo",
            DiamondColor,
            "Cada 4º disparo que acerta um alvo em chamas detona instantaneamente a queimadura restante em área curta (1,6u).",
            "Exige 4 acertos entre detonações."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.TiroPesado,
            "res://resources/weapons/AK47Cassino.tres",
            "AK-47",
            Passive.AllIn,
            "Tiro Pesado",
            DiamondColor,
            "Projéteis maiores ganham +1 de perfuração nativa e +40% de força de empurrão.",
            "Respeita o cooldown de empurrão de 0,25s por inimigo."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.Criometralhadora,
            "res://resources/weapons/SMGViceCity.tres",
            "Machine Gun",
            Passive.GeloNoCopo,
            "Criometralhadora",
            DiamondColor,
            "Acumula Carga Glacial; ao atingir 7 acertos no mesmo inimigo comum, congela o alvo por 1,0s.",
            "Imunidade pós-congelamento de 3,0s; Bosses nunca congelam (recebem -20% de lentidão reforçada)."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.BalaMarcada,
            "res://resources/weapons/LancaDados.tres",
            "Rifle de Caça",
            Passive.SangueFrio,
            "Bala Marcada",
            DiamondColor,
            "O 1º acerto aplica a marca Alvo da Casa por 4,0s; todo dano recebido pelo alvo marcado ganha +20% de bônus.",
            "Apenas 1 marca ativa por inimigo (sem empilhamento)."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.MiraLaser,
            "res://resources/weapons/SniperVip.tres",
            "Sniper",
            Passive.CalibrePesado,
            "Mira Laser",
            DiamondColor,
            "O tiro vira um feixe instantâneo que atravessa todos os inimigos em linha até o primeiro obstáculo sólido.",
            "Decaimento de -15% de dano por alvo atravessado (piso de 40%), mantendo recarga lenta."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.Granada,
            "res://resources/weapons/BombaDePavio.tres",
            "Bomba de Pavio",
            Passive.EfeitoDomino,
            "Granada",
            DiamondColor,
            "Ao detonar, ejeta 3 mini-bombas num raio de 1,8u que explodem 0,45s depois.",
            "Cada mini-bomba causa 30% do dano e respeita a Colisão Única."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.MinaMagnetica,
            "res://resources/weapons/FichaMina.tres",
            "Ficha-Mina",
            Passive.VirarAMesa,
            "Mina Magnética",
            DiamondColor,
            "Enquanto armada no chão, um ímã contínuo puxa inimigos comuns em 3,0u em direção ao centro até acionarem o gatilho (1,1u).",
            "Bosses e Cartas de Paus são imunes ao puxão; respeita a Colisão Única e o limite de 6 minas simultâneas."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.DrinkDaCasa,
            "res://resources/weapons/CoquetelMolotov.tres",
            "Coquetel Molotov",
            Passive.OpenBar,
            "Drink da Casa",
            DiamondColor,
            "Poça expande para 2,8u, dura 5,0s (+1,0s residual), ganha +25% DPS (22,5 DPS) e aplica -20% de lentidão nos inimigos. Pisar na própria poça dá +15% de velocidade ao jogador (+1,0s ao sair) e abates nela têm +5% de chance de dropar bebida.",
            "Poças sobrepostas não somam DPS entre si; teto de 1 drop extra de bebida a cada 8s."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.BolsaGiratoria,
            "res://resources/weapons/Boomerang.tres",
            "Bolsa VIP",
            Passive.BlefePerfeito,
            "Bolsa Giratória",
            DiamondColor,
            "No alcance máximo (ou ao bater em obstáculo sólido), gira estacionária por 0,7s acertando inimigos em 1,8u antes de retornar.",
            "Tick de dano no giro limitado a 1 acerto a cada 0,25s (55% do dano base)."),
        new WeaponEvolutionSpec(
            WeaponEvolutionId.BastaoDeChoque,
            "res://resources/weapons/MeleeArc.tres",
            "Cassetete Tático",
            Passive.TrocoEmSangue,
            "Bastão de Choque",
            DiamondColor,
            "Mantém o golpe corpo a corpo (3,1u–3,82u) e lança uma onda de choque frontal em linha reta (até 4,5u, parando no primeiro sólido) por 55% do dano. Abates do Bastão ou da onda contam em dobro (2×) para Troco em Sangue.",
            "Corte de projéteis permanece restrito ao arco corpo a corpo (3,1u–3,82u)."),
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
        if (name.Contains("sniper", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.MiraLaser;
        if (name.Contains("escopeta", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("shotgun", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.CanoDuplo;
        if (name.Contains("rev", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.TamborDaFortuna;
        if (name.Contains("m4", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.RajadaDeFogo;
        if (name.Contains("ak", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.TiroPesado;
        if (name.Contains("machine", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("metralhadora", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("smg", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("vice", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.Criometralhadora;
        if (name.Contains("rifle", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("dados", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.BalaMarcada;
        if (name.Contains("pistola", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("pistol", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.PistolasGemeas;
        if (name.Contains("bomba", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("pavio", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("granada", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.Granada;
        if (name.Contains("mina", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.MinaMagnetica;
        if (name.Contains("molotov", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("coquetel", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("drink", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.DrinkDaCasa;
        if (name.Contains("bolsa", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("boomerang", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.BolsaGiratoria;
        if (name.Contains("cassetete", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("melee", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("bast", StringComparison.OrdinalIgnoreCase)) return WeaponEvolutionId.BastaoDeChoque;
        return WeaponEvolutionId.None;
    }

    /// <summary>Mina Magnética (#115): Bosses e Cartas de Paus são 100% imunes ao puxão magnético.</summary>
    public static bool IsImmuneToMagneticPull(EnemyData data) =>
        data == null || data.IsBoss || data.Behavior == EnemyBehavior.Paus;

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

    /// <summary>Decaimento da Mira Laser: -15% por alvo atravessado, com piso fixo em 40%.</summary>
    public static float MiraLaserDamageMultiplier(int hitIndexZeroBased) =>
        MathF.Max(MiraLaserMinDamageMultiplier, 1f - MiraLaserDecayPerTarget * Math.Max(0, hitIndexZeroBased));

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

    /// <summary>Descrição curta (1 evolução por linha) de qual(is) arma(s) uma passiva evolui (aba PASSIVAS do Sandbox).</summary>
    public static string DescribeRecipesForPassive(Passive passive)
    {
        var lines = DescribeRecipeLinesForPassive(passive);
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    /// <summary>Lista de receitas individuais (uma por linha) evoluídas pela passiva dada.</summary>
    public static IReadOnlyList<string> DescribeRecipeLinesForPassive(Passive passive)
    {
        var items = new List<string>(2);
        for (int i = 0; i < Specs.Length; i++)
        {
            if (Specs[i].RequiredPassive != passive) continue;
            items.Add($"{Specs[i].BaseWeaponDisplayName} → {Specs[i].EvolvedName}");
        }
        return items;
    }

    /// <summary>Verifica se o identificador numérico carregado de save corresponde a uma evolução válida.</summary>
    public static WeaponEvolutionId Sanitize(int rawId)
    {
        var id = (WeaponEvolutionId)rawId;
        return id == WeaponEvolutionId.None || TryGetSpec(id, out _) ? id : WeaponEvolutionId.None;
    }
}
