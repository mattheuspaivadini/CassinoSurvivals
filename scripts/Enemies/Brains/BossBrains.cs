using Godot;

/// <summary>
/// A Rainha (Fase 5): ágil, média distância. Leque de Cartas, Espiral Real e Guarda da Corte.
/// Fúria: mais rápida e leque duplo. Trava: escudo, espiral intensa e 2 Cartas de Espadas.
/// </summary>
public class RainhaBrain : BossBrain
{
    static readonly Color CardColor = new Color(0.95f, 0.3f, 0.75f);
    static Texture2D cardSheet;
    public static void ClearTextureCache() => cardSheet = null;
    const float ShotSpeed = 6.5f;
    float strafe = 1f;
    int nextSuit;

    static Texture2D GetCardSheet()
    {
        if (cardSheet != null) return cardSheet;
        const string path = "res://assets/sprites/rainha_cartas_projetil.png";
        cardSheet = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        if (cardSheet == null)
        {
            string abs = ProjectSettings.GlobalizePath(path);
            if (System.IO.File.Exists(abs))
            {
                var img = new Image();
                if (img.Load(abs) == Error.Ok) cardSheet = ImageTexture.CreateFromImage(img);
            }
        }
        return cardSheet;
    }

    void FireCard(Vector2 dir, float speed)
    {
        int suit = nextSuit;
        nextSuit = (nextSuit + 1) & 3;
        EnemyProjectile.Fire(Self, Self.GlobalPosition, dir, speed, Data.ProjectileDamage * Self.DamageMultiplier,
            CardColor, radiusUnits: 0.25f, texture: GetCardSheet(), region: new Rect2(suit * 16, 0, 16, 22));
    }

    protected override float IdleGap => 1.6f;

    protected override Vector2 IdleMove(float dt, Vector2 toPlayer) => KeepDistance(toPlayer, 5f, 8f, Speed, ref strafe);

    protected override void ChooseAttack()
    {
        strafe = -strafe;
        float r = GD.Randf();
        if (r < 0.45f) Fan(Fury ? 2 : 1);
        else if (r < 0.8f) Spiral(3f, 0.12f);
        else Guard();
    }

