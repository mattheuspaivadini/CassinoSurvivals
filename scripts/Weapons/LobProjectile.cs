using Godot;

/// <summary>Projétil em parábola (lob) que detona em área ao atingir inimigo, sólido ou alcance máximo.</summary>
public partial class LobProjectile : Node2D
{
    float elapsed, flightTime, damage, blastRadius;
    bool leavePuddle, detonated;
    float puddleRadius, puddleDuration, puddleDPS, puddleTickInterval;
    Vector2 velocity;
    readonly Vector2 gravity = new Vector2(0f, 900f); // px/s²

    public void Launch(Vector2 pos, Vector2 vel, float dmg, float blastRadius, float time,
        bool leavePuddle, float puddleRadius = 0f, float puddleDuration = 0f,
        float puddleDPS = 0f, float puddleTickInterval = 0f)
    {
        GlobalPosition = pos;
        velocity = vel;
        damage = dmg;
        this.blastRadius = blastRadius;
        flightTime = time;
        this.leavePuddle = leavePuddle;
        this.puddleRadius = puddleRadius;
        this.puddleDuration = puddleDuration;
        this.puddleDPS = puddleDPS;
        this.puddleTickInterval = puddleTickInterval;
        ZIndex = 5;
    }

    public override void _Process(double delta)
    {
        if (detonated) return;
        float dt = (float)delta;
        elapsed += dt;

        // Movimento balístico com gravidade.
        velocity += gravity * dt;
        GlobalPosition += velocity * dt;

        // Detona ao colidir com sólido (Colisão Única).
        var arena = Arena.Instance;
        if (arena != null && arena.IsSolid(GlobalPosition))
        {
            Detonate();
            return;
        }

        // Detona ao fim do voo (alcance máximo).
        if (elapsed >= flightTime)
        {
            Detonate();
            return;
        }

        // Detona ao tocar o primeiro inimigo dentro do raio de explosão.
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            float hitR = blastRadius * Units.Px;
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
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

        // Dano em área a inimigos.
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            float blastPx = blastRadius * Units.Px;
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= blastPx * blastPx)
                {
                    e.TakeDamage(damage);
                }
            }
        }

        // Efeitos visuais / áudio.
        AudioManager.Instance?.PlayExplosion();
        GameFeel.PulseRing(this, GlobalPosition, blastRadius * Units.Px, new Color(1f, 0.5f, 0f), 0.22f);
        GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.55f, 0.16f), 26, 320f);
        GameFeel.Shake(6f, 0.2f);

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
