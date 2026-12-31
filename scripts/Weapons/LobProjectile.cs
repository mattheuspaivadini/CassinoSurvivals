using System.Collections.Generic;
using Godot;

/// <summary>
/// Projétil de arremesso em linha reta (~11 u/s) que detona em área ao atingir inimigo, sólido ou alcance máximo.
/// A hitbox lógica de colisão em voo usa o raio do projétil (não o raio da explosão).
/// </summary>
public partial class LobProjectile : Node2D
{
    float elapsed, flightTime, damage, blastRadius;
    bool leavePuddle, isCritical, detonated;
    float puddleRadius, puddleDuration, puddleDPS, puddleTickInterval;
    WeaponEvolutionId evolution;
    Vector2 direction;   // direção de voo (reta), já normalizada
    float speedPx;       // velocidade em px/s
    Vector2? initialSweepOrigin;
    public const float ProjectileRadiusPx = 8f; // hitbox lógica do projétil em voo

    public void Launch(Vector2 pos, Vector2 vel, float dmg, float blastRadius, float time,
        bool leavePuddle, float puddleRadius = 0f, float puddleDuration = 0f,
        float puddleDPS = 0f, float puddleTickInterval = 0f, bool isCrit = false,
        WeaponEvolutionId evolution = WeaponEvolutionId.None, Vector2? sweepOrigin = null)
    {
        GlobalPosition = pos;
        direction = vel.LengthSquared() > 0f ? vel.Normalized() : Vector2.Right;
        speedPx = vel.Length();
        damage = dmg;
        this.blastRadius = blastRadius;
        flightTime = time;
        this.leavePuddle = leavePuddle;
        this.isCritical = isCrit;
        this.puddleRadius = puddleRadius;
        this.puddleDuration = puddleDuration;
        this.puddleDPS = puddleDPS;
        this.puddleTickInterval = puddleTickInterval;
        this.evolution = evolution;
        initialSweepOrigin = sweepOrigin;
        ZIndex = 5;
    }