    void Fan(int times)
    {
        for (int i = 0; i < times; i++)
        {
            Vector2 aim = Vector2.Zero;
            Then(0.6f, () =>
            {
                Self.PlayAttack(0.95f);
                AudioManager.Instance?.StartQueenCharge();
                Vector2 rawAim = PlayerPos - Self.GlobalPosition;
                aim = rawAim.LengthSquared() > 1e-6f ? rawAim.Normalized() : Vector2.Right;
                float coneLen = Mathf.Max(4f * Units.Px, ProjectileDistance(Self.GlobalPosition, aim, ShotSpeed * 4f * Units.Px));
                // Piscada do sprite durante a mira
                TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.15f, 0.15f), 0.7f);
                Telegraph.Cone(Self, Self.GlobalPosition, aim, coneLen, 50f, 0.6f, () =>
                {
                    TelegraphTint = null;
                    AudioManager.Instance?.PlayQueenRelease();
                    foreach (var d in EnemyRules.FanDirections(aim, 5, 50f))
                        FireCard(d, ShotSpeed);
                }, CancelOnChange(), sfx: false);
            });
            Hold(0.35f);
        }
        Hold(0.4f);
    }

    void Spiral(float seconds, float interval)
    {
        // Aviso visual 1.2s seguindo a Rainha no local onde ela está antes da espiral começar
        Then(1.2f, () =>
        {
            Self.PlayAttack(1.2f);
            AudioManager.Instance?.StartQueenCharge();
            TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.15f, 0.15f), 0.6f);
            Telegraph.Circle(Self, Self.GlobalPosition, 3.5f * Units.Px, 1.2f, null, CancelOnChange(), follow: Self, sfx: false);
        });
        
        float angle = 0f, shotTimer = 0f;
        Then(seconds, () =>
        {
            TelegraphTint = null;
            AudioManager.Instance?.PlayQueenSpiral();
            Self.PlayAttack(seconds);
        }, (dt, _) =>
        {
            shotTimer -= dt;
            if (shotTimer <= 0f)
            {
                shotTimer = interval;
                angle += Mathf.DegToRad(17f);
                for (int arm = 0; arm < 2; arm++)
                    FireCard(Vector2.FromAngle(angle + Mathf.Pi * arm), ShotSpeed * 0.8f);
            }
            return Vector2.Zero;
        });
        Hold(0.6f);
    }

    void PlaySummonFx()
    {
        GameFeel.PulseRing(Self, Self.GlobalPosition, Self.Radius * 2.4f, new Color(0.85f, 0.30f, 1f), 0.55f);
        GameFeel.PulseRing(Self, Self.GlobalPosition, Self.Radius * 1.6f, GameFeel.Gold, 0.40f);
        GameFeel.WorldBurst(Self, Self.GlobalPosition, GameFeel.Gold, 18, 220f);
        GameFeel.WorldBurst(Self, Self.GlobalPosition, GameFeel.Neon, 14, 170f);
    }

    void Guard()
    {
        Then(0.55f, () =>
        {
            Self.PlaySpecialAnim("invocar", 1.15f);
            TelegraphTint = new Color(1f, 0.55f, 1f);
            PlaySummonFx();
        });
        Then(0.60f, () =>
        {
            TelegraphTint = null;
            GameFeel.PulseRing(Self, Self.GlobalPosition, Self.Radius * 2.2f, GameFeel.Gold, 0.35f);
            Summon(EnemyKind.Ficha, 6, 14);
            Summon(EnemyKind.CartaEspadas, 2, 14);
            Summon(EnemyKind.CartaOuros, 1, 14);
        });
    }

    protected override void LockSequence()
    {
        Then(0.75f, () =>
        {
            Self.PlaySpecialAnim("invocar", 0.75f);
            TelegraphTint = new Color(1f, 0.55f, 1f);
            PlaySummonFx();
            Summon(EnemyKind.CartaEspadas, 3, 16);
            Summon(EnemyKind.Ficha, 4, 16);
        });
        Then(0f, () => TelegraphTint = null);
        Spiral(7f, 0.08f);
    }
}

/// <summary>
/// O Rei de Paus (Fase 10): pesado, avança firme. Impacto do Cetro, Avanço Soberano e Decreto.
/// Fúria: onda de choque extra e investida dupla. Trava: Cetro, Avanço, Cetro + Paus e Ouros.
/// </summary>
public class ReiBrain : BossBrain
{
    const float CetroRadius = 4.5f;
    const float ShockRadius = 7.2f;
    const float ChargeSpeed = 13f;

    protected override float IdleGap => 1.4f;

    protected override Vector2 IdleMove(float dt, Vector2 toPlayer) => Self.SteerTo(PlayerPos, Speed);

    protected override void ChooseAttack()
    {
        float r = GD.Randf();
        if (r < 0.60f) Cetro();
        else if (r < 0.82f) Avanco(Fury ? 2 : 1);
        else Decreto();
    }

