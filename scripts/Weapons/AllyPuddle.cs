using Godot;

/// <summary>Poça aliada deixada pelo Coquetel Molotov: danifica inimigos que pisam (não afeta o jogador).</summary>
public partial class AllyPuddle : Node2D
{
    const float TickInterval = 0.4f;
    const float FadeOutWindow = 0.8f;

    float radiusPx, damagePerTick, duration, elapsed, tickTimer;

    public void Setup(Vector2 worldPos, float radiusUnits, float dps, float totalDuration, float tickInterval)
    {
        GlobalPosition = worldPos;
        radiusPx = radiusUnits * Units.Px;
        damagePerTick = dps * tickInterval;
        duration = Mathf.Max(0.5f, totalDuration);
        tickTimer = tickInterval;
        ZIndex = -2; // acima do carpete, abaixo de inimigos/jogador
    }

    public override void _Process(double delta)
    {
        if (GameManager.Instance != null &&
            (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxEnemiesPaused))
            return;

        float dt = (float)delta;
        elapsed += dt;
        if (elapsed >= duration) { QueueFree(); return; }

        if (tickTimer > 0f) tickTimer -= dt;

        if (tickTimer <= 0f)
        {
            var spawner = EnemySpawner.Instance;
            if (spawner != null)
            {
                foreach (var e in spawner.Active)
                {
                    if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                    float reach = radiusPx + e.Radius;
                    if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= reach * reach)
                    {
                        e.TakeDamage(damagePerTick);
                    }
                }
            }
            tickTimer = TickInterval;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        float fade = Mathf.Clamp((duration - elapsed) / FadeOutWindow, 0f, 1f);
        Color baseColor = new Color(0.2f, 0.9f, 0.6f); // verde-esmeralda / ciano
        Color highlight = new Color(0.6f, 1f, 0.9f);

        float pulse = 0.8f + 0.2f * Mathf.Sin(elapsed * 7f);
        DrawCircle(Vector2.Zero, radiusPx, new Color(baseColor, 0.44f * fade));
        DrawCircle(new Vector2(-radiusPx * 0.12f, -radiusPx * 0.10f), radiusPx * 0.68f, new Color(highlight, 0.26f * fade));
        DrawArc(Vector2.Zero, radiusPx, 0f, Mathf.Tau, 36, new Color(highlight, 0.88f * pulse * fade), 3.2f);
    }
}
