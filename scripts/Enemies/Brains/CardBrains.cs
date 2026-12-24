using System.Collections.Generic;
using Godot;

/// <summary>Carta de Espadas (♠): para, mira por 0,6s (piscada vermelha) e desliza rápido em linha reta (175% da velocidade).</summary>
public class EspadasBrain : EnemyBrain
{
    const float AimTime = 0.6f;
    const float ChargeMultiplier = 1.75f;
    const float TriggerRange = 6f;   // unidades
    const float ChargeDistance = 7f; // unidades
    const float Recover = 0.6f;

    enum State { Chase, Aim, Charge, Recover }
    State state;
    float timer, cooldown = 1f;
    Vector2 chargeDir;

    public override bool FacePlayer => state == State.Aim;

    public override Vector2 Think(float dt, Vector2 toPlayer)
    {
        timer -= dt;
        cooldown -= dt;
        switch (state)
        {
            case State.Aim:
                SnapVelocity = true;
                // Piscada de aviso durante a mira
                {
                    float pulse = Mathf.Sin(timer * 25f) * 0.5f + 0.5f;
                    TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.15f, 0.15f), pulse * 0.7f);
                }
                if (timer <= 0f) { state = State.Charge; timer = ChargeDistance / (Self.MoveSpeed * ChargeMultiplier); ContactScale = 1.5f; TelegraphTint = null; }
                return Vector2.Zero;

            case State.Charge:
                if (timer <= 0f || FreeDistance(Self.GlobalPosition, chargeDir, Self.Radius + 0.3f * Units.Px) < 1f)
                { state = State.Recover; timer = Recover; ContactScale = 1f; }
                return chargeDir * Self.MoveSpeed * ChargeMultiplier * Units.Px;

            case State.Recover:
                if (timer <= 0f) { state = State.Chase; SnapVelocity = false; cooldown = 1.2f; }
                return Vector2.Zero;
        }

        float range = TriggerRange * Units.Px;
        Vector2 playerPos = Self.GlobalPosition + toPlayer;
        if (cooldown <= 0f && toPlayer.LengthSquared() <= range * range && HasLineOfSight(playerPos))
        {
            state = State.Aim;
            timer = AimTime;
            chargeDir = toPlayer.LengthSquared() > 1e-6f ? toPlayer.Normalized() : Vector2.Right;
            float len = Mathf.Min(ChargeDistance * Units.Px, FreeDistance(Self.GlobalPosition, chargeDir, ChargeDistance * Units.Px));
            Telegraph.Line(Self, Self.GlobalPosition, Self.GlobalPosition + chargeDir * len, Self.Radius, AimTime, null, () => Self.IsDead);
            return Vector2.Zero;
        }
        return Self.SteerTo(playerPos, Self.MoveSpeed);
    }

    public override void OnDeath()
    {
        TelegraphTint = null;
    }
}

/// <summary>Carta de Ouros (♦): mantém distância média e dispara um losango a cada 2,2s (com aviso de 0,3s).</summary>
public class OurosBrain : EnemyBrain
{
    const float FireInterval = 2.2f;
    const float ProjectileSpeed = 6.5f;
    const float AimWarnTime = 0.3f;
    static readonly Color DiamondColor = new Color(1f, 0.2f, 0.25f);

    float fireTimer = 1.2f, strafe = 1f, strafeTimer;
    float aimTimer = 0f;
    Vector2 aimDir;

    public override bool FacePlayer => true;

    public override Vector2 Think(float dt, Vector2 toPlayer)
    {
        fireTimer -= dt;
        strafeTimer -= dt;
        if (strafeTimer <= 0f) { strafe = GD.Randf() < 0.5f ? -1f : 1f; strafeTimer = 1.5f + GD.Randf(); }

        Vector2 playerPos = Self.GlobalPosition + toPlayer;
        float range = 9f * Units.Px;

        if (aimTimer > 0f)
        {
            aimTimer -= dt;
            // Piscada de aviso durante a mira
            float pulse = Mathf.Sin(aimTimer * 20f) * 0.5f + 0.5f;
            TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.15f, 0.15f), pulse * 0.6f);
            if (aimTimer <= 0f)
            {
                TelegraphTint = null;
                EnemyProjectile.Fire(Self, Self.GlobalPosition, aimDir, ProjectileSpeed, Data.ProjectileDamage * Self.DamageMultiplier, DiamondColor,
                    texture: Data.ProjectileSprite, region: Data.ProjectileRegion);
                Self.PlayAttack();
            }
            return Vector2.Zero;
        }

        if (fireTimer <= 0f && toPlayer.LengthSquared() <= range * range && HasLineOfSight(playerPos))
        {
            fireTimer = FireInterval;
            aimTimer = AimWarnTime;
            aimDir = toPlayer.LengthSquared() > 1e-6f ? toPlayer.Normalized() : Vector2.Right;
            float len = Mathf.Min(range, FreeDistance(Self.GlobalPosition, aimDir, range));
            // Linha de aviso curta antes do tiro (limitada por paredes sólidas)
            Telegraph.Line(Self, Self.GlobalPosition, Self.GlobalPosition + aimDir * len, Self.Radius * 0.5f, AimWarnTime, null, () => Self.IsDead);
            return Vector2.Zero;
        }
        return KeepDistance(toPlayer, 4.5f, 7f, Self.MoveSpeed, ref strafe);
    }

    public override void OnDeath()
    {
        TelegraphTint = null;
    }
}