    void Cetro()
    {
        if (GD.Randf() < 0.35f)
        {
            Then(1f, () =>
            {
                Self.PlaySpecialAnim("cajado", 1.0f);
                // Piscada do sprite durante o aviso
                TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.15f, 0.15f), 0.7f);
                Vector2 center = Self.GlobalPosition;
                bool fury = Fury;
                var cancel = CancelOnChange();
                Telegraph.Circle(Self, center, CetroRadius * Units.Px, 1f, () =>
                {
                    TelegraphTint = null;
                    HurtPlayerInCircle(center, CetroRadius * Units.Px, Hit(2f));
                    AudioManager.Instance?.PlayEnemyDeath();
                    if (fury)
                        Telegraph.Circle(Self, center, ShockRadius * Units.Px, 0.5f, () => HurtPlayerInCircle(center, ShockRadius * Units.Px, Hit(1.2f)), cancel);
                }, cancel);
            });
            Hold(Fury ? 0.8f : 0.5f);
            return;
        }

        const float LeapTime = 0.85f;
        Vector2 from = Vector2.Zero, target = Vector2.Zero;
        float t = 0f;
        Then(LeapTime, () =>
        {
            from = Self.GlobalPosition;
            target = PlayerPos;
            t = 0f;
            SetAirborne(true);
            ContactDamage = false;
            Self.PlaySpecialAnim("cajado", LeapTime + 0.35f);
            // Piscada do sprite + círculo de aviso no alvo
            TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.15f, 0.15f), 0.6f);
            Telegraph.Circle(Self, target, CetroRadius * Units.Px, LeapTime, null, CancelOnChange());
        }, (dt, _) =>
        {
            t = Mathf.Min(1f, t + dt / LeapTime);
            Self.Teleport(from.Lerp(target, t));
            Self.Sprite.Offset = new Vector2(0f, -Mathf.Sin(Mathf.Pi * t) * 22f);
            return Vector2.Zero;
        });
        Then(Fury ? 0.8f : 0.5f, () =>
        {
            Self.Teleport(target);
            Self.Sprite.Offset = Vector2.Zero;
            SetAirborne(false);
            ContactDamage = true;
            TelegraphTint = null;
            HurtPlayerInCircle(target, CetroRadius * Units.Px, Hit(2f));
            AudioManager.Instance?.PlayEnemyDeath();
            if (Fury && !LockPending)
                Telegraph.Circle(Self, target, ShockRadius * Units.Px, 0.5f, () => HurtPlayerInCircle(target, ShockRadius * Units.Px, Hit(1.2f)), CancelOnChange());
        });
    }

    public override void OnDeath()
    {
        Self.Sprite.Offset = Vector2.Zero;
        Self.SetSolid(true);
        base.OnDeath();
    }

    /// <summary>Alinha no eixo horizontal ou vertical e investe até bater; fica 1s vulnerável parado.</summary>
    void Avanco(int times)
    {
        for (int i = 0; i < times; i++)
        {
            ChargeAttack(() =>
            {
                Vector2 d = PlayerPos - Self.GlobalPosition;
                if (d.LengthSquared() < 1e-6f) return Vector2.Right;
                return Mathf.Abs(d.X) >= Mathf.Abs(d.Y)
                    ? new Vector2(d.X >= 0f ? 1f : -1f, 0f)
                    : new Vector2(0f, d.Y >= 0f ? 1f : -1f);
            }, 0.7f, ChargeSpeed, 20f, 2f, 1f, chargeAnim: "ombrada", stunAnim: "colisao", kingSfx: true);
        }
    }

    void PlaySummonFx()
    {
        GameFeel.PulseRing(Self, Self.GlobalPosition, Self.Radius * 2.5f, new Color(1f, 0.55f, 0.10f), 0.55f);
        GameFeel.PulseRing(Self, Self.GlobalPosition, Self.Radius * 1.7f, GameFeel.Gold, 0.40f);
        GameFeel.WorldBurst(Self, Self.GlobalPosition, new Color(1f, 0.55f, 0.10f), 20, 240f);
        GameFeel.WorldBurst(Self, Self.GlobalPosition, GameFeel.Gold, 16, 180f);
    }

    void Decreto()
    {
        Then(0.45f, () =>
        {
            Self.PlaySpecialAnim("cajado", 0.9f);
            TelegraphTint = new Color(1f, 0.72f, 0.25f);
            PlaySummonFx();
        });
        Then(0.45f, () =>
        {
            TelegraphTint = null;
            GameFeel.PulseRing(Self, Self.GlobalPosition, Self.Radius * 2.2f, GameFeel.Gold, 0.35f);
            Summon(EnemyKind.CartaPaus, 2, 14);
            Summon(EnemyKind.CartaOuros, 2, 14);
            Summon(EnemyKind.CartaEspadas, 2, 14);
        });
    }

    protected override void LockSequence()
    {
        Then(0.55f, () =>
        {
            Self.PlaySpecialAnim("cajado", 0.55f);
            PlaySummonFx();
            Summon(EnemyKind.CartaPaus, 2, 16);
            Summon(EnemyKind.CartaOuros, 2, 16);
            Summon(EnemyKind.CartaEspadas, 2, 16);
        });
        Cetro();
        Avanco(1);
        Cetro();
        Hold(1.5f);
    }
}

