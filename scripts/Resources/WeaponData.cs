using Godot;

/// <summary>Definição estática de uma arma. Os valores por nível são calculados aqui; o estado de runtime fica em WeaponInstance.</summary>
[GlobalClass]
public partial class WeaponData : Resource
{
    [Export] public string WeaponName { get; set; } = "Arma";
    [Export] public Color ProjectileColor { get; set; } = Colors.White;

    [ExportGroup("Visual")]
    /// <summary>Sprite da arma orbitante; o cano aponta para +X.</summary>
    [Export] public Texture2D WeaponSprite { get; set; }
    [Export] public float WeaponSpriteScale { get; set; } = 1f;
    /// <summary>X absoluto da ponta do cano em pixels de textura (coluna final do sprite).</summary>
    [Export] public float MuzzleOffsetPx { get; set; } = 11f;
    /// <summary>Y absoluto do centro do cano no sprite individual, em pixels de textura.</summary>
    [Export] public float MuzzleOffsetY { get; set; } = 1.5f;
    /// <summary>Linha de 48x16 da folha com os frames de tiro DESTA arma; -1 = deduzir pelo nome.</summary>
    [Export] public int FiringRowIndex { get; set; } = -1;

    [ExportGroup("Dano")]
    [Export] public float BaseDamage { get; set; } = 10f;

    [ExportGroup("Pente")]
    [Export] public int BaseMagazine { get; set; } = 8;

    [ExportGroup("Recarga")]
    [Export] public float BaseReloadTime { get; set; } = 1.5f;
    [Export] public float MinReloadTime { get; set; } = 0.25f;

    [ExportGroup("Disparo")]
    /// <summary>Segundos entre tiros enquanto há balas.</summary>
    [Export] public float FireInterval { get; set; } = 0.25f;
    [Export] public int ProjectilesPerShot { get; set; } = 1;
    /// <summary>Abertura total do leque em graus (só com mais de 1 projétil).</summary>
    [Export] public float SpreadAngle { get; set; } = 0f;
    /// <summary>Alcance em unidades de mundo (1 unidade = Units.Px pixels).</summary>
    [Export] public float Range { get; set; } = 10f;

    public const float DamageBonusPerLevel = 0.10f;
    public const float MagazineBonusPerLevel = 0.10f;
    public const float ReloadReductionPerLevel = 0.04f;
    public const int FireRateMilestoneLevel = 5;
    public const float FireRateMilestoneBonus = 0.15f;
    public const int GoldenLevel = 10;
    public const float GoldenDamageBonus = 0.20f;

    [ExportGroup("Projétil")]
    /// <summary>Velocidade do projétil em pixels por segundo (já em coordenadas do Godot).</summary>
    [Export] public float ProjectileSpeed { get; set; } = 1000f;
    [Export] public float ProjectileLifetime { get; set; } = 1.2f;
    /// <summary>Inimigos atravessados além do primeiro (0 = para no 1º alvo; Sniper = 2, atinge até 3).</summary>
    [Export] public int PierceCount { get; set; } = 0;
    /// <summary>Folha de balas (gun_sprite_sheet.png) e o recorte exato da bala desta arma.</summary>
    [Export] public Texture2D ProjectileSheet { get; set; }
    [Export] public Rect2 ProjectileRegion { get; set; }
    /// <summary>Escala única aplicada ao recorte da bala (pixels de textura × scale). Padrão: 9×5 → 21,6×12 px.</summary>
    [Export] public float ProjectileScale { get; set; } = 2.4f;

    [ExportGroup("Áudio")]
    /// <summary>Som de disparo desta arma; se vazio, o WeaponSystem resolve pelo nome.</summary>
    [Export] public AudioStream FireSound { get; set; }
    /// <summary>Pitch base do disparo (variação aleatória de ±0,04 aplicada na reprodução).</summary>
    [Export] public float FirePitchScale { get; set; } = 1.0f;

    /// <summary>Bônus aditivo de dano por nível: +10%/nv + 20% no Nv 10 (Arma Dourada = 210% do base).</summary>
    public float LevelDamageBonus(int level)
    {
        int lv = Mathf.Clamp(level, 1, WeaponInstance.MaxLevel);
        return DamageBonusPerLevel * (lv - 1) + (lv >= GoldenLevel ? GoldenDamageBonus : 0f);
    }

    public float Damage(int level) => BaseDamage * (1f + LevelDamageBonus(level));

    /// <summary>
    /// Fórmula de dano em 2 camadas:
    /// DanoBase × (1 + BônusNívelArma) × (1 + Arsenal + MelhoriasDano + BebidaDano + SaqueRápido) × Crítico.
    /// </summary>
    public float ComputeShotDamage(int level, float arsenalBonus, float runDamageBonus, float critMultiplier = 1f) =>
        BaseDamage * (1f + LevelDamageBonus(level)) * (1f + arsenalBonus + runDamageBonus) * critMultiplier;

    /// <summary>Pente por nível (PDF, seção 4): ceil(PenteBase × (1 + 0,10 × (Nivel - 1))).</summary>
    public int Magazine(int level)
    {
        int lv = Mathf.Clamp(level, 1, WeaponInstance.MaxLevel);
        return Mathf.Max(1, Mathf.CeilToInt(BaseMagazine * (1f + MagazineBonusPerLevel * (lv - 1)) - 0.0001f));
    }