    public override void _Process(double delta)
    {
        if (detonated) return;
        if (GameManager.Instance != null &&
            (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxEnemiesPaused))
            return;

        float dt = (float)delta;
        elapsed += dt;

        // Movimento em linha reta (~11 u/s) na direção da mira, com varredura desde o jogador no 1º frame
        // (evita que Bomba de Pavio / Coquetel Molotov "atravessem" inimigos colados ao jogador).
        Vector2 previous = GlobalPosition;
        Vector2 sweepStart = initialSweepOrigin ?? previous;
        initialSweepOrigin = null;
        Vector2 nextPos = previous + direction * speedPx * dt;

        var arena = Arena.Instance;
        bool hitSolid = false;
        if (arena != null)
        {
            if (Projectile.TrySweepSolid(arena, sweepStart, nextPos, out Vector2 freePoint))
            {
                nextPos = freePoint;
                hitSolid = true;
            }
            else if (arena.IsSolid(nextPos))
            {
                nextPos = previous;
                hitSolid = true;
            }
        }

        // Detona no 1º inimigo tocado ao longo do segmento [sweepStart -> nextPos] (sem tunneling nem passar por inimigo colado).
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            Enemy firstHit = null;
            Vector2 firstHitPoint = nextPos;
            float bestDistSq = float.MaxValue;
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                float hitR = ProjectileRadiusPx + e.Radius;
                Vector2 closest = Geometry2D.GetClosestPointToSegment(e.GlobalPosition, sweepStart, nextPos);
                if ((e.GlobalPosition - closest).LengthSquared() > hitR * hitR) continue;
                if (arena != null && arena.IsSolid(closest)) continue;
                float distSq = (closest - sweepStart).LengthSquared();
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    firstHit = e;
                    firstHitPoint = closest;
                }
            }
            if (firstHit != null)
            {
                GlobalPosition = firstHitPoint;
                Detonate();
                return;
            }
        }

        GlobalPosition = nextPos;

        // Detona ao bater em sólido/parede ou ao fim do voo (alcance máximo).
        if (hitSolid || elapsed >= flightTime)
        {
            Detonate();
            return;
        }

        QueueRedraw();
    }

    void Detonate()
    {
        if (detonated) return;
        detonated = true;

        // Dano em área a inimigos. Snapshot da lista ativa ANTES de aplicar TakeDamage:
        // matar inimigos (ou dividir a Fichona/Troco) modifica spawner.Active durante a iteração,
        // o que lançaria InvalidOperationException sem a cópia (mesmo padrão de Enemy.TriggerDominoExplosion).
        // Quando blastRadius <= 0 (ex.: impacto direto do Coquetel Molotov), usa ProjectileRadiusPx
        // para garantir que o próprio inimigo que disparou a colisão em voo receba o dano de impacto.
        float blastPx = blastRadius > 0f ? blastRadius * Units.Px : ProjectileRadiusPx;
        UnstableSlot.DamageInRadius(GlobalPosition, Mathf.Max(blastPx, 18f), damage);

        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            var arena = Arena.Instance;
            var victims = new List<Enemy>(spawner.Active.Count);
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                float reachPx = blastPx + e.Radius; // não erra bosses maiores na borda da explosão
                if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= reachPx * reachPx
                    && (arena == null || arena.ShotClear(GlobalPosition, e.GlobalPosition)))
                    victims.Add(e);
            }
            foreach (var v in victims)
            {
                if (!IsInstanceValid(v) || v.IsDead) continue;
                float applied = v.TakeDamage(damage, isCrit: isCritical, source: EnemyDamageSource.OtherWeapon);
                if (applied > 0f)
                {
                    if (isCritical)
                    {
                        GameFeel.CritBurst(this, v.GlobalPosition);
                        Projectile.SpawnCritPopup(this, v.GlobalPosition);
                    }
                    // Passivas da roleta sobre explosões de área (mesmo caminho do disparo balístico).
                    if (IsInstanceValid(v) && !v.IsDead)
                    {
                        if (RunState.Has(Passive.GeloNoCopo)) v.ApplySlow();
                        if (RunState.Has(Passive.MaoQuente)) v.ApplyBurn(applied);
                        if (RunState.Has(Passive.AllIn))
                            v.ApplyAllInKnockback((v.GlobalPosition - GlobalPosition).Normalized());
                    }
                }
            }
        }

        // Efeitos visuais / áudio (paleta fiel ao tema de cada arma + cassino).
        if (leavePuddle) AudioManager.Instance?.PlayMolotovBreak();
        else AudioManager.Instance?.PlayBombExplosion();
        bool isHouseDrink = evolution == WeaponEvolutionId.DrinkDaCasa;
        bool isGranada = evolution == WeaponEvolutionId.Granada;
        float effPuddleRadius = isHouseDrink ? WeaponEvolutionCatalog.HouseDrinkPuddleRadiusUnits : puddleRadius;
        float ringPx = leavePuddle ? Mathf.Max(blastPx, effPuddleRadius * Units.Px) : blastPx;
        Color ringCol = isHouseDrink
            ? new Color(0.24f, 1.00f, 0.72f)
            : leavePuddle
                ? new Color(0.20f, 0.90f, 0.58f)
                : isGranada
                    ? new Color(1.00f, 0.78f, 0.22f)
                    : new Color(1.00f, 0.54f, 0.14f);
        GameFeel.PulseRing(this, GlobalPosition, ringPx, ringCol, 0.22f);
        GameFeel.WorldBurst(this, GlobalPosition,
            leavePuddle ? new Color(0.32f, 1f, 0.70f) : new Color(1f, 0.52f, 0.14f), 26, 320f);
        if (isGranada)
            GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.84f, 0.26f), 16, 260f);
        else if (isHouseDrink)
            GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.90f, 0.44f), 14, 230f);
        GameFeel.Shake(isCritical ? 8f : 6f, 0.2f);

        // 9. Granada (#115): ejeta 3 mini-bombas (120°) a até 1,8u (respeitando Colisão Única)
        // que detonam 0,45s depois por 30% do dano do disparo principal cada (sem cascata recursiva).
        if (isGranada)
            SpawnGranadaMiniBombs();

        // Poça aliada (HazardLob / Coquetel Molotov ou Drink da Casa).
        if (leavePuddle && puddleRadius > 0f)
        {
            var puddle = new AllyPuddle();
            GetTree().CurrentScene.AddChild(puddle);
            if (isHouseDrink)
            {
                puddle.Setup(
                    GlobalPosition,
                    WeaponEvolutionCatalog.HouseDrinkPuddleRadiusUnits,
                    puddleDPS * WeaponEvolutionCatalog.HouseDrinkDpsMultiplier,
                    WeaponEvolutionCatalog.HouseDrinkPuddleDuration,
                    puddleTickInterval,
                    isHouseDrink: true);
            }
            else
            {
                puddle.Setup(GlobalPosition, puddleRadius, puddleDPS, puddleDuration, puddleTickInterval);
            }
        }

        QueueFree();
    }

    void SpawnGranadaMiniBombs()
    {
        var root = GetTree()?.CurrentScene;
        if (root == null) return;

        var arena = Arena.Instance;
        float scatterPx = WeaponEvolutionCatalog.GranadaMiniBombScatterRadiusUnits * Units.Px;
        float miniDamage = damage * WeaponEvolutionCatalog.GranadaMiniBombDamageMultiplier;
        float baseAngle = direction.LengthSquared() > 0.0001f ? direction.Angle() : 0f;
        int count = WeaponEvolutionCatalog.GranadaMiniBombCount;

        for (int i = 0; i < count; i++)
        {
            float angle = baseAngle + Mathf.Tau * i / count;
            Vector2 desiredEnd = GlobalPosition + Vector2.FromAngle(angle) * scatterPx;
            Vector2 landingPos = desiredEnd;
            if (arena != null && Projectile.TrySweepSolid(arena, GlobalPosition, desiredEnd, out Vector2 clampedEnd))
                landingPos = clampedEnd;

            var mini = new GranadaMiniBomb();
            root.AddChild(mini);
            mini.Launch(
                GlobalPosition,
                landingPos,
                miniDamage,
                WeaponEvolutionCatalog.GranadaMiniBombBlastRadiusUnits,
                WeaponEvolutionCatalog.GranadaMiniBombFuseSeconds,
                isCritical);
        }
    }

    public override void _Draw()
    {
        float spin = elapsed * 13f;
        float arcLift = Mathf.Sin(Mathf.Clamp(elapsed / Mathf.Max(0.1f, flightTime), 0f, 1f) * Mathf.Pi) * 14f;
        Vector2 bodyPos = new Vector2(0f, -arcLift);

        // Sombra suave no carpete
        DrawSetTransform(new Vector2(0f, 4f), 0f, new Vector2(1f, 0.55f));
        DrawCircle(Vector2.Zero, 8.5f, new Color(0f, 0f, 0f, 0.34f));
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        if (leavePuddle)
        {
            // Coquetel Molotov / Drink da Casa: garrafa de coquetel de vidro esmeralda girando com chama dourada
            bool isHouse = evolution == WeaponEvolutionId.DrinkDaCasa;
            DrawSetTransform(bodyPos, spin, Vector2.One);
            DrawCircle(Vector2.Zero, isHouse ? 9.5f : 8f, new Color(0.06f, 0.04f, 0.08f, 0.92f));
            DrawRect(new Rect2(-5f, -3f, 10f, 10f), isHouse ? new Color(0.16f, 0.94f, 0.72f) : new Color(0.18f, 0.80f, 0.52f));
            DrawRect(new Rect2(-2.2f, -9f, 4.4f, 6f), new Color(0.84f, 0.96f, 0.92f));
            DrawRect(new Rect2(-3.2f, -1.5f, 2.5f, 6f), new Color(1f, 1f, 1f, 0.42f));
            if (isHouse)
                DrawRect(new Rect2(-5f, 0.5f, 10f, 2.5f), new Color(1f, 0.84f, 0.26f)); // rótulo dourado VIP
            // Chama viva no gargalo
            float flick = 0.85f + 0.25f * Mathf.Sin(elapsed * 40f);
            DrawCircle(new Vector2(0f, -11.5f), (isHouse ? 4.8f : 3.8f) * flick, new Color(1f, 0.52f, 0.10f));
            DrawCircle(new Vector2(0f, -12f), (isHouse ? 2.8f : 2.1f) * flick, new Color(1f, 0.94f, 0.46f));
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            return;
        }

        // Bomba de Pavio / Granada: bomba estilizada ônix + ouro + pavio faiscando
        bool isGranada = evolution == WeaponEvolutionId.Granada;
        DrawSetTransform(bodyPos, isGranada ? spin * 0.7f : 0f, Vector2.One);
        float r = isGranada ? 9.5f : 8.5f;
        DrawCircle(Vector2.Zero, r + 1.8f, new Color(0.05f, 0.03f, 0.07f, 0.95f));
        DrawCircle(Vector2.Zero, r, isGranada ? new Color(0.24f, 0.10f, 0.16f) : new Color(0.18f, 0.16f, 0.22f));
        if (isGranada)
        {
            // Faixa rubi + aro metálico dourado de Granada VIP
            DrawRect(new Rect2(-r + 1f, -2.6f, (r - 1f) * 2f, 5.2f), new Color(0.92f, 0.18f, 0.28f));
            DrawArc(Vector2.Zero, r - 0.8f, 0f, Mathf.Tau, 18, new Color(1f, 0.82f, 0.24f), 1.8f);
        }
        else
        {
            DrawArc(Vector2.Zero, r - 1f, 0f, Mathf.Tau, 16, new Color(0.88f, 0.70f, 0.24f, 0.85f), 1.4f);
        }
        DrawCircle(new Vector2(-2.6f, -2.6f), 2.4f, new Color(1f, 1f, 1f, 0.42f)); // reflexo especular
        // Pavio curvado + faísca viva
        DrawLine(new Vector2(0f, -r), new Vector2(4.5f, -r - 4.5f), new Color(0.90f, 0.78f, 0.56f), 2.0f);
        float spark = 0.8f + 0.35f * Mathf.Sin(elapsed * 45f);
        Vector2 tip = new Vector2(5f, -r - 5f);
        DrawCircle(tip, (isGranada ? 4.4f : 3.6f) * spark, new Color(1f, 0.50f, 0.12f));
        DrawCircle(tip, 2.2f * spark, new Color(1f, 0.96f, 0.62f));
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}