/// <summary>
/// O Tigrinho (Fase 15, chefe final). Pulo do Tigre (área no chão, pousa causando dano),
/// Avanço do Tigre (linha vermelha e investida) e Invocação de Lacaios.
/// Fúria: 2 pulos seguidos. Trava: 3 pulos e lacaios.
/// </summary>
public class TigrinhoBrain : BossBrain
{
    const float JumpRadius = 2.5f;
    const float JumpTime = 1f;
    const float ChargeSpeed = 15f;
    static readonly EnemyKind[] Minions = { EnemyKind.Ficha, EnemyKind.Champanhe, EnemyKind.CartaEspadas, EnemyKind.CartaOuros };

    protected override float IdleGap => 1.3f;

    protected override Vector2 IdleMove(float dt, Vector2 toPlayer) => Self.SteerTo(PlayerPos, Speed);

    protected override void ChooseAttack()
    {
        float r = GD.Randf();
        if (r < 0.45f) { Jump(); if (Fury) Jump(); }
        else if (r < 0.85f) ChargeAttack(() =>
        {
            Vector2 d = PlayerPos - Self.GlobalPosition;
            return d.LengthSquared() > 1e-6f ? d.Normalized() : Vector2.Right;
        }, 0.8f, ChargeSpeed, 16f, 2f, 0.6f);
        else Lacaios();
    }

    /// <summary>Marca a área sob o jogador, salta em arco por cima de tudo e pousa causando dano.</summary>
    void Jump()
    {
        Vector2 from = Vector2.Zero, target = Vector2.Zero;
        float t = 0f;
        Then(JumpTime, () =>
        {
            from = Self.GlobalPosition;
            target = PlayerPos;
            t = 0f;
            SetAirborne(true);
            ContactDamage = false;
            // Piscada do sprite durante o aviso
            TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.15f, 0.15f), 0.7f);
            Telegraph.Circle(Self, target, JumpRadius * Units.Px, JumpTime, null, CancelOnChange());
        }, (dt, _) =>
        {
            t = Mathf.Min(1f, t + dt / JumpTime);
            Self.Teleport(from.Lerp(target, t));
            Self.Sprite.Offset = new Vector2(0f, -Mathf.Sin(Mathf.Pi * t) * 18f);
            return Vector2.Zero;
        });
        Then(0.6f, () =>
        {
            Self.Teleport(target);
            Self.Sprite.Offset = Vector2.Zero;
            SetAirborne(false);
            ContactDamage = true;
            TelegraphTint = null;
            HurtPlayerInCircle(target, JumpRadius * Units.Px, Hit(1.6f));
            AudioManager.Instance?.PlayEnemyDeath();
        });
    }

    void Lacaios()
    {
        Then(0.9f, () =>
        {
            // Telegraph: círculo de aviso ao redor do Tigrinho antes de invocar
            TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.3f, 0.6f), 0.5f);
            Telegraph.Circle(Self, Self.GlobalPosition, 3.5f * Units.Px, 0.9f, () =>
            {
                TelegraphTint = null;
                int total = GD.RandRange(3, 5);
                for (int i = 0; i < total; i++) Summon(Minions[GD.RandRange(0, Minions.Length - 1)], 1, 10);
            }, CancelOnChange());
        });
    }

    public override void OnDeath()
    {
        Self.Sprite.Offset = Vector2.Zero;
        base.OnDeath();
    }

    protected override void LockSequence()
    {
        Lacaios();
        Jump();
        Jump();
        Jump();
        Hold(1f);
    }
}

