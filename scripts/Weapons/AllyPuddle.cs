using System.Collections.Generic;
using Godot;

/// <summary>
/// Poça aliada deixada pelo Coquetel Molotov: danifica inimigos que pisam (não afeta o jogador).
/// Trava Anti-Quebra (#110): poças sobrepostas nunca somam DPS — uma poça nova sobreposta renova a
/// existente e é descartada; o inimigo que sai continua sofrendo 1,0s de dano residual.
/// </summary>
public partial class AllyPuddle : Node2D
{
    const float FadeOutWindow = 0.8f;

    static readonly List<AllyPuddle> ActivePuddles = new List<AllyPuddle>(8);

    float radiusPx, damagePerTick, duration, elapsed, tickTimer;
    float dps, tickInterval;
    bool registered;
    readonly HashSet<Enemy> inside = new HashSet<Enemy>();

    public float Elapsed => elapsed;
    public float Duration => duration;
    public static int ActiveCount => ActivePuddles.Count;

    public void Setup(Vector2 worldPos, float radiusUnits, float dps, float totalDuration, float tickInterval)
    {
        GlobalPosition = worldPos;
        radiusPx = radiusUnits * Units.Px;
        this.dps = dps;
        this.tickInterval = Mathf.Max(0.05f, tickInterval);
        damagePerTick = dps * this.tickInterval;
        duration = Mathf.Max(0.5f, totalDuration);
        tickTimer = this.tickInterval;
        ZIndex = -2; // acima do carpete, abaixo de inimigos/jogador

        // Trava Anti-Quebra: se já existe poça ativa sobreposta (distância centros <= soma dos raios),
        // renova a existente e descarta esta (não cria acúmulo de DPS na interseção).
        foreach (var p in ActivePuddles)
        {
            if (p == this || !IsInstanceValid(p)) continue;
            float reach = radiusPx + p.radiusPx;
            if ((p.GlobalPosition - GlobalPosition).LengthSquared() <= reach * reach)
            {
                p.Renew(duration);
                QueueFree();
                return;
            }
        }

        registered = true;
        ActivePuddles.Add(this);
    }

    void Renew(float newDuration)
    {
        duration = Mathf.Max(duration, newDuration);
        elapsed = 0f;
    }

    public override void _ExitTree()
    {
        if (registered)
        {
            registered = false;
            ActivePuddles.Remove(this);
        }
        base._ExitTree();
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

        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            inside.RemoveWhere(e => e == null || !IsInstanceValid(e) || e.IsDead);

            var current = new HashSet<Enemy>();
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                float reach = radiusPx + e.Radius;
                if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= reach * reach)
                    current.Add(e);
            }

            // Saiu da poça: aplica o residual de 1,0s (não soma DPS com a poça).
            var toExit = new List<Enemy>();
            foreach (var e in inside)
                if (!current.Contains(e)) toExit.Add(e);
            foreach (var e in toExit)
            {
                inside.Remove(e);
                e.ApplyPuddleResidual(dps, tickInterval);
            }

            // Entrou / permanece: adiciona ao rastreado.
            foreach (var e in current) inside.Add(e);

            // Tick de poça: teto compartilhado garante no máx. 1 fluxo de dano por intervalo.
            if (tickTimer <= 0f)
            {
                foreach (var e in inside)
                    e.TryTakePuddleTick(damagePerTick, tickInterval);
                tickTimer = tickInterval;
            }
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
