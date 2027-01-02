using System.Collections.Generic;
using Godot;

/// <summary>Ficha-mina de proximidade: assenta no solo, arma em 0.35s, explode quando um inimigo se aproxima.</summary>
public partial class Mine : Node2D
{
    static readonly List<Mine> ActiveMines = new List<Mine>(8);
    const int MaxMines = 6;

    float elapsed, armTime = 0.35f;
    float damage, blastRadius, triggerRadius, slowDuration, slowMultiplier = 0.75f;
    bool isCritical, isMagnetic, armed, exploded, beeped;
    Vector2 throwOffset;
    const float ThrowVisualDuration = 0.14f;
    readonly List<Vector2> pulledOffsets = new List<Vector2>(8);

    public float TriggerRadiusPx => triggerRadius * Units.Px;
    public bool IsMagnetic => isMagnetic;
    public bool IsArmed => armed;
    public bool IsExploded => exploded;
    public float PullRadiusUnits => isMagnetic ? WeaponEvolutionCatalog.MagneticMinePullRadiusUnits : 0f;
    public static int ActiveCount => ActiveMines.Count;
    /// <summary>Alguma mina magnética puxando um inimigo agora (loop do ímã): armada sem alvo, fica muda.</summary>
    public static bool AnyMagneticPulling => ActiveMines.Exists(m => m.pulledOffsets.Count > 0);
    /// <summary>O bip avisa quando o inimigo chega ao dobro do raio de gatilho (só som, sem efeito na detonação).</summary>
    const float BeepRadiusMultiplier = 2f;

    public void Setup(Vector2 pos, float dmg, float blastRadius, float triggerRadius, float slowDuration,
        bool isCrit = false, bool isMagnetic = false, Vector2? throwOrigin = null, float slowMultiplier = 0.75f)
    {
        GlobalPosition = pos;
        throwOffset = throwOrigin.HasValue ? (throwOrigin.Value - pos) : Vector2.Zero;
        damage = dmg;
        this.blastRadius = blastRadius;
        this.triggerRadius = triggerRadius;
        this.slowDuration = slowDuration;
        this.slowMultiplier = slowMultiplier > 0f ? slowMultiplier : 0.75f;
        this.isCritical = isCrit;
        this.isMagnetic = isMagnetic;
        ZIndex = 0;

        ActiveMines.Add(this);
        if (ActiveMines.Count > MaxMines)
            ActiveMines[0].Detonate(); // 7ª mina detona a mais antiga
    }

    public override void _ExitTree()
    {
        ActiveMines.Remove(this);
        base._ExitTree();
    }

    public override void _Process(double delta)
    {
        if (exploded) return;
        if (GameManager.Instance != null &&
            (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxEnemiesPaused))
            return;
        float dt = (float)delta;
        elapsed += dt;

        if (!armed && elapsed >= armTime)
        {
            armed = true;
            QueueRedraw();
        }

        if (!armed)
        {
            QueueRedraw();
            return;
        }

        // Gatilho: inimigo vivo dentro do raio de disparo.
        pulledOffsets.Clear();
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            float trigPx = triggerRadius * Units.Px;
            float beepPx = trigPx * BeepRadiusMultiplier;
            bool enemyNear = false;
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                float enemyDistSq = (e.GlobalPosition - GlobalPosition).LengthSquared();
                if (enemyDistSq <= trigPx * trigPx)
                {
                    Detonate();
                    return;
                }
                if (enemyDistSq <= beepPx * beepPx) enemyNear = true;
            }
            if (enemyNear && !beeped)
            {
                beeped = true;
                AudioManager.Instance?.PlayMineBeep();
            }