/// <summary>
/// A Máquina de Caça-Níquel (Fase 15, Boss Final — PDF seção 8):
/// Giro da Casa (3 Espadas / 3 Bombas / 3 Fichas), Fúria JACKPOT 777 (&lt; 35% HP) e
/// Travas de Fase em 65% e 35% com grade metálica bloqueando o visor durante o Bônus da Casa.
/// </summary>
public class MaquinaCacaNiquelBrain : BossBrain
{
    static readonly float[] SlotLocks = { 0.65f, 0.35f };
    static readonly Color SwordColor = new Color(1f, 0.35f, 0.55f);
    static readonly Color JackpotColor = new Color(1f, 0.85f, 0.15f);
    static Texture2D chipTexture;
    public static void ClearTextureCache()
    {
        chipTexture = null;
        RainhaBrain.ClearTextureCache();
    }
    const float ShotSpeed = 9.2f;
    const float BombRadiusUnits = 2.1f;
    const float PuddleRadiusUnits = 2.0f;
    const float PuddleDps = 12f;
    const float PuddleDuration = 8f;
    float strafe = 1f;

    static Texture2D GetChipTexture()
    {
        if (chipTexture != null) return chipTexture;
        const string path = "res://assets/sprites/ficha_dourada.png";
        chipTexture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        if (chipTexture == null)
        {
            string abs = ProjectSettings.GlobalizePath(path);
            if (System.IO.File.Exists(abs))
            {
                var img = new Image();
                if (img.Load(abs) == Error.Ok) chipTexture = ImageTexture.CreateFromImage(img);
            }
        }
        return chipTexture;
    }

    public override bool AllowFlipH => false;
    protected override float FuryThreshold => 0.35f;
    protected override float[] LockThresholds => SlotLocks;
    protected override float IdleGap => 0.75f;

    protected override Vector2 IdleMove(float dt, Vector2 toPlayer) =>
        KeepDistance(toPlayer, 4.5f, 8.5f, Speed, ref strafe);

    protected override void ChooseAttack()
    {
        strafe = -strafe;
        float spinTime = Fury ? 0.75f : 1.1f;
        Then(spinTime, () => Self.PlaySpecialAnim("spin", spinTime));

        if (Fury)
        {
            Then(1.1f, () =>
            {
                Self.PlaySpecialAnim("trans_777", 1.1f);
                Summon(EnemyKind.CartaEspadas, 1, 18);
                Summon(EnemyKind.CartaOuros, 1, 18);
            });
            ChuvaExplosiva(10, withVisualAnim: false);
            RajadaDaCasa(withVisualAnim: false, color: JackpotColor);
            Hold(0.25f);
            return;
        }

        float r = GD.Randf();
        if (r < 0.38f) RajadaDaCasa(withVisualAnim: true, color: SwordColor);
        else if (r < 0.76f) ChuvaExplosiva(GD.RandRange(8, 11), withVisualAnim: true);
        else TrocoDaCasa();
    }

