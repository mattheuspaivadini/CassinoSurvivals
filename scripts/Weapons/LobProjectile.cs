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
    Vector2 direction;   // direção de voo (reta), já normalizada
    float speedPx;       // velocidade em px/s
    public const float ProjectileRadiusPx = 8f; // hitbox lógica do projétil em voo

    public void Launch(Vector2 pos, Vector2 vel, float dmg, float blastRadius, float time,
        bool leavePuddle, float puddleRadius = 0f, float puddleDuration = 0f,
        float puddleDPS = 0f, float puddleTickInterval = 0f, bool isCrit = false)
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

        // Movimento em linha reta (~11 u/s) na direção da mira.
        var previous = GlobalPosition;
        GlobalPosition += direction * speedPx * dt;

        var arena = Arena.Instance;
        if (arena != null)
        {
            // Colisão Única no segmento percorrido: detona ao bater em sólido/parede.
            if (Projectile.TrySweepSolid(arena, previous, GlobalPosition, out _) || arena.IsSolid(GlobalPosition))
            {
                Detonate();
                return;
            }
        }

        // Detona ao fim do voo (alcance máximo).
        if (elapsed >= flightTime)
        {
            Detonate();
            return;
        }

        // Detona ao tocar o primeiro inimigo (raio do projétil + raio do inimigo).
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                float hitR = ProjectileRadiusPx + e.Radius;
                if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= hitR * hitR)
                {
                    Detonate();
                    return;
                }
            }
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
        UnstableSlot.DamageInRadius(GlobalPosition, blastPx, damage);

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
                float applied = v.TakeDamage(damage, isCrit: isCritical);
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

        // Efeitos visuais / áudio.
        AudioManager.Instance?.PlayExplosion();
        float ringPx = leavePuddle ? Mathf.Max(blastPx, puddleRadius * Units.Px) : blastPx;
        Color ringCol = leavePuddle ? new Color(0.2f, 0.9f, 0.6f) : new Color(1f, 0.5f, 0f);
        GameFeel.PulseRing(this, GlobalPosition, ringPx, ringCol, 0.22f);
        GameFeel.WorldBurst(this, GlobalPosition, leavePuddle ? new Color(0.35f, 1f, 0.72f) : new Color(1f, 0.55f, 0.16f), 26, 320f);
        GameFeel.Shake(isCritical ? 8f : 6f, 0.2f);

        // Poça aliada (HazardLob / Coquetel Molotov).
        if (leavePuddle && puddleRadius > 0f)
        {
            var puddle = new AllyPuddle();
            GetTree().CurrentScene.AddChild(puddle);
            puddle.Setup(GlobalPosition, puddleRadius, puddleDPS, puddleDuration, puddleTickInterval);
        }

        QueueFree();
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 6f, new Color(1f, 0.6f, 0.1f));
        DrawCircle(Vector2.Zero, 3f, new Color(1f, 0.9f, 0.5f));
    }
}