/// <summary>
/// Carta de Copas (♥, "Bruxa"): não ataca; mantém distância e invoca 3 coraçõezinhos a cada 6,0s
/// (máx. 5 por carta e teto global de 10 vivos na arena). Ao morrer, todos os coraçõezinhos dela morrem juntos. Com aviso de círculo 0,7s antes da invocação.
/// </summary>
public class CopasBrain : EnemyBrain
{
    public const float SummonInterval = 6.0f;
    public const int SummonBatch = 3;
    public const int MaxHearts = 5;
    public const int GlobalMaxHearts = 10;
    public const float SummonWarnTime = 0.7f;

    readonly List<Enemy> hearts = new List<Enemy>(MaxHearts);
    float timer = 2f, strafe = 1f;
    float summonWarnTimer = 0f;

    public override bool FacePlayer => true;
    public int AliveHearts { get { Prune(); return hearts.Count; } }

    public static int SummonRoomWithGlobalCap(int cardAlive, int globalAlive, int wanted = SummonBatch, int maxPerCard = MaxHearts, int maxGlobal = GlobalMaxHearts) =>
        Mathf.Min(EnemyRules.SummonRoom(cardAlive, wanted, maxPerCard), EnemyRules.SummonRoom(globalAlive, wanted, maxGlobal));

    static int CountGlobalAliveHearts(EnemySpawner spawner, string summonName)
    {
        int count = 0;
        var active = spawner.Active;
        for (int i = 0; i < active.Count; i++)
        {
            var e = active[i];
            if (e != null && GodotObject.IsInstanceValid(e) && !e.IsDead && e.Data != null && e.Data.EnemyName == summonName)
                count++;
        }
        return count;
    }

    public override Vector2 Think(float dt, Vector2 toPlayer)
    {
        timer -= dt;
        if (summonWarnTimer > 0f)
        {
            summonWarnTimer -= dt;
            if (summonWarnTimer <= 0f)
                Summon();
            return Vector2.Zero;
        }

        if (timer <= 0f)
        {
            timer = SummonInterval;
            summonWarnTimer = SummonWarnTime;
            Self.PlaySpecialAnim("beijinho", 0.72f);
            return Vector2.Zero;
        }
        return KeepDistance(toPlayer, 5.5f, 8f, Self.MoveSpeed, ref strafe);
    }

    void Summon()
    {
        if (Data.SummonEnemy == null || EnemySpawner.Instance == null) return;
        int globalAlive = CountGlobalAliveHearts(EnemySpawner.Instance, Data.SummonEnemy.EnemyName);
        int n = SummonRoomWithGlobalCap(AliveHearts, globalAlive);
        if (n <= 0) return;
        var heart = EnemyData.CreateSummon(Data.SummonEnemy);
        for (int i = 0; i < n; i++)
        {
            Vector2 pos = Self.GlobalPosition + Vector2.FromAngle(Mathf.Tau * i / SummonBatch + GD.Randf()) * 0.9f * Units.Px;
            if (Arena.Instance != null && Arena.Instance.IsSolid(pos)) pos = Self.GlobalPosition;
            hearts.Add(EnemySpawner.Instance.Spawn(heart, pos, Self.HpMultiplier, isExtra: true, damageMultiplier: Self.DamageMultiplier));
        }
    }

    public override void OnDeath()
    {
        TelegraphTint = null;
        Prune();
        var copy = hearts.ToArray();
        hearts.Clear();
        foreach (var h in copy) h.Kill();
    }

    void Prune() => hearts.RemoveAll(h => h == null || !GodotObject.IsInstanceValid(h) || h.IsDead);
}

/// <summary>Carta de Paus (♣): tanque pesado, carrega e investe com aviso de cone (1,0s) ou esmaga o chão com os punhos em área.</summary>
public class PausBrain : EnemyBrain
{
    const float ChargeInterval = 3.0f;
    const float AimTime = 1.0f;
    const float ChargeMultiplier = 2.0f;
    const float TriggerRange = 5f;     // unidades
    const float SlamTriggerRange = 2.2f; // unidades - esmagamento direto de perto
    const float ChargeDistance = 6f;   // unidades
    const float SlamAnimDuration = 1.0f;
    const float SlamImpactTime = 0.54f; // frame 7 de 13 @ 13 fps
    const float SlamRadius = 2.2f;     // unidades - raio do dano em área do esmagamento
    const float SlamDamageScale = 1.25f;
    const float Recover = 0.35f;