/// <summary>
/// Mini-bomba secundária ejetada pela Granada (#115): percorre trajetória curta até o ponto livre
/// calculado por Colisão Única e detona após 0,45s causando 30% do dano do disparo principal (sem cascata).
/// </summary>
public partial class GranadaMiniBomb : Node2D
{
    static readonly List<GranadaMiniBomb> ActiveMiniBombs = new List<GranadaMiniBomb>(12);
    public static int ActiveCount => ActiveMiniBombs.Count;

    Vector2 startPos, landingPos;
    float elapsed, fuseTime, damage, blastRadius;
    bool isCritical, detonated;

    public float Damage => damage;
    public float FuseDuration => fuseTime;
    public float Elapsed => elapsed;
    public Vector2 LandingPosition => landingPos;
    public bool HasDetonated => detonated;

    public void Launch(Vector2 origin, Vector2 targetPos, float dmg, float blastRadiusUnits, float fuseSeconds, bool isCrit)
    {
        startPos = origin;
        landingPos = targetPos;
        GlobalPosition = origin;
        damage = dmg;
        blastRadius = blastRadiusUnits;
        fuseTime = Mathf.Max(0.05f, fuseSeconds);
        isCritical = isCrit;
        ZIndex = 4;
        ActiveMiniBombs.Add(this);
    }