    void RajadaDaCasa(bool withVisualAnim, Color color)
    {
        float interval = Fury ? 0.16f : 0.22f;
        const float waveWarnTime = 0.26f;
        float finalDur = 5f * (waveWarnTime + 0.04f) + 4f * interval + 0.25f;
        if (withVisualAnim)
        {
            Then(1.1f, () => Self.PlaySpecialAnim("trans_espadas", 1.1f));
            Then(0.1f, () => Self.PlaySpecialAnim("final_espadas", finalDur));
        }
        float radialMaxPx = ShotSpeed * 4f * Units.Px;
        float fanMaxPx = ShotSpeed * 1.05f * 4f * Units.Px;
        for (int wave = 0; wave < 5; wave++)
        {
            float angleOffset = wave * 15f;
            bool aimedFan = (wave & 1) == 0;
            Vector2 lockedAim = Vector2.Right;

            // Telegraph: faixas individuais mostrando o alcance real de cada projétil até bater em parede
            Then(waveWarnTime, () =>
            {
                TelegraphTint = Self.Data.Color.Lerp(color, 0.6f);
                var cancel = CancelOnChange();
                float baseRad = Mathf.DegToRad(angleOffset);
                for (int i = 0; i < 8; i++)
                {
                    Vector2 dir = Vector2.FromAngle(baseRad + i * Mathf.Pi * 0.25f);
                    float len = ProjectileDistance(Self.GlobalPosition, dir, radialMaxPx);
                    Telegraph.Line(Self, Self.GlobalPosition, Self.GlobalPosition + dir * len, 0.22f * Units.Px, waveWarnTime, null, cancel);
                }
                if (aimedFan)
                {
                    Vector2 d = PlayerPos - Self.GlobalPosition;
                    lockedAim = d.LengthSquared() > 1e-6f ? d.Normalized() : Vector2.Right;
                    foreach (var fanDir in EnemyRules.FanDirections(lockedAim, 3, 28f))
                    {
                        float len = ProjectileDistance(Self.GlobalPosition, fanDir, fanMaxPx);
                        Telegraph.Line(Self, Self.GlobalPosition, Self.GlobalPosition + fanDir * len, 0.22f * Units.Px, waveWarnTime, null, cancel);
                    }
                }
            });

            Then(0.04f, () =>
            {
                TelegraphTint = null;
                FireEightWayWaveImmediate(angleOffset, aimedFan, lockedAim, color);
            });
            if (wave < 4) Hold(interval);
        }
        Hold(0.35f);
    }

    void FireEightWayWaveImmediate(float offsetDegrees, bool aimedFan, Vector2 lockedAim, Color color)
    {
        var chip = GetChipTexture();
        float baseRad = Mathf.DegToRad(offsetDegrees);
        for (int i = 0; i < 8; i++)
        {
            Vector2 dir = Vector2.FromAngle(baseRad + i * Mathf.Pi * 0.25f);
            EnemyProjectile.Fire(Self, Self.GlobalPosition, dir, ShotSpeed, Data.ProjectileDamage * Self.DamageMultiplier, color, texture: chip);
        }
        if (aimedFan)
        {
            foreach (var d in EnemyRules.FanDirections(lockedAim, 3, 28f))
                EnemyProjectile.Fire(Self, Self.GlobalPosition, d, ShotSpeed * 1.05f, Data.ProjectileDamage * Self.DamageMultiplier, color, texture: chip);
        }
    }