            // 10. Mina Magnética (#115): puxão contínuo em 3,0u para inimigos comuns com ShotClear livre
            // (Bosses e Cartas de Paus são 100% imunes; movimentação via RigidBody2D respeita paredes).
            if (isMagnetic)
            {
                float pullPx = WeaponEvolutionCatalog.MagneticMinePullRadiusUnits * Units.Px;
                float pullPxSq = pullPx * pullPx;
                var arena = Arena.Instance;
                foreach (var e in spawner.Active)
                {
                    if (e == null || !IsInstanceValid(e) || e.IsDead || e.IsFrozen) continue;
                    if (WeaponEvolutionCatalog.IsImmuneToMagneticPull(e.Data)) continue;
                    Vector2 toMine = GlobalPosition - e.GlobalPosition;
                    float distSq = toMine.LengthSquared();
                    if (distSq > pullPxSq || distSq <= 4f) continue;
                    if (arena != null && !arena.ShotClear(GlobalPosition, e.GlobalPosition)) continue;

                    float pullSpeed = Mathf.Clamp(
                        Mathf.Max(WeaponEvolutionCatalog.MagneticMineBasePullSpeedPx, e.MoveSpeed * Units.Px * 1.15f),
                        WeaponEvolutionCatalog.MagneticMineBasePullSpeedPx,
                        WeaponEvolutionCatalog.MagneticMineMaxPullVelocityPx);
                    if (e.ApplyMagneticPull(toMine.Normalized() * pullSpeed))
                        pulledOffsets.Add(e.GlobalPosition - GlobalPosition);
                }
            }
        }

        QueueRedraw();
    }

    void Detonate()
    {
        if (exploded) return;
        exploded = true;
        ActiveMines.Remove(this);

        // Dano em área + lentidão a inimigos (Colisão Única: ShotClear contra sólidos;
        // não existe friendly fire — o jogador nunca é atingido).
        float blastPx = blastRadius * Units.Px;
        UnstableSlot.DamageInRadius(GlobalPosition, blastPx, damage);

        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            var arena = Arena.Instance;
            // Snapshot evita InvalidOperationException quando TakeDamage remove da lista ativa
            // (morte, divisão de Fichona/Troco etc.).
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
                        v.ApplyMineSlow(slowDuration, slowMultiplier); // -25% velocidade (atordoamento próprio da mina, 1.0s)
                        if (RunState.Has(Passive.GeloNoCopo)) v.ApplySlow();
                        if (RunState.Has(Passive.MaoQuente)) v.ApplyBurn(applied);
                        if (RunState.Has(Passive.AllIn))
                            v.ApplyAllInKnockback((v.GlobalPosition - GlobalPosition).Normalized());
                    }
                }
            }
        }

        AudioManager.Instance?.PlayMineExplosion();
        Color ringCol = isMagnetic ? new Color(1f, 0.78f, 0.24f) : new Color(1f, 0.50f, 0.14f);
        GameFeel.PulseRing(this, GlobalPosition, blastRadius * Units.Px, ringCol, 0.22f);
        GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.46f, 0.16f), 26, 320f);
        if (isMagnetic)
            GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.84f, 0.30f), 16, 260f);
        GameFeel.Shake(isCritical ? 8f : 6f, 0.2f);

        QueueFree();
    }

    public static bool HasMineNear(Vector2 pos, float radiusPx)
    {
        foreach (var m in ActiveMines)
        {
            if (m == null || !IsInstanceValid(m) || m.exploded) continue;
            if ((m.GlobalPosition - pos).LengthSquared() <= radiusPx * radiusPx) return true;
        }
        return false;
    }

    public override void _Draw()
    {
        // Arco curto de arremesso visual nos primeiros 0,14s até assentar no carpete
        float throwFrac = Mathf.Clamp(elapsed / ThrowVisualDuration, 0f, 1f);
        float ease = 1f - (1f - throwFrac) * (1f - throwFrac);
        Vector2 visualOffset = throwOffset * (1f - ease);
        float liftY = Mathf.Sin(throwFrac * Mathf.Pi) * (throwOffset.LengthSquared() > 16f ? 18f : 0f);
        Vector2 chipCenter = visualOffset + new Vector2(0f, -liftY);

        if (isMagnetic && armed)
        {
            float pullPx = WeaponEvolutionCatalog.MagneticMinePullRadiusUnits * Units.Px;
            // Campo magnético de Cassino: discreto (sem poluir o carpete), aro de roleta dourado-rubi e ondas contraindo
            DrawCircle(Vector2.Zero, pullPx, new Color(0.45f, 0.10f, 0.32f, 0.055f));

            const int dashes = 18;
            float dashStep = Mathf.Tau / dashes;
            float rot = elapsed * 0.45f;
            for (int d = 0; d < dashes; d++)
            {
                float a0 = rot + d * dashStep;
                Color dashCol = (d & 1) == 0
                    ? new Color(1f, 0.82f, 0.28f, 0.44f)
                    : new Color(0.95f, 0.26f, 0.46f, 0.36f);
                DrawArc(Vector2.Zero, pullPx, a0, a0 + dashStep * 0.55f, 5, dashCol, 2.0f);
            }

            // 2 ondas de atração elegantes contraindo de 3,0u para a ficha
            for (int i = 0; i < 2; i++)
            {
                float phase = (elapsed * 1.15f + i * 0.5f) % 1f;
                float r = Mathf.Lerp(pullPx * 0.96f, 18f, phase);
                float a = Mathf.Sin(phase * Mathf.Pi) * 0.46f;
                DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 32, new Color(1f, 0.84f, 0.34f, a), 1.8f);
            }

            // Feixes magnéticos dourado-rubi puxando os inimigos
            for (int i = 0; i < pulledOffsets.Count; i++)
            {
                Vector2 target = pulledOffsets[i];
                DrawLine(Vector2.Zero, target, new Color(0.98f, 0.30f, 0.48f, 0.38f), 3.6f, antialiased: true);
                DrawLine(Vector2.Zero, target, new Color(1f, 0.88f, 0.40f, 0.78f), 1.6f, antialiased: true);
                float beadPhase = (elapsed * 3.0f + i * 0.3f) % 1f;
                Vector2 bead = target.Lerp(Vector2.Zero, beadPhase);
                DrawCircle(bead, 3.2f, new Color(1f, 0.96f, 0.72f, 0.90f));
            }
        }
        else if (armed)
        {
            // Anel sutilíssimo de gatilho (1,1u) para leitura tática da Ficha-Mina comum
            float trigPx = triggerRadius * Units.Px;
            DrawArc(Vector2.Zero, trigPx, 0f, Mathf.Tau, 28, new Color(1f, 0.78f, 0.28f, 0.16f), 1.4f);
        }

        // Sombra no carpete
        DrawSetTransform(visualOffset + new Vector2(0f, 3.5f), 0f, new Vector2(1f, 0.58f));
        DrawCircle(Vector2.Zero, isMagnetic ? 16.5f : 14.5f, new Color(0f, 0f, 0f, 0.38f));
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        // Desenho de Ficha de Cassino (pôquer) real: contorno escuro, entalhes brancos/dourados, aro dourado e LED pulsante
        float chipR = isMagnetic ? 15.5f : 13.5f;
        int notches = isMagnetic ? 8 : 6;
        Color bodyCol = isMagnetic
            ? (armed ? new Color(0.14f, 0.08f, 0.18f) : new Color(0.28f, 0.16f, 0.12f))
            : (armed ? new Color(0.82f, 0.16f, 0.22f) : new Color(0.76f, 0.44f, 0.12f));
        Color notchCol = isMagnetic ? new Color(1f, 0.84f, 0.28f) : new Color(0.98f, 0.94f, 0.84f);

        DrawCircle(chipCenter, chipR + 1.8f, new Color(0.04f, 0.02f, 0.06f, 0.95f));
        DrawCircle(chipCenter, chipR, bodyCol);
        for (int n = 0; n < notches; n++)
        {
            float a = n * (Mathf.Tau / notches) + (isMagnetic ? elapsed * 0.9f : 0f);
            Vector2 d = Vector2.FromAngle(a);
            DrawLine(chipCenter + d * (chipR - 4.2f), chipCenter + d * (chipR - 0.6f), notchCol, 3.2f);
        }
        DrawArc(chipCenter, chipR - 4.8f, 0f, Mathf.Tau, 24, new Color(1f, 0.84f, 0.30f, 0.92f), 1.6f);
        DrawCircle(chipCenter, chipR - 6.2f, isMagnetic ? new Color(0.32f, 0.08f, 0.22f) : new Color(0.22f, 0.06f, 0.10f));

        // Núcleo/LED pulsante
        float pulse = 0.55f + 0.45f * Mathf.Sin(elapsed * (armed ? 10f : 16f));
        Color coreCol = armed
            ? (isMagnetic ? new Color(1f, 0.84f, 0.26f) : new Color(1f, 0.32f, 0.22f))
            : new Color(1f, 0.78f, 0.28f);
        DrawCircle(chipCenter, (isMagnetic ? 5.2f : 4.2f) * (0.85f + 0.2f * pulse), coreCol);
        DrawCircle(chipCenter, 2.2f, new Color(1f, 0.98f, 0.86f, 0.95f));
    }
}
