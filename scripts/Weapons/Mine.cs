using System.Collections.Generic;
using Godot;

/// <summary>Ficha-mina de proximidade: assenta no solo, arma em 0.35s, explode quando um inimigo se aproxima.</summary>
public partial class Mine : Node2D
{
    static readonly List<Mine> ActiveMines = new List<Mine>(8);
    const int MaxMines = 6;

    float elapsed, armTime = 0.35f;
    float damage, blastRadius, triggerRadius, slowDuration;
    bool isCritical, armed, exploded;

    public void Setup(Vector2 pos, float dmg, float blastRadius, float triggerRadius, float slowDuration, bool isCrit = false)
    {
        GlobalPosition = pos;
        damage = dmg;
        this.blastRadius = blastRadius;
        this.triggerRadius = triggerRadius;
        this.slowDuration = slowDuration;
        this.isCritical = isCrit;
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

        if (!armed) return;

        // Gatilho: inimigo vivo dentro do raio de disparo.
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            float trigPx = triggerRadius * Units.Px;
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= trigPx * trigPx)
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
                float applied = v.TakeDamage(damage, isCrit: isCritical);
                if (applied > 0f)
                {
                    if (isCritical)
                    {
                        GameFeel.CritBurst(this, v.GlobalPosition);
                        Projectile.SpawnCritPopup(this, v.GlobalPosition);
                    }
                    if (IsInstanceValid(v) && !v.IsDead)
                    {
                        v.ApplySlow(slowDuration); // −25% velocidade (efeito próprio da mina, 1.0s)
                        if (RunState.Has(Passive.GeloNoCopo)) v.ApplySlow();
                        if (RunState.Has(Passive.MaoQuente)) v.ApplyBurn(applied);
                        if (RunState.Has(Passive.AllIn))
                            v.ApplyAllInKnockback((v.GlobalPosition - GlobalPosition).Normalized());
                    }
                }
            }
        }

        AudioManager.Instance?.PlayExplosion();
        GameFeel.PulseRing(this, GlobalPosition, blastRadius * Units.Px, new Color(1f, 0.5f, 0f), 0.22f);
        GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.55f, 0.16f), 26, 320f);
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
        Color c = armed ? new Color(0.2f, 1f, 0.2f, 0.6f) : new Color(1f, 0.6f, 0.1f, 0.6f);
        DrawCircle(Vector2.Zero, 12f, c);
        DrawCircle(Vector2.Zero, 6f, armed ? Colors.Green : new Color(1f, 0.9f, 0.5f));
    }
}