    void ChuvaExplosiva(int count, bool withVisualAnim)
    {
        if (withVisualAnim)
        {
            Then(1.1f, () => Self.PlaySpecialAnim("trans_bombas", 1.1f));
            Then(0.1f, () => Self.PlaySpecialAnim("final_bombas", 1.5f));
        }
        Then(1.05f, () =>
        {
            float blastR = BombRadiusUnits * Units.Px;
            float puddleR = PuddleRadiusUnits * Units.Px;
            bool golden = Fury;
            var cancel = CancelOnChange();
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = i == 0 ? PlayerPos : (i == 1 ? PickNearPlayerBombPos() : PickBombPos());
                Telegraph.Circle(Self, pos, blastR, 1.0f, () =>
                {
                    HurtPlayerInCircle(pos, blastR, Hit(1.4f));
                    AudioManager.Instance?.PlayEnemyDeath();
                    Node parent = Self.GetTree()?.CurrentScene ?? Self.GetParent();
                    if (parent == null) return;
                    var puddle = new ChampagnePuddle();
                    parent.AddChild(puddle);
                    puddle.Setup(pos, puddleR, blastR, PuddleDps * Self.DamageMultiplier, PuddleDuration, golden);
                }, cancel);
            }
        });
        Hold(0.45f);
    }

    Vector2 PickNearPlayerBombPos()
    {
        Vector2 candidate = PlayerPos + Vector2.FromAngle(GD.Randf() * Mathf.Tau) * 2.2f * Units.Px;
        var arena = Arena.Instance;
        if (arena == null) return candidate;
        Rect2 b = arena.Bounds.Grow(-2f * Units.Px);
        candidate = new Vector2(
            Mathf.Clamp(candidate.X, b.Position.X, b.End.X),
            Mathf.Clamp(candidate.Y, b.Position.Y, b.End.Y));
        return arena.IsSolid(candidate) ? PlayerPos : candidate;
    }

    Vector2 PickBombPos()
    {
        var arena = Arena.Instance;
        if (arena == null) return PlayerPos + Vector2.FromAngle(GD.Randf() * Mathf.Tau) * GD.RandRange(2, 5) * Units.Px;
        Rect2 b = arena.Bounds.Grow(-2f * Units.Px);
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 p = new Vector2(
                (float)GD.RandRange(b.Position.X, b.End.X),
                (float)GD.RandRange(b.Position.Y, b.End.Y));
            if (!arena.IsSolid(p)) return p;
        }
        return PlayerPos;
    }

    void TrocoDaCasa()
    {
        Then(1.1f, () => Self.PlaySpecialAnim("trans_fichas", 1.1f));
        Then(1.0f, () =>
        {
            Self.PlaySpecialAnim("final_fichas", 1.0f);
            TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.85f, 0.15f), 0.6f);
        });
        Then(0.35f, () =>
        {
            TelegraphTint = null;
            Summon(EnemyKind.CartaEspadas, 2, 18);
            Summon(EnemyKind.CartaOuros, 2, 18);
            Summon(EnemyKind.CartaPaus, 2, 18);
            Summon(EnemyKind.CartaCopas, 1, 18);
            Summon(EnemyKind.Champanhe, 2, 18);
        });
    }

    protected override void LockSequence()
    {
        int lockIdx = LockIndex;
        Then(0.8f, () =>
        {
            Self.PlaySpecialAnim("spin", 0.8f);
            TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.3f, 0.6f), 0.5f);
        }, (dt, _) =>
        {
            Vector2 center = ArenaCenter;
            float arrive = 0.25f * Units.Px;
            if ((center - Self.GlobalPosition).LengthSquared() <= arrive * arrive) return Vector2.Zero;
            return Self.SteerTo(center, Speed * 1.4f);
        });
        Then(0f, () =>
        {
            TelegraphTint = null;
            Summon(EnemyKind.CartaEspadas, 2, 20);
            Summon(EnemyKind.CartaOuros, 2, 20);
            Summon(EnemyKind.Champanhe, 2, 20);
        });
        for (int cycle = 0; cycle < 2; cycle++)
        {
            ChuvaExplosiva(7, withVisualAnim: false);
            RajadaDaCasa(withVisualAnim: false, color: JackpotColor);
        }
        if (lockIdx == 1)
            Then(1.1f, () => Self.PlaySpecialAnim("trans_777", 1.1f));
        Hold(0.4f);
    }

    public override void Draw(Enemy canvas)
    {
        base.Draw(canvas);
        if (!Invulnerable) return;

        // Grade metálica fechada sobre o visor enquanto a trava de fase bloqueia tiros.
        float w = Self.Radius * 0.75f;
        float h = Self.Radius * 0.9f;
        var rect = new Rect2(-w * 0.5f, -h * 0.65f, w, h);
        canvas.DrawRect(rect, new Color(0.18f, 0.20f, 0.25f, 0.45f));
        canvas.DrawRect(rect, new Color(0.75f, 0.80f, 0.88f, 0.92f), filled: false, width: 3f);
        for (int i = 1; i <= 4; i++)
        {
            float x = rect.Position.X + rect.Size.X * (i / 5f);
            canvas.DrawLine(new Vector2(x, rect.Position.Y), new Vector2(x, rect.End.Y), new Color(0.82f, 0.86f, 0.92f, 0.95f), 3f);
        }
        for (int j = 1; j <= 2; j++)
        {
            float y = rect.Position.Y + rect.Size.Y * (j / 3f);
            canvas.DrawLine(new Vector2(rect.Position.X, y), new Vector2(rect.End.X, y), new Color(0.82f, 0.86f, 0.92f, 0.95f), 2.5f);
        }
    }
}