    /// <summary>Recarga por nível: -4% por nível (teto -36% no Nv 10).</summary>
    public float ReloadTime(int level)
    {
        int lv = Mathf.Clamp(level, 1, WeaponInstance.MaxLevel);
        return Mathf.Max(MinReloadTime, BaseReloadTime * (1f - ReloadReductionPerLevel * (lv - 1)));
    }

    /// <summary>Marco Nv 5 (PDF, seção 4): +15% de cadência de tiro permanente.</summary>
    public float FireRateBonus(int level) => level >= FireRateMilestoneLevel ? FireRateMilestoneBonus : 0f;

    public float FireIntervalAt(int level) => FireInterval / (1f + FireRateBonus(level));

    // ---- #111: crescimento exclusivo por nível do Cassetete Tático (MeleeArc) ----
    /// <summary>Ganho de arco por nível em graus (MeleeArc; +4°/nv, 115° Nv 1 → 151° Nv 10).</summary>
    public const float MeleeArcAnglePerLevel = 4f;
    /// <summary>Ganho de alcance por nível em unidades (MeleeArc; +0.08u/nv, 3.1u Nv 1 → 3.82u Nv 10).</summary>
    public const float MeleeRangePerLevel = 0.08f;

    /// <summary>Abertura total do arco de golpe em graus no nível dado (MeleeArc).</summary>
    public float ArcAngleAt(int level)
    {
        int lv = Mathf.Clamp(level, 1, WeaponInstance.MaxLevel);
        return MeleeArcAngle + MeleeArcAnglePerLevel * (lv - 1);
    }

    /// <summary>Alcance do golpe em unidades no nível dado (MeleeArc; cresce além do Range base).</summary>
    public float MeleeRangeAt(int level)
    {
        int lv = Mathf.Clamp(level, 1, WeaponInstance.MaxLevel);
        return Range + MeleeRangePerLevel * (lv - 1);
    }

    /// <summary>
    /// Comportamento da arma no disparo (PDF, seção 4 e Issue #110).
    /// Ballistic = projétil reto (padrão das 8 armas atuais, compatível).
    /// ExplosiveLob = arremesso em parábola que detona em área (Bomba de Pavio).
    /// Mine = ficha-mina de proximidade (Ficha-Mina).
    /// HazardLob = coquetel que deixa poça aliada (Coquetel Molotov).
    /// Boomerang / MeleeArc = reservados para a issue #111.
    /// </summary>
    public enum WeaponBehavior
    {
        Ballistic,
        ExplosiveLob,
        Mine,
        HazardLob,
        Boomerang,
        MeleeArc,
    }

    [ExportGroup("Comportamento")]
    [Export] public WeaponBehavior Behavior { get; set; } = WeaponBehavior.Ballistic;

    [ExportGroup("Comportamento (retorno/melee — Issue #111)")]
    /// <summary>Abertura total do arco de golpe em graus no Nv 1 (MeleeArc; base 115°, +4°/nv até 151° no Nv 10).</summary>
    [Export] public float MeleeArcAngle { get; set; } = 0f;
    /// <summary>Velocidade do empurrão firme em px/s aplicado aos inimigos atingidos pelo golpe (MeleeArc).</summary>
    [Export] public float MeleePushSpeedPx { get; set; } = 0f;
    /// <summary>Cooldown interno do corta-projéteis em segundos (MeleeArc; 0.45s).</summary>
    [Export] public float ProjectileCutCooldown { get; set; } = 0f;
    /// <summary>Bônus de velocidade/alcance por 1 bala extra no pente (Boomerang; +10%).</summary>
    [Export] public float BoomerangBonusPerMagazine { get; set; } = 0f;

    [ExportGroup("Comportamento (explosivos/área — Issue #110)")]
    /// <summary>Raio da explosão em unidades de mundo (ExplosiveLob e Mine).</summary>
    [Export] public float BlastRadius { get; set; } = 0f;
    /// <summary>Raio de gatilho da mina em unidades de mundo (Mine).</summary>
    [Export] public float MineTriggerRadius { get; set; } = 0f;
    /// <summary>Duração da lentidão da mina em segundos (Mine).</summary>
    [Export] public float MineSlowDuration { get; set; } = 0f;
    /// <summary>Multiplicador de velocidade da lentidão da mina (Mine, 1f = sem lentidão).</summary>
    [Export] public float MineSlowMultiplier { get; set; } = 1f;
    /// <summary>Raio da poça aliada em unidades de mundo (HazardLob).</summary>
    [Export] public float PuddleRadius { get; set; } = 0f;
    /// <summary>Duração total da poça aliada em segundos (HazardLob).</summary>
    [Export] public float PuddleDuration { get; set; } = 0f;
    /// <summary>Dano por segundo da poça aliada (HazardLob).</summary>
    [Export] public float PuddleDPS { get; set; } = 0f;
    /// <summary>Intervalo entre ticks da poça aliada em segundos (HazardLob).</summary>
    [Export] public float PuddleTickInterval { get; set; } = 0f;
}
