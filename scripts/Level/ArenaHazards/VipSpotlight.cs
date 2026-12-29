using System.Collections.Generic;
using Godot;

/// <summary>
/// Holofote VIP (Ato 3, #117): círculo de luz que varre a arena; abates de inimigos sob a luz rendem
/// +50% de pontos e inimigos iluminados ficam +15% mais rápidos. Vários holofotes sobre o mesmo alvo
/// não acumulam o bônus (multiplier por presença, não por quantidade). Criado pelo ArenaHazardSpawner
/// (marcadores VipSpotlight_* do #109).
/// </summary>
public partial class VipSpotlight : Node2D
{
    /// <summary>Bônus de pontos em abates sob a luz (spec #117).</summary>
    public const float ScoreBonus = 0.50f;
    /// <summary>Bônus de velocidade de inimigos iluminados (spec #117).</summary>
    public const float EnemySpeedBonus = 0.15f;
    /// <summary>Raio da luz: a spec não fixa; placeholder até o balanceamento do #124.</summary>
    public const float RadiusUnits = 2.5f;
    /// <summary>Varredura senoidal no eixo X (placeholder até o playtest do #124).</summary>
    public const float MoveRangePx = 180f;
    public const float MoveSpeedRad = 0.7f;

    /// <summary>Holofotes vivos na fase (consulta de testes do SelfCheck).</summary>
    public static readonly List<VipSpotlight> ActiveSpotlights = new List<VipSpotlight>();

    Vector2 anchor;
    float moveTimer;
    readonly HashSet<Enemy> inside = new HashSet<Enemy>();
    readonly List<Enemy> exitedScratch = new List<Enemy>(16);

    public override void _ExitTree()
    {
        foreach (var e in inside)
            if (e != null && IsInstanceValid(e)) e.Dim();
        inside.Clear();
        ActiveSpotlights.Remove(this);
    }

    /// <summary>Chamar depois de AddChild (ou direto no SelfCheck, sem árvore).</summary>
    public void Setup(Vector2 pos)
    {
        anchor = pos;
        GlobalPosition = pos;
        ZIndex = -1; // poça de luz sobre o chão, abaixo dos atores
        if (!ActiveSpotlights.Contains(this)) ActiveSpotlights.Add(this);
        QueueRedraw(); // desenha o placeholder imediatamente
    }

    public override void _Process(double delta)
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;
        if (gm.IsSandboxEnemiesPaused) return; // pausa do Sandbox: congela o holofote

        float dt = (float)delta;
        moveTimer += dt;
        GlobalPosition = anchor + new Vector2(Mathf.Sin(moveTimer * MoveSpeedRad) * MoveRangePx, 0f);
        UpdateIllumination();
    }

    /// <summary>
    /// Placeholder visual do holofote (até a arte final do #124): círculos concêntricos translúcidos
    /// centrados em Vector2.Zero. O desenho é estático no espaço local — mover o nó re-renderiza
    /// automaticamente, sem QueueRedraw() por frame.
    /// </summary>
    public override void _Draw()
    {
        float r = RadiusUnits * Units.Px;
        DrawCircle(Vector2.Zero, r, new Color(1f, 1f, 0.7f, 0.12f));          // halo externo
        DrawCircle(Vector2.Zero, r * 0.55f, new Color(1f, 1f, 0.9f, 0.28f));  // núcleo
        DrawCircle(Vector2.Zero, r * 0.25f, new Color(1f, 1f, 1f, 0.55f));   // centro intenso
    }

    /// <summary>Rastreia entrada/saída dos inimigos na luz (padrão AllyPuddle): acende/apaga via Illuminate/Dim.</summary>
    void UpdateIllumination()
    {
        float r = RadiusUnits * Units.Px;
        float rSq = r * r;

        // Saíram da luz (ou morreram/liberadas): devolve a velocidade normal.
        exitedScratch.Clear();
        foreach (var e in inside)
        {
            bool alive = e != null && IsInstanceValid(e) && !e.IsDead;
            if (alive && e.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= rSq) continue;
            if (alive) e.Dim();
            exitedScratch.Add(e);
        }
        for (int i = 0; i < exitedScratch.Count; i++) inside.Remove(exitedScratch[i]);

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        // Entraram na luz.
        foreach (var e in spawner.Active)
        {
            if (e == null || !IsInstanceValid(e) || e.IsDead || inside.Contains(e)) continue;
            if (e.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= rSq)
            {
                inside.Add(e);
                e.Illuminate();
            }
        }
    }

    /// <summary>
    /// Multiplicador de pontos por abates sob a luz (+50%). Vários holofotes não acumulam: basta estar
    /// iluminado. GANCHO FUTURO — Streak "Na Mira do Chefão" (#146, Checkpoint 9 da spec, linha 415):
    /// abates consecutivos sob a luz multiplicam por 2×, compondo com este bônus na hora do AddScore.
    /// </summary>
    public static float ScoreMultiplier(int illuminatedCount) => illuminatedCount > 0 ? 1f + ScoreBonus : 1f;

    /// <summary>Multiplicador de velocidade de inimigos iluminados (+15%). Vários holofotes não acumulam.</summary>
    public static float SpeedMultiplier(int illuminatedCount) => illuminatedCount > 0 ? 1f + EnemySpeedBonus : 1f;
}