    enum State { Chase, Aim, Charge, Slam, Recover }
    State state;
    float timer, chargeCooldown = 1.5f;
    Vector2 chargeDir, slamCenter;
    bool slamHitDone;

    public override bool FacePlayer => state == State.Aim;
    public override bool ContactDamage => state != State.Aim; // não bate enquanto mira

    void StartSlam(Vector2 dir)
    {
        state = State.Slam;
        SnapVelocity = true;
        ContactScale = 1f;
        TelegraphTint = null;
        Vector2 d = dir.LengthSquared() > 1e-6f ? dir.Normalized() : Vector2.Right;
        slamCenter = Self.GlobalPosition + d * (Self.Radius * 0.75f);
        timer = SlamAnimDuration;
        slamHitDone = false;
        Self.PlaySpecialAnim("esmagar", SlamAnimDuration);
        Telegraph.Circle(Self, slamCenter, SlamRadius * Units.Px, SlamImpactTime, null, () => Self.IsDead);
    }

    public override Vector2 Think(float dt, Vector2 toPlayer)
    {
        timer -= dt;
        chargeCooldown -= dt;
        switch (state)
        {
            case State.Aim:
                SnapVelocity = true;
                // Piscada vermelha + brilho durante a mira
                {
                    float pulse = Mathf.Sin(timer * 20f) * 0.5f + 0.5f;
                    TelegraphTint = Self.Data.Color.Lerp(new Color(1f, 0.15f, 0.15f), pulse * 0.8f);
                }
                if (timer <= 0f)
                {
                    state = State.Charge;
                    timer = ChargeDistance / (Self.MoveSpeed * ChargeMultiplier);
                    ContactScale = 1.0f;
                    TelegraphTint = null;
                }
                return Vector2.Zero;

            case State.Charge:
            {
                float stopReach = Self.Radius + 1.1f * Units.Px;
                if (timer <= 0f
                    || FreeDistance(Self.GlobalPosition, chargeDir, Self.Radius + 0.3f * Units.Px) < 1f
                    || toPlayer.LengthSquared() <= stopReach * stopReach)
                {
                    StartSlam(chargeDir);
                    return Vector2.Zero;
                }
                return chargeDir * Self.MoveSpeed * ChargeMultiplier * Units.Px;
            }

            case State.Slam:
                if (!slamHitDone && timer <= SlamAnimDuration - SlamImpactTime)
                {
                    slamHitDone = true;
                    float slamR = SlamRadius * Units.Px;
                    GameFeel.PulseRing(Self, slamCenter, slamR, new Color(1f, 0.35f, 0.15f), 0.28f);
                    GameFeel.WorldBurst(Self, slamCenter, new Color(1f, 0.65f, 0.25f), 16, 220f);
                    GameFeel.Shake(3.5f, 0.14f);
                    var p = Player;
                    if (p != null && GodotObject.IsInstanceValid(p) && EnemyRules.InCircle(p.GlobalPosition, slamCenter, slamR + p.RadiusPx))
                        p.TakeDamage(Data.ContactDamage * Self.DamageMultiplier * SlamDamageScale);
                }
                if (timer <= 0f) { state = State.Recover; timer = Recover; }
                return Vector2.Zero;

            case State.Recover:
                if (timer <= 0f) { state = State.Chase; SnapVelocity = false; chargeCooldown = ChargeInterval; }
                return Vector2.Zero;
        }

        float slamRange = SlamTriggerRange * Units.Px;
        if (chargeCooldown <= 0f && toPlayer.LengthSquared() <= slamRange * slamRange)
        {
            StartSlam(toPlayer);
            return Vector2.Zero;
        }

        float range = TriggerRange * Units.Px;
        Vector2 playerPos = Self.GlobalPosition + toPlayer;
        if (chargeCooldown <= 0f && toPlayer.LengthSquared() <= range * range && HasLineOfSight(playerPos))
        {
            state = State.Aim;
            timer = AimTime;
            chargeDir = toPlayer.LengthSquared() > 1e-6f ? toPlayer.Normalized() : Vector2.Right;
            float len = Mathf.Max(Self.Radius * 2f, Mathf.Min(ChargeDistance * Units.Px, FreeDistance(Self.GlobalPosition, chargeDir, ChargeDistance * Units.Px)));
            // Cone de aviso limitado por paredes sólidas mostrando a área real da investida
            Telegraph.Cone(Self, Self.GlobalPosition, chargeDir, len, 35f, AimTime, null, () => Self.IsDead);
            return Vector2.Zero;
        }
        return Self.SteerTo(playerPos, Self.MoveSpeed);
    }

    public override void OnDeath()
    {
        TelegraphTint = null;
    }
}