    public override void _ExitTree()
    {
        ActiveMiniBombs.Remove(this);
        base._ExitTree();
    }

    public override void _Process(double delta)
    {
        if (detonated) return;
        if (GameManager.Instance != null &&
            (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxEnemiesPaused))
            return;

        elapsed += (float)delta;
        float travelFrac = Mathf.Clamp(elapsed / (fuseTime * 0.42f), 0f, 1f);
        GlobalPosition = startPos.Lerp(landingPos, 1f - (1f - travelFrac) * (1f - travelFrac));

        if (elapsed >= fuseTime)
        {
            GlobalPosition = landingPos;
            Detonate();
            return;
        }
        QueueRedraw();
    }

    void Detonate()
    {
        if (detonated) return;
        detonated = true;
        ActiveMiniBombs.Remove(this);

        float blastPx = blastRadius * Units.Px;
        UnstableSlot.DamageInRadius(GlobalPosition, blastPx, damage);

        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            var arena = Arena.Instance;
            var victims = new List<Enemy>(spawner.Active.Count);
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                float reachPx = blastPx + e.Radius;
                if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= reachPx * reachPx
                    && (arena == null || arena.ShotClear(GlobalPosition, e.GlobalPosition)))
                    victims.Add(e);
            }
            foreach (var v in victims)
            {
                if (!IsInstanceValid(v) || v.IsDead) continue;
                float applied = v.TakeDamage(damage, isCrit: isCritical, source: EnemyDamageSource.OtherWeapon);
                if (applied > 0f)
                {
                    if (isCritical)
                    {
                        GameFeel.CritBurst(this, v.GlobalPosition);
                        Projectile.SpawnCritPopup(this, v.GlobalPosition);
                    }
                    if (IsInstanceValid(v) && !v.IsDead)
                    {
                        if (RunState.Has(Passive.GeloNoCopo)) v.ApplySlow();
                        if (RunState.Has(Passive.MaoQuente)) v.ApplyBurn(applied);
                        if (RunState.Has(Passive.AllIn))
                            v.ApplyAllInKnockback((v.GlobalPosition - GlobalPosition).Normalized());
                    }
                }
            }
        }

        AudioManager.Instance?.PlayEvolution(WeaponEvolutionId.Granada);
        GameFeel.PulseRing(this, GlobalPosition, blastPx, new Color(1f, 0.76f, 0.22f), 0.18f);
        GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.48f, 0.16f), 14, 220f);
        GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.86f, 0.30f), 8, 175f);
        GameFeel.Shake(3.2f, 0.11f);

        QueueFree();
    }

    public override void _Draw()
    {
        float progress = Mathf.Clamp(elapsed / fuseTime, 0f, 1f);
        float travelFrac = Mathf.Clamp(elapsed / (fuseTime * 0.42f), 0f, 1f);
        float arcLift = Mathf.Sin(travelFrac * Mathf.Pi) * 20f;
        float blastPx = blastRadius * Units.Px;

        // Zona de explosão temática de cassino: alerta rubi-dourado limpo + marcações de roleta
        DrawCircle(Vector2.Zero, blastPx * (0.30f + 0.70f * progress), new Color(1f, 0.30f, 0.16f, 0.10f + 0.08f * progress));
        DrawArc(Vector2.Zero, blastPx, 0f, Mathf.Tau, 28, new Color(1f, 0.78f, 0.24f, 0.38f + 0.50f * progress), 1.8f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * (Mathf.Tau / 6f) + progress * 0.9f;
            Vector2 dir = Vector2.FromAngle(a);
            DrawLine(dir * (blastPx - 6f), dir * blastPx, new Color(1f, 0.90f, 0.44f, 0.65f), 1.6f);
        }

        // Sombra no solo
        DrawSetTransform(new Vector2(0f, 3.5f), 0f, new Vector2(1f, 0.55f));
        DrawCircle(Vector2.Zero, 6.5f, new Color(0f, 0f, 0f, 0.36f));
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        // Corpo da mini-bomba explosiva de cassino piscando rubi ↔ ouro até detonar
        Vector2 bodyPos = new Vector2(0f, -arcLift);
        bool blink = ((int)(elapsed * 24f) & 1) == 0;
        DrawCircle(bodyPos, 7.8f, new Color(0.06f, 0.03f, 0.08f, 0.95f));
        DrawCircle(bodyPos, 6.3f, blink ? new Color(0.96f, 0.22f, 0.28f) : new Color(0.24f, 0.14f, 0.18f));
        DrawArc(bodyPos, 6.3f, 0f, Mathf.Tau, 16, new Color(1f, 0.84f, 0.26f), 1.6f);
        DrawCircle(bodyPos + new Vector2(-1.6f, -1.6f), 1.8f, new Color(1f, 1f, 1f, 0.45f));
        // Faísca no pavio
        DrawCircle(bodyPos + new Vector2(3.5f, -7.5f), blink ? 3.2f : 2.2f, new Color(1f, 0.92f, 0.42f));
    }
}
