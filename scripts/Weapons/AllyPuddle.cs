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

    float radiusPx, damagePerTick, duration, elapsed, tickTimer, seedPhase;
    float dps, tickInterval;
    bool registered, isHouseDrink;
    readonly HashSet<Enemy> inside = new HashSet<Enemy>();
    Vector2[] outerContour;
    Vector2[] innerContour;
    float cachedContourRadius;

    public float Elapsed => elapsed;
    public float Duration => duration;
    public float RadiusUnits => radiusPx / Units.Px;
    public float Dps => dps;
    public bool IsHouseDrink => isHouseDrink;
    public static int ActiveCount => ActivePuddles.Count;
    /// <summary>Alguma poça do tipo pedido no chão (loops de chiado).</summary>
    public static bool AnyActive(bool houseDrink) => ActivePuddles.Exists(p => p.isHouseDrink == houseDrink);

    /// <summary>True quando o ponto (com raio da entidade) está dentro de qualquer poça aliada do Molotov com linha livre.</summary>
    public static bool IsInsideAnyPuddle(Vector2 worldPos, float entityRadiusPx = 0f) =>
        IsInsidePuddle(worldPos, entityRadiusPx, houseDrinkOnly: false);

    /// <summary>True quando o ponto (com raio da entidade) está dentro de uma poça evoluída do Drink da Casa com linha livre.</summary>
    public static bool IsInsideHouseDrinkPuddle(Vector2 worldPos, float entityRadiusPx = 0f) =>
        IsInsidePuddle(worldPos, entityRadiusPx, houseDrinkOnly: true);

    static bool IsInsidePuddle(Vector2 worldPos, float entityRadiusPx, bool houseDrinkOnly)
    {
        var arena = Arena.Instance;
        for (int i = 0; i < ActivePuddles.Count; i++)
        {
            var p = ActivePuddles[i];
            if (p == null || !IsInstanceValid(p)) continue;
            if (houseDrinkOnly && !p.isHouseDrink) continue;
            float reach = p.radiusPx + entityRadiusPx;
            if ((worldPos - p.GlobalPosition).LengthSquared() <= reach * reach
                && (arena == null || arena.ShotClear(p.GlobalPosition, worldPos)))
                return true;
        }
        return false;
    }

    public void Setup(Vector2 worldPos, float radiusUnits, float dps, float totalDuration, float tickInterval, bool isHouseDrink = false)
    {
        GlobalPosition = worldPos;
        radiusPx = radiusUnits * Units.Px;
        this.dps = dps;
        this.tickInterval = Mathf.Max(0.05f, tickInterval);
        damagePerTick = dps * this.tickInterval;
        duration = Mathf.Max(0.5f, totalDuration);
        tickTimer = this.tickInterval;
        this.isHouseDrink = isHouseDrink;
        seedPhase = Mathf.Abs(worldPos.X * 0.031f + worldPos.Y * 0.017f) % Mathf.Tau;
        ZIndex = -2; // acima do carpete, abaixo de inimigos/jogador

        // Sobreposição inteligente:
        // - Se cair quase no mesmo lugar (<= 85% do maior raio), funde/renova/promove a poça existente.
        // - Se cair em outra área (> 85%), cria a poça normalmente no chão onde a garrafa quebrou — e o
        //   teto compartilhado em Enemy.TryTakePuddleTick (tickGate) garante ZERO soma de DPS na interseção!
        foreach (var p in ActivePuddles)
        {
            if (p == this || !IsInstanceValid(p)) continue;
            float mergeDist = Mathf.Max(radiusPx, p.radiusPx) * 0.85f;
            if ((p.GlobalPosition - GlobalPosition).LengthSquared() <= mergeDist * mergeDist)
            {
                p.UpgradeOrRenew(radiusPx, dps, duration, this.tickInterval, isHouseDrink);
                if (IsInsideTree())
                    GameFeel.PulseRing(p, p.GlobalPosition, p.radiusPx,
                        p.isHouseDrink ? new Color(1f, 0.88f, 0.36f) : new Color(0.35f, 1f, 0.72f), 0.18f);
                QueueFree();
                return;
            }
        }

        registered = true;
        ActivePuddles.Add(this);
        RebuildContours();
    }

    void UpgradeOrRenew(float newRadiusPx, float newDps, float newDuration, float newTickInterval, bool newIsHouseDrink)
    {
        radiusPx = Mathf.Max(radiusPx, newRadiusPx);
        dps = Mathf.Max(dps, newDps);
        tickInterval = Mathf.Min(tickInterval, newTickInterval);
        damagePerTick = dps * tickInterval;
        duration = Mathf.Max(duration, newDuration);
        elapsed = 0f;
        if (newIsHouseDrink) isHouseDrink = true;
        RebuildContours();
        QueueRedraw();
    }

    void RebuildContours()
    {
        if (Mathf.IsEqualApprox(cachedContourRadius, radiusPx) && outerContour != null) return;
        cachedContourRadius = radiusPx;
        const int segs = 40;
        outerContour = new Vector2[segs];
        innerContour = new Vector2[segs];
        for (int i = 0; i < segs; i++)
        {
            float a = i * (Mathf.Tau / segs);
            // Ondulação orgânica suave de líquido derramado (sem círculo geométrico rígido)
            float wobble = 0.96f
                + 0.045f * Mathf.Sin(a * 3f + seedPhase)
                + 0.028f * Mathf.Cos(a * 5f - seedPhase * 1.7f)
                + 0.015f * Mathf.Sin(a * 7f + seedPhase * 0.6f);
            outerContour[i] = Vector2.FromAngle(a) * (radiusPx * wobble);
            innerContour[i] = Vector2.FromAngle(a) * (radiusPx * wobble * 0.68f) + new Vector2(-radiusPx * 0.06f, -radiusPx * 0.05f);
        }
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
        if (elapsed >= duration)
        {
            // Quem permaneceu até a poça expirar também recebe o 1,0s de dano residual (spec: 3,5s/5,0s + 1,0s residual).
            foreach (var e in inside)
                if (e != null && IsInstanceValid(e) && !e.IsDead)
                    e.ApplyPuddleResidual(dps, tickInterval);
            inside.Clear();
            QueueFree();
            return;
        }

        if (tickTimer > 0f) tickTimer -= dt;

        var arena = Arena.Instance;
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            inside.RemoveWhere(e => e == null || !IsInstanceValid(e) || e.IsDead);

            var current = new HashSet<Enemy>();
            foreach (var e in spawner.Active)
            {
                if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
                float reach = radiusPx + e.Radius;
                if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= reach * reach
                    && (arena == null || arena.ShotClear(GlobalPosition, e.GlobalPosition)))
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

            // Entrou / permanece: adiciona ao rastreado (e aplica -20% lentidão no Drink da Casa).
            foreach (var e in current)
            {
                inside.Add(e);
                if (isHouseDrink) e.ApplyPuddleSlow();
            }

            // Tick de poça: teto compartilhado garante no máx. 1 fluxo de dano por intervalo.
            if (tickTimer <= 0f)
            {
                foreach (var e in inside)
                    e.TryTakePuddleTick(damagePerTick, tickInterval);
                tickTimer = tickInterval;
            }
        }

        // 11. Drink da Casa (#115): pisar na própria poça (com ShotClear livre) concede +15% velocidade (dura 1,0s ao sair).
        if (isHouseDrink)
        {
            var player = PlayerController.Instance;
            if (player != null && IsInstanceValid(player) && player.CurrentHp > 0f)
            {
                float playerReach = radiusPx + player.RadiusPx;
                if ((player.GlobalPosition - GlobalPosition).LengthSquared() <= playerReach * playerReach
                    && (arena == null || arena.ShotClear(GlobalPosition, player.GlobalPosition)))
                    player.RefreshHouseDrinkSpeedBuff();
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (outerContour == null) RebuildContours();
        float fade = Mathf.Clamp((duration - elapsed) / FadeOutWindow, 0f, 1f);
        float pulse = 0.86f + 0.14f * Mathf.Sin(elapsed * 6f);

        // Poça líquida orgânica verde-esmeralda/menta (distinta das poças vermelhas/douradas dos inimigos)
        Color darkRim = isHouseDrink ? new Color(0.03f, 0.24f, 0.20f, 0.68f * fade) : new Color(0.03f, 0.22f, 0.16f, 0.62f * fade);
        Color liquidFill = isHouseDrink ? new Color(0.08f, 0.80f, 0.60f, 0.44f * fade) : new Color(0.10f, 0.74f, 0.48f, 0.40f * fade);
        Color innerGlow = isHouseDrink ? new Color(0.32f, 1.00f, 0.78f, 0.28f * fade) : new Color(0.40f, 0.96f, 0.72f, 0.22f * fade);
        Color rimHighlight = isHouseDrink ? new Color(0.55f, 1.00f, 0.84f, 0.88f * pulse * fade) : new Color(0.45f, 0.98f, 0.74f, 0.76f * pulse * fade);

        // Corpo líquido orgânico + camada interna brilhante
        DrawColoredPolygon(outerContour, liquidFill);
        DrawColoredPolygon(innerContour, innerGlow);

        // Contorno duplo (tensão superficial escura + borda luminosa)
        int n = outerContour.Length;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = outerContour[i];
            Vector2 b = outerContour[(i + 1) % n];
            DrawLine(a, b, darkRim, 4.4f, antialiased: true);
            DrawLine(a, b, rimHighlight, isHouseDrink ? 2.4f : 1.9f, antialiased: true);
        }

        // 3 gotas/respingos laterais orgânicos do impacto da garrafa
        for (int s = 0; s < 3; s++)
        {
            float ang = seedPhase + s * 2.15f;
            Vector2 dropPos = Vector2.FromAngle(ang) * (radiusPx * 1.07f);
            DrawCircle(dropPos, 4.5f + s * 1.1f, new Color(liquidFill.R, liquidFill.G, liquidFill.B, 0.55f * fade));
            DrawArc(dropPos, 4.5f + s * 1.1f, 0f, Mathf.Tau, 12, rimHighlight, 1.1f);
        }

        // Reflexos especulares de líquido + cacos de vidro discretos no centro
        DrawCircle(new Vector2(-radiusPx * 0.22f, -radiusPx * 0.18f), radiusPx * 0.12f, new Color(0.90f, 1f, 0.95f, 0.16f * fade));
        DrawCircle(new Vector2(radiusPx * 0.18f, -radiusPx * 0.24f), radiusPx * 0.06f, new Color(0.90f, 1f, 0.95f, 0.18f * fade));
        for (int g = 0; g < 3; g++)
        {
            float ga = seedPhase * 1.3f + g * 2.1f;
            Vector2 gp = Vector2.FromAngle(ga) * (10f + g * 7f);
            DrawLine(gp - new Vector2(3f, 2f), gp + new Vector2(3f, 1.5f), new Color(0.86f, 1f, 0.96f, 0.55f * fade), 1.4f);
        }

        // Bolhas efervescentes subindo (mais intensas e com brilhos dourados VIP no Drink da Casa)
        int bubbleCount = isHouseDrink ? 8 : 4;
        for (int i = 0; i < bubbleCount; i++)
        {
            float phase = (elapsed * (isHouseDrink ? 1.55f : 1.1f) + i * (1f / bubbleCount)) % 1f;
            float angle = seedPhase + i * (Mathf.Tau / bubbleCount) + elapsed * 0.35f;
            float dist = radiusPx * (0.20f + 0.58f * (((i * 37 + 13) % 10) / 10f));
            Vector2 bPos = Vector2.FromAngle(angle) * dist + new Vector2(0f, -phase * 8f);
            float br = Mathf.Lerp(2.8f, isHouseDrink ? 8.0f : 6.0f, phase);
            Color bCol = (isHouseDrink && (i & 1) == 0)
                ? new Color(1f, 0.88f, 0.38f, (1f - phase) * 0.85f * fade)
                : new Color(0.62f, 1f, 0.88f, (1f - phase) * 0.72f * fade);
            DrawArc(bPos, br, 0f, Mathf.Tau, 12, bCol, 1.5f);
            if (isHouseDrink && (i & 1) == 0 && phase < 0.5f)
            {
                // Micro-estrelinha champanhe VIP no Drink da Casa
                float sr = 4.2f * (1f - phase * 1.5f);
                DrawLine(bPos - new Vector2(sr, 0f), bPos + new Vector2(sr, 0f), new Color(1f, 0.94f, 0.58f, 0.85f * fade), 1.3f);
                DrawLine(bPos - new Vector2(0f, sr), bPos + new Vector2(0f, sr), new Color(1f, 0.94f, 0.58f, 0.85f * fade), 1.3f);
            }
        }

        if (isHouseDrink)
        {
            // Aro interno dourado champanhe sutil diferenciando visualmente o Drink da Casa da poça comum
            DrawArc(Vector2.Zero, radiusPx * 0.86f, 0f, Mathf.Tau, 36, new Color(1f, 0.86f, 0.34f, 0.34f * pulse * fade), 1.6f);
        }
    }
}
